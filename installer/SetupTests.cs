using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Threading;

namespace AvaSetup {
    internal static class SetupTests {
        static void Check(bool ok, string description) {
            if (!ok) throw new Exception(description);
            Console.WriteLine("PASS " + description);
        }

        static string Hash(string path) {
            using (var stream = File.OpenRead(path))
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }

        static void Reject<T>(Action operation, string description) where T : Exception {
            try { operation(); }
            catch (T) { Console.WriteLine("PASS " + description); return; }
            throw new Exception("Expected rejection for " + description);
        }

        static void CheckDownloads() {
            var token = CancellationToken.None;
            var bytes = new byte[] { 1, 2, 3 };
            string digest;
            using (var sha = SHA256.Create()) digest = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
            var item = new Package("Model", "test.bin", bytes.Length, digest, "");
            using (var output = new MemoryStream()) {
                int count = 0;
                Payload.RetryDownload(output, token, () => {
                    var input = new MemoryStream(++count == 1 ? new byte[] { 9, 8 } : bytes);
                    Payload.CopyVerified(item, input, output, token, p => {}, true);
                });
                Check(count == 2 && output.ToArray().SequenceEqual(bytes), "a short download retries from byte zero");
                count = 0;
                Reject<WebException>(() => Payload.RetryDownload(output, token, () => {
                    count++;
                    throw new WebException("timeout", WebExceptionStatus.Timeout);
                }), "persistent timeout reported");
                Check(count == 3, "transient failures stop after three attempts");
                count = 0;
                Reject<InvalidDataException>(() => Payload.RetryDownload(output, token, () => {
                    count++;
                    Payload.CopyVerified(item, new MemoryStream(new byte[3]), output, token, p => {}, true);
                }), "online digest mismatch blocked");
                Check(count == 1, "digest failures are never retried");
                using (var cancel = new CancellationTokenSource()) {
                    Reject<OperationCanceledException>(() => Payload.RetryDownload(output, cancel.Token, () => {
                        cancel.Cancel();
                        throw new WebException("aborted", WebExceptionStatus.ReceiveFailure);
                    }), "cancellation takes precedence over retry");
                }
            }
        }

        [STAThread]
        static int Main(string[] args) {
            try {
                string root = Path.GetFullPath(args[0]);
                string cache = args[1] == "--online" ? null : Path.GetFullPath(args[1]);
                if (Directory.Exists(root)) throw new IOException("Tests need a fresh directory.");
                Directory.CreateDirectory(root);
                using (var window = new Setup(cache)) {
                    var normal = window.Size;
                    window.FitWorkArea(new System.Drawing.Rectangle(0, 0, normal.Width + 40, normal.Height + 40));
                    Check(window.Size == normal && !window.AutoScroll, "setup preserves its size on a sufficiently large display");
                    window.Scale(new System.Drawing.SizeF(1.5f, 1.5f));
                    var content = window.ClientSize;
                    var compact = new System.Drawing.Rectangle(-1024, 24, 1024, 680);
                    window.FitWorkArea(compact);
                    Check(compact.Contains(window.Bounds) && window.AutoScroll && window.AutoScrollMinSize == content &&
                        ((System.Windows.Forms.Button)window.AcceptButton).Bottom <= content.Height,
                        "setup keeps all content scrollable at 150 percent scaling on a short secondary display");
                }
                string originalHash = Hash(args[3]);
                var token = CancellationToken.None;
                CheckDownloads();
                var small = Payload.Models[1];
                var models = args[2] == "all" ? Payload.Models : new[] { small };
                string destination = Path.Combine(root, "Ava Dictation");
                string corrupt = Path.Combine(root, "bad cache");
                Directory.CreateDirectory(corrupt);
                var reject = new Installer(destination, corrupt, (label, p) => {});
                Reject<InvalidOperationException>(() => reject.Install(new[] { Payload.Models[2] }, token), "Persian alone requires an English model");
                Reject<FileNotFoundException>(() => reject.Install(models, token), "offline cache never downloads missing files");
                using (var file = File.Create(Path.Combine(corrupt, Payload.Runtime.Name))) file.SetLength(Payload.Runtime.Size);
                Reject<InvalidDataException>(() => reject.Install(models, token), "bad SHA-256 on a correct-length ZIP");
                Check(!Directory.Exists(destination), "bad packages cannot create a live installation");
                var badModel = new Package("Model", small.Name, 3, new string('0',64), "");
                Reject<InvalidDataException>(() => Payload.CopyVerified(badModel, new MemoryStream(new byte[3]), Stream.Null, token, p => {}), "bad model digest");
                Reject<InvalidDataException>(() => Payload.CopyVerified(small, new MemoryStream(new byte[2]), Stream.Null, token, p => {}), "truncated model");
                using (var stream = new MemoryStream()) {
                    using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, true)) {
                        zip.CreateEntry("../escaped.exe");
                        zip.CreateEntry("Release/../../escaped.exe");
                    }
                    Reject<InvalidDataException>(() => Payload.Extract(stream, corrupt, token), "ZIP without allowlisted files");
                }
                Check(!File.Exists(Path.Combine(root, "escaped.exe")), "no path traversal");
                string unrelated = Path.Combine(root, "another app");
                Directory.CreateDirectory(unrelated);
                File.WriteAllText(Path.Combine(unrelated, "Ava.exe"), "unrelated");
                Reject<IOException>(() => new Installer(unrelated, null, (s,p) => {}).Install(models, token), "foreign destination");
                Check(File.ReadAllText(Path.Combine(unrelated, "Ava.exe")) == "unrelated", "unrelated executable intact");

