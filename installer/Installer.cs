using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;

namespace AvaSetup {
    internal sealed class Installer {
        const string Marker = ".ava-setup";
        const string Signature = "Ava Dictation - per-user setup v1";
        internal readonly string Target;
        readonly string cache;
        readonly Action<string,int> report;
        internal Installer(string target, string cache, Action<string,int> report) {
            Target = Path.GetFullPath(target);
            this.cache = cache;
            this.report = report;
        }
        internal string Installed(Package item) { return Path.Combine(Target, "models", item.Name); }
        static void CheckDirectory(string path) {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Setup cannot replace a linked folder. Check " + path);
        }
        static readonly string[] Folders = { "docs", "models", "runtime", @"runtime\whisper" };
        static readonly HashSet<string> Files = new HashSet<string>(
            Payload.Embedded.Concat(Payload.Engine.Select(n => @"runtime\whisper\" + n))
                .Concat(Payload.Models.Select(p => @"models\" + p.Name)).Concat(new[] { Marker }),
            StringComparer.OrdinalIgnoreCase);

        // Only a prior setup installation with known files may be replaced. Reject links and
        // foreign content even inside known subdirectories. Never delete a tree recursively.
        static void Inspect(string path, bool requireOwned) {
            CheckDirectory(path);
            foreach (string relative in new[] { "" }.Concat(Folders)) {
                string dir = Path.Combine(path, relative);
                if (!Directory.Exists(dir)) continue;
                CheckDirectory(dir);
                foreach (var entry in new DirectoryInfo(dir).GetFileSystemInfos()) {
                    string key = Path.Combine(relative, entry.Name);
                    if ((entry.Attributes & FileAttributes.ReparsePoint) != 0 ||
                        (entry is DirectoryInfo ? !Folders.Contains(key) : !Files.Contains(key)))
                        throw new IOException("Move this unexpected file or link out of the installation folder first.\r\n" + entry.FullName);
                }
            }
            if (requireOwned) {
                string file = Path.Combine(path, Marker);
                if (!File.Exists(file) || new FileInfo(file).Length > 128 || File.ReadAllText(file) != Signature)
                    throw new IOException("Setup does not recognize this folder. Move it before installing Ava.\r\n" + path);
            }
        }
        static bool RemoveOwned(string path) {
            try {
                Inspect(path, false);
                foreach (string file in Files) {
                    string full = Path.Combine(path, file);
                    if (File.Exists(full)) File.Delete(full);
                }
                foreach (string folder in Folders.Reverse()) {
                    string dir = Path.Combine(path, folder);
                    if (Directory.Exists(dir)) Directory.Delete(dir);
                }
                Directory.Delete(path);
                return true;
            } catch (IOException) { return false; }
              catch (UnauthorizedAccessException) { return false; }
        }

        void StageModel(string stage, Package item, CancellationToken token) {
            string old = Installed(item);
            using (var output = new FileStream(Path.Combine(stage, "models", item.Name), FileMode.CreateNew, FileAccess.Write)) {
                if (File.Exists(old)) {
                    try {
                        using (var input = File.OpenRead(old))
                            Payload.CopyVerified(item, input, output, token, p => report("Checking " + item.Title, p));
                        return;
                    } catch (InvalidDataException) { output.SetLength(0); output.Position = 0; }
                }
                string label = (cache == null ? "Downloading " : "Verifying ") + item.Title;
                report(label, 0);
                Payload.Fetch(item, cache, output, token, p => report(label, p));
            }
        }

        void Stage(string stage, IEnumerable<Package> models, CancellationToken token) {
            foreach (string dir in Folders) Directory.CreateDirectory(Path.Combine(stage, dir));
            foreach (string file in Payload.Embedded) {
                using (var source = Assembly.GetExecutingAssembly().GetManifestResourceStream(Path.GetFileName(file)))
                using (var output = new FileStream(Path.Combine(stage, file), FileMode.CreateNew, FileAccess.Write)) {
                    if (source == null || source.Length == 0) throw new InvalidDataException("Missing setup resource " + file);
                    source.CopyTo(output);
                }
            }
            using (var zip = new MemoryStream()) {
                report("Getting Whisper CPU engine", 0);
                Payload.Fetch(Payload.Runtime, cache, zip, token, p => report("Checking Whisper CPU engine", p));
                Payload.Extract(zip, Path.Combine(stage, "runtime", "whisper"), token);
            }
            foreach (var item in models) StageModel(stage, item, token);
            File.WriteAllText(Path.Combine(stage, Marker), Signature);
        }

        internal string Install(IEnumerable<Package> requested, CancellationToken token) {
            token.ThrowIfCancellationRequested();
            string parent = Path.GetDirectoryName(Target);
            Directory.CreateDirectory(parent);
            CheckDirectory(parent);
            bool updating = Directory.Exists(Target);
            if (updating) Inspect(Target, true);
            var models = Payload.Models.Where(p => requested.Contains(p) || File.Exists(Installed(p))).ToArray();
            if (!models.Intersect(Payload.Models.Take(2)).Any()) throw new InvalidOperationException("Choose Large Turbo or Small for English support.");
            if (new DriveInfo(Path.GetPathRoot(Target)).AvailableFreeSpace < models.Sum(m => m.Size) + 60000000L)
                throw new IOException("Free space for a new copy of the selected models, then retry.");
            string suffix = Guid.NewGuid().ToString("N");
            string stage = Target + ".stage-" + suffix, backup = Target + ".previous-" + suffix;
            if (Directory.Exists(stage) || Directory.Exists(backup)) throw new IOException("Please retry setup.");
            Directory.CreateDirectory(stage);
            try {
                Stage(stage, models, token);
                if (updating) {
                    Inspect(Target, true);
                    string exe = Path.Combine(Target, "Ava.exe");
                    if (File.Exists(exe)) {
                        try { using (File.Open(exe, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) {} }
                        catch (IOException) { throw new IOException("Quit Ava from the notification area and retry setup."); }
                    }
                }
                token.ThrowIfCancellationRequested();
                report("Finishing installation", 100);
                if (updating) Directory.Move(Target, backup);
                try { Directory.Move(stage, Target); }
                catch {
                    if (updating) Directory.Move(backup, Target);
                    throw;
                }
                if (updating && !RemoveOwned(backup))
                    return "The old copy could not be removed. Check " + backup;
                return "";
            } catch {
                if (Directory.Exists(stage) && !RemoveOwned(stage))
                    throw new IOException("Setup stopped. Check the temporary folder " + stage);
                throw;
            }
        }

        internal static bool Shortcut(string directory, string target) {
            string file = Path.Combine(directory, "Ava Dictation.lnk");
            Directory.CreateDirectory(directory);
            // Save to a unique file first. Move never replaces an existing unrelated shortcut.
            string temp = Path.Combine(directory, "Ava-" + Guid.NewGuid().ToString("N") + ".lnk");
            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true));
            if (File.Exists(file)) {
                dynamic existing = shell.CreateShortcut(file);
                return String.Equals((string)existing.TargetPath, target, StringComparison.OrdinalIgnoreCase);
            }
            try {
                dynamic link = shell.CreateShortcut(temp);
                link.TargetPath = target;
                link.WorkingDirectory = Path.GetDirectoryName(target);
                link.Description = "Ava Dictation";
                link.Save();
                File.Move(temp, file);
                return true;
            } finally { if (File.Exists(temp)) File.Delete(temp); }
        }
    }
}
