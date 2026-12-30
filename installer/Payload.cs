using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Threading;

namespace AvaSetup {
    internal sealed class Package {
        internal readonly string Name, Title, Hash, Url;
        internal readonly long Size;
        internal Package(string title, string name, long size, string hash, string origin) {
            Name = name; Title = title; Size = size; Hash = hash; Url = origin + name;
        }
    }

    internal static class Payload {
        const string Whisper = "https://huggingface.co/ggerganov/whisper.cpp/resolve/5359861c739e955e79d9a303bcbc70fb988958b1/";
        internal static readonly Package Runtime = new Package("Whisper CPU engine", "whisper-bin-x64.zip", 8928640,
            "6ba69e3482d7826214f90a6a9c84ca07782aec1e1d0c6a7c30c994fd5d816ccb",
            "https://github.com/ggml-org/whisper.cpp/releases/download/b5454/");
        internal static readonly Package[] Models = {
            new Package("Large Turbo", "ggml-large-v3-turbo-q5_0.bin", 574041195,
                "394221709cd5ad1f40c46e6031ca61bce88931e6e088c188294c6d5a55ffa7e2", Whisper),
            new Package("Small", "ggml-small-q5_1.bin", 190085487,
                "ae85e4a935d7a567bd102fe55afc16bb595bdb618e11b2fc7591bc08120411bb", Whisper),
            new Package("Givia Persian", "ggml-persian-v3-turbo.bin", 1624555275,
                "bca7276dbf3be1a99dd4d40e4fa91b0d2de1ebca54abdb61084d103c19dd7c83",
                "https://huggingface.co/givia/whisper-large-v3-turbo-persian/resolve/e817c3218df7ef652590f3e53b9035ab8f2c5fb2/")
        };
        internal static readonly string[] Engine = {
            "whisper-cli.exe", "whisper-server.exe", "whisper.dll", "ggml.dll", "ggml-base.dll",
            "ggml-cpu-x64.dll", "ggml-cpu-sse42.dll", "ggml-cpu-sandybridge.dll", "ggml-cpu-haswell.dll",
            "ggml-cpu-alderlake.dll", "ggml-cpu-cannonlake.dll", "ggml-cpu-cascadelake.dll",
            "ggml-cpu-icelake.dll", "ggml-cpu-skylakex.dll"
        };
        internal static readonly string[] Embedded = {
            "Ava.exe", "LICENSE", "THIRD-PARTY.md", @"docs\HAZM-LICENSE.txt",
            @"docs\WHISPER-CPP-LICENSE.txt", @"docs\WHISPER-LICENSE.txt"
        };

        // Extract from the very same memory buffer that passed the SHA-256 check.
        internal static void Extract(Stream zip, string folder, CancellationToken token) {
            zip.Position = 0;
            using (var archive = new ZipArchive(zip, ZipArchiveMode.Read, true)) {
                foreach (string name in Engine) {
                    token.ThrowIfCancellationRequested();
                    var entry = archive.Entries.SingleOrDefault(e => e.FullName == "Release/" + name);
                    if (entry == null || entry.Length < 1024 || entry.Length > 8 * 1024 * 1024)
                        throw new InvalidDataException("Missing or invalid CPU component " + name);
                    // Destination names come from the fixed list above, never from ZIP paths.
                    using (var output = new FileStream(Path.Combine(folder, name), FileMode.CreateNew, FileAccess.Write))
                    using (var source = entry.Open()) {
                        source.CopyTo(output);
                        if (output.Length != entry.Length) throw new InvalidDataException("Incomplete CPU component " + name);
                    }
                }
            }
        }

