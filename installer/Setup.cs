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
[assembly: System.Reflection.AssemblyVersion("0.9.0.3")]
[assembly: System.Reflection.AssemblyFileVersion("0.9.0.3")]
[assembly: System.Reflection.AssemblyInformationalVersion("0.9.0-beta.3")]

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
            SuspendLayout();
            Font = new Font("Segoe UI", 10);
            ForeColor = Style.Ink;
            BackColor = Style.Background;
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            ClientSize = new Size(560, 556);
            bool repair = Directory.Exists(target);
            Add(new Banner(repair ? "Update or repair Ava" : "Install Ava"), 0, 0, 560, 108);
            Add(new Label { Text = "Speech models", Font = new Font("Segoe UI Semibold", 12),
                TextAlign = ContentAlignment.MiddleLeft }, 25, 122, 240, 32);
            Add(new Label { Text = "Choose Large Turbo, Small or both", ForeColor = Style.Subtle,
                TextAlign = ContentAlignment.MiddleRight, Font = new Font("Segoe UI", 9.5f) }, 264, 122, 270, 32);
            string[] details = { "Higher quality", "Quicker on CPU", "Experimental add-on" };
            bool already = Payload.Models.Take(2).Any(p => File.Exists(installer.Installed(p)));
            for (int i = 0; i < choices.Length; i++) {
                var model = Payload.Models[i];
                bool present = File.Exists(installer.Installed(model));
                choices[i] = Add(new ModelChoice(model, details[i], present) {
                    Checked = present || (!already && i == 0), Enabled = !present
                }, 26, 162 + i * 48, 508, 42);
            }
            desktop = Add(new CheckBox { Text = "  Also create a desktop shortcut" }, 28, 311, 504, 29);
            Add(new Label { Text = "Ava will appear in your Start menu.", ForeColor = Style.Subtle },
                25, 348, 510, 22);
            Add(new Label { Text = target, AutoEllipsis = true, UseMnemonic = false,
                ForeColor = Style.Subtle, Font = new Font("Segoe UI", 9.5f) }, 25, 370, 510, 22);
            Add(new Label { Text = cache == null
                ? "Setup downloads the 9 MB engine from GitHub and speech models from\nHugging Face. Dictation runs on this PC."
                : "Setup checks the CPU engine and selected models in your offline folder. No files will be downloaded.",
                Font = new Font("Segoe UI", 9.5f), ForeColor = Style.Subtle }, 25, 398, 510, 45);
            bar = Add(new ProgressBar { Visible = false }, 28, 441, 504, 8);
            status = Add(new Label { Text = repair ? "Quit Ava before continuing. Setup keeps existing models." : "",
                AutoEllipsis = true, UseMnemonic = false }, 25, 452, 510, 42);
            var total = Add(new Label { TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI Semibold", 10), ForeColor = Style.Subtle }, 25, 496, 210, 40);
            Action updateTotal = () => {
                long bytes = Payload.Runtime.Size + Payload.Models.Where((p, i) => choices[i].Checked).Sum(p => p.Size);
                total.Text = Style.FormatSize(bytes) + (cache == null && !repair ? " download" : " to verify");
            };
            foreach (var choice in choices) choice.CheckedChanged += (s, e) => updateTotal();
            updateTotal();
            action = Add(new SetupButton(true) { Text = repair ? "Update or repair" : "Install Ava" }, 363, 496, 171, 40);
            cancel = Add(new SetupButton(false) { Text = "Cancel" }, 243, 496, 110, 40);
            ResumeLayout(false);
            AcceptButton = action;
            CancelButton = cancel;
            action.Click += async (s, e) => {
                await Run();
                if (complete && !IsDisposed) total.Visible = false;
            };
            cancel.Click += (s, e) => Close();
            FormClosing += (s, e) => {
                if (running == null) return;
                e.Cancel = true;
                cancel.Enabled = false;
                status.Text = "Canceling setup…";
                running.Cancel();
            };
        }

        protected override void OnShown(EventArgs e) {
            base.OnShown(e);
            FitWorkArea(Screen.FromControl(this).WorkingArea);
        }

        internal void FitWorkArea(Rectangle area) {
            if (Width <= area.Width && Height <= area.Height) return;
            var content = ClientSize;
            AutoScroll = true;
            AutoScrollMinSize = content;
            Size = new Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height));
            Location = new Point(area.Left + (area.Width - Width) / 2, area.Top + (area.Height - Height) / 2);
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
            bar.Visible = true;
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