                var setup = new Installer(destination, cache, (label, p) => { if (p % 25 == 0) Console.WriteLine(label + " " + p + "%"); });
                Check(setup.Install(models, token) == "", "clean install in isolated location");
                string exe = Path.Combine(destination, "Ava.exe");
                Check(Hash(exe) == originalHash, "installed app matches the build");
                Check(Payload.Embedded.All(f => File.Exists(Path.Combine(destination, f))), "notices included");
                string runtime = Path.Combine(destination, "runtime", "whisper");
                Check(Directory.GetFiles(runtime).Length == Payload.Engine.Length &&
                    Payload.Engine.All(f => File.Exists(Path.Combine(runtime, f))), "CPU components only");
                foreach (var item in models) Check(Hash(setup.Installed(item)) == item.Hash, item.Title + " installed model hash");
                string links = Path.Combine(root, "shortcuts");
                Check(Installer.Shortcut(links, exe) && Installer.Shortcut(links, exe), "isolated shortcut creation and reuse");
                Check(!Installer.Shortcut(links, Path.Combine(unrelated,"Ava.exe")) && Installer.Shortcut(links,exe), "existing shortcut protected");
                Reject<InvalidDataException>(() => reject.Install(models, token), "bad ZIP cannot replace installed version");
                Check(Hash(exe) == originalHash, "previous build retained on failure");
                if (cache != null) {
                    using (var cancellation = new CancellationTokenSource()) {
                        var interrupted = new Installer(destination, cache, (s,p) => {
                            if (s.StartsWith("Checking " + models[0].Title) && p > 0) cancellation.Cancel();
                        });
                        Reject<OperationCanceledException>(() => interrupted.Install(models, cancellation.Token), "cancel during model staging");
                    }
                    Check(Hash(exe) == originalHash, "previous build retained after cancellation");
                    File.WriteAllText(setup.Installed(small), "damaged");
                    File.WriteAllText(exe, "damaged");
                    Check(setup.Install(new[] { small }, token) == "", "repair a damaged app and model");
                    Check(Hash(exe) == originalHash && Hash(setup.Installed(small)) == small.Hash, "repair restored correct files");
                    Check(models.All(m => File.Exists(setup.Installed(m))), "repair retained installed choices");
                }
                Check(!Directory.EnumerateDirectories(root).Any(d => d.StartsWith(destination + ".", StringComparison.OrdinalIgnoreCase)), "temporary folders cleaned up");
                string foreign = Path.Combine(runtime, "unrelated.txt");
                File.WriteAllText(foreign, "keep");
                Reject<IOException>(() => setup.Install(models, token), "unexpected nested files block update");
                Check(File.ReadAllText(foreign) == "keep", "unexpected file preserved");
                File.Delete(foreign);
                Console.WriteLine("Installed QA copy " + destination);
                return 0;
            } catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        }
    }
}