        internal static void CopyVerified(Package item, Stream input, Stream output, CancellationToken token, Action<int> progress, bool network = false) {
            byte[] buffer = new byte[131072];
            long total = 0;
            int last = -1;
            using (var sha = SHA256.Create()) {
                for (;;) {
                    token.ThrowIfCancellationRequested();
                    int bytes;
                    try { bytes = input.Read(buffer, 0, buffer.Length); }
                    catch (IOException e) {
                        if (!network) throw;
                        throw new WebException("The download was interrupted.", e, WebExceptionStatus.ReceiveFailure, null);
                    }
                    if (bytes == 0) {
                        if (network && total < item.Size)
                            throw new WebException("The download ended early.", WebExceptionStatus.ReceiveFailure);
                        break;
                    }
                    total += bytes;
                    if (total > item.Size) throw Invalid(item);
                    sha.TransformBlock(buffer, 0, bytes, buffer, 0);
                    output.Write(buffer, 0, bytes);
                    int percent = (int)(100L * total / item.Size);
                    if (last != percent) { progress(percent); last = percent; }
                }
                sha.TransformFinalBlock(buffer, 0, 0);
                if (total != item.Size || !String.Equals(BitConverter.ToString(sha.Hash).Replace("-", ""),
                    item.Hash, StringComparison.OrdinalIgnoreCase)) throw Invalid(item);
            }
        }
        static InvalidDataException Invalid(Package item) {
            return new InvalidDataException("Size or SHA-256 verification failed for " + item.Name + ". Replace the file or retry the download.");
        }

        internal static void Fetch(Package item, string cache, Stream output, CancellationToken token, Action<int> progress) {
            if (cache != null) {
                string file = Path.Combine(cache, item.Name);
                if (!File.Exists(file)) throw new FileNotFoundException("Missing offline file " + file);
                using (var source = File.OpenRead(file)) CopyVerified(item, source, output, token, progress);
                return;
            }
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            RetryDownload(output, token, () => Download(item, output, token, progress));
        }

        // Every attempt uses a fresh hash and restarts the temporary file at byte zero.
        internal static void RetryDownload(Stream output, CancellationToken token, Action attempt) {
            for (int tries = 1; ; tries++) {
                token.ThrowIfCancellationRequested();
                try { attempt(); return; }
                catch (WebException e) {
                    if (e.Response != null) e.Response.Close();
                    token.ThrowIfCancellationRequested();
                    if (tries >= 3) throw;
                    switch (e.Status) {
                        case WebExceptionStatus.ReceiveFailure:
                        case WebExceptionStatus.ConnectionClosed:
                        case WebExceptionStatus.KeepAliveFailure:
                        case WebExceptionStatus.SendFailure:
                        case WebExceptionStatus.ConnectFailure:
                        case WebExceptionStatus.Timeout:
                            break;
                        default: throw;
                    }
                    output.SetLength(0);
                    output.Position = 0;
                    if (token.WaitHandle.WaitOne(500 * tries)) token.ThrowIfCancellationRequested();
                }
            }
        }

        static void Download(Package item, Stream output, CancellationToken token, Action<int> progress) {
            Uri url = new Uri(item.Url);
            for (int step = 0; step < 8; step++) {
                token.ThrowIfCancellationRequested();
                if (url.Scheme != Uri.UriSchemeHttps) throw new InvalidDataException("An insecure download redirect was blocked.");
                var request = (HttpWebRequest)WebRequest.Create(url);
                request.UserAgent = "AvaSetup/0.9";
                request.Timeout = 90000;
                request.ReadWriteTimeout = 90000;
                request.AllowAutoRedirect = false;
                using (token.Register(request.Abort))
                using (var response = (HttpWebResponse)request.GetResponse()) {
                    if ((int)response.StatusCode >= 300 && (int)response.StatusCode < 400) {
                        url = new Uri(url, response.Headers[HttpResponseHeader.Location]);
                        continue;
                    }
                    if (response.StatusCode != HttpStatusCode.OK) throw Invalid(item);
                    using (var source = response.GetResponseStream()) CopyVerified(item, source, output, token, progress, true);
                    return;
                }
            }
            throw new InvalidDataException("Too many download redirects for " + item.Name);
        }
    }
}
