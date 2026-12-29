using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Ava Dictation Setup")]
[assembly: System.Reflection.AssemblyProduct("Ava Dictation")]
[assembly: System.Reflection.AssemblyVersion("0.9.0.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("0.9.0-beta.1")]

namespace AvaSetup {
    internal sealed class Setup : Form {
        readonly Installer installer;
        readonly string executable;
        readonly CheckBox[] choices = new CheckBox[Payload.Models.Length];
        readonly CheckBox desktop;
        readonly Label status;
        readonly ProgressBar bar;
        readonly Button action, cancel;
        CancellationTokenSource running;
        bool complete;

        [STAThread]
        static void Main(string[] args) {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try {
                string cache = null;
                if (args.Length != 0) {
                    if (args.Length != 2 || args[0] != "--cache")
                        throw new ArgumentException("Run AvaSetup.exe or specify an offline folder with AvaSetup.exe --cache \"folder\".");
                    cache = Path.GetFullPath(args[1]);
                    if (!Directory.Exists(cache)) throw new DirectoryNotFoundException(cache);
                }
                bool first;
                using (var mutex = new Mutex(true, @"Local\Ava.Dictation.Setup", out first)) {
                    if (!first) throw new InvalidOperationException("Another copy of Ava Setup is open.");
                    using (var form = new Setup(cache)) Application.Run(form);
                }
            } catch (Exception ex) { MessageBox.Show(ex.Message, "Ava Setup", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }
        internal Setup(string cache) {
            string target = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs", "Ava Dictation");
            installer = new Installer(target, cache, UpdateProgress);
            executable = Path.Combine(target, "Ava.exe");
            Text = "Ava Dictation Setup";
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            Font = new Font("Segoe UI", 10);
            ForeColor = Color.FromArgb(22, 39, 53);
            BackColor = Color.White;
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            ClientSize = new Size(554, 514);
            bool repair = Directory.Exists(target);
            Add(new Label { Text = repair ? "Update or repair Ava" : "Install Ava Dictation",
                Font = new Font("Segoe UI", 18, FontStyle.Bold) }, 25, 16, 503, 43);
            Add(new Label { Text = cache == null
                ? "Setup downloads the CPU engine from GitHub and your selected models from Hugging Face. Dictation runs on this PC."
                : "Offline setup will verify the engine and selected models in your cache. No files will be downloaded." }, 27, 68, 500, 51);
            string[] labels = { "Large Turbo   ·   574 MB   ·   Higher quality",
                "Small   ·   190 MB   ·   Quicker on CPU",
                "Givia Persian   ·   1.62 GB   ·   Experimental add-on" };
            bool already = Payload.Models.Take(2).Any(p => File.Exists(installer.Installed(p)));
            for (int i = 0; i < choices.Length; i++) {
                bool present = File.Exists(installer.Installed(Payload.Models[i]));
                choices[i] = Add(new CheckBox { Text = labels[i] + (present ? "   (keep)" : ""),
                    Checked = present || (!already && i == 0), Enabled = !present }, 29, 122 + i * 32, 500, 30);
            }
            desktop = Add(new CheckBox { Text = "Also create a desktop shortcut" }, 29, 232, 500, 30);
            Add(new Label { Text = "Start menu shortcut for your account. Install folder\n" + target,
                AutoEllipsis = true, ForeColor = Color.DimGray }, 27, 274, 500, 65);
            bar = Add(new ProgressBar(), 30, 343, 494, 10);
            status = Add(new Label { Text = repair ? "Quit Ava before continuing. Setup keeps existing models." :
                "Choose Large Turbo or Small, or both. The CPU engine adds 9 MB." }, 27, 364, 500, 65);
            action = Add(new Button { Text = repair ? "Update or repair" : "Install Ava", BackColor = Color.FromArgb(9, 100, 92),
                ForeColor = Color.White, FlatStyle = FlatStyle.Flat }, 351, 448, 173, 42);
            cancel = Add(new Button { Text = "Cancel", UseVisualStyleBackColor = true }, 237, 448, 105, 42);
            AcceptButton = action;
            CancelButton = cancel;
            action.Click += async (s, e) => await Run();
            cancel.Click += (s, e) => Close();
            FormClosing += (s, e) => {
                if (running == null) return;
                e.Cancel = true;
                cancel.Enabled = false;
                status.Text = "Canceling setup…";
                running.Cancel();
            };
        }

        T Add<T>(T control, int x, int y, int width, int height) where T : Control {
            control.Bounds = new Rectangle(x, y, width, height);
            Controls.Add(control);
            return control;
        }
        void UpdateProgress(string title, int percent) {
            BeginInvoke(new Action(() => {
                if (running == null || running.IsCancellationRequested) return;
                status.Text = title + "   " + percent + "%";
                bar.Value = percent;
                if (title == "Finishing installation") cancel.Enabled = false;
            }));
        }
        internal static bool DependenciesPresent() {
            return new[] { "msvcp140.dll", "vcruntime140.dll", "vcruntime140_1.dll", "vcomp140.dll" }
                .All(file => File.Exists(Path.Combine(Environment.SystemDirectory, file)));
        }
        string Link(Environment.SpecialFolder where) {
            try {
                string folder = Environment.GetFolderPath(where, Environment.SpecialFolderOption.Create);
                if (folder.Length > 0 && Installer.Shortcut(folder, executable)) return "";
            } catch (Exception) { }
            return where == Environment.SpecialFolder.Programs ? "Start menu shortcut unavailable. " : "Desktop shortcut unavailable. ";
        }
        async Task Run() {
            if (complete) {
                try {
                    Process.Start(new ProcessStartInfo(executable) { WorkingDirectory = installer.Target, UseShellExecute = false });
                    Close();
                } catch (Exception ex) { MessageBox.Show(this, ex.Message, Text); }
                return;
            }
            if (!choices[0].Checked && !choices[1].Checked) { status.Text = "Choose Large Turbo or Small for English support."; return; }
            if (!DependenciesPresent()) {
                const string link = "https://aka.ms/vc14/vc_redist.x64.exe";
                if (MessageBox.Show(this, "Ava needs the Microsoft Visual C++ x64 Redistributable. Install it, then retry setup.\n\nOpen Microsoft's download link?\n" + link,
                    Text, MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes) {
                    try { Process.Start(new ProcessStartInfo(link) { UseShellExecute = true }); }
                    catch (Exception ex) { MessageBox.Show(this, ex.Message, Text); }
                }
                return;
            }
            var models = Payload.Models.Where((p, i) => choices[i].Checked).ToArray();
            running = new CancellationTokenSource();
            action.Enabled = desktop.Enabled = false;
            foreach (var choice in choices) choice.Enabled = false;
            try {
                string warning = await Task.Run(() => installer.Install(models, running.Token));
                warning += Link(Environment.SpecialFolder.Programs);
                if (desktop.Checked) warning += Link(Environment.SpecialFolder.DesktopDirectory);
                complete = true;
                bar.Value = 100;
                action.Text = "Open Ava";
                cancel.Text = "Close";
                status.Text = "Ava is ready. " + warning;
            } catch (Exception ex) {
                status.Text = "Setup stopped. You can try again.";
                if (!running.IsCancellationRequested)
                    MessageBox.Show(this, ex.Message, "Ava Setup", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                bar.Value = 0;
                action.Text = "Retry";
                desktop.Enabled = true;
                for (int i = 0; i < choices.Length; i++)
                    choices[i].Enabled = !File.Exists(installer.Installed(Payload.Models[i]));
            } finally {
                running.Dispose();
                running = null;
                cancel.Enabled = action.Enabled = true;
            }
        }
    }
}
