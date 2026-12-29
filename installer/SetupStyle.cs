using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AvaSetup {
    internal static class Style {
        internal static readonly Color Ink = SystemInformation.HighContrast ? SystemColors.WindowText : Color.FromArgb(10, 32, 66);
        internal static readonly Color Subtle = SystemInformation.HighContrast ? SystemColors.WindowText : Color.FromArgb(70, 91, 120);
        internal static readonly Color Background = SystemInformation.HighContrast ? SystemColors.Window : Color.FromArgb(245, 248, 253);
        internal static readonly Color Blue = Color.FromArgb(0, 101, 244);
        internal static readonly Color Edge = Color.FromArgb(206, 217, 232);

        internal static string FormatSize(long bytes) {
            return bytes >= 1000000000 ? (bytes / 1000000000d).ToString("0.00") + " GB"
                : (bytes / 1000000d).ToString("0") + " MB";
        }
        internal static void Box(Graphics g, RectangleF r, float radius, Color fill, Color outline) {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var shape = new GraphicsPath()) {
                float d = radius * 2;
                shape.AddArc(r.Left, r.Top, d, d, 180, 90);
                shape.AddArc(r.Right - d, r.Top, d, d, 270, 90);
                shape.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                shape.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
                shape.CloseFigure();
                using (var brush = new SolidBrush(fill)) g.FillPath(brush, shape);
                using (var pen = new Pen(outline)) g.DrawPath(pen, shape);
            }
        }
        internal static void Label(Graphics g, string text, Font font, Color ink, int x, int w, int h,
                                   TextFormatFlags align = TextFormatFlags.Left, int y = 0) {
            TextRenderer.DrawText(g, text, font, new Rectangle(x, y, w, h), ink,
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | align);
        }
    }

    internal sealed class Banner : Control {
        const string Subtitle = "Persian and English dictation";
        // Load the large Windows icon from Setup itself. This keeps its artwork identical at every DPI.
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHDefExtractIcon(string file, int index, uint flags, out IntPtr large, IntPtr small, uint size);
        [DllImport("user32.dll")]
        static extern bool DestroyIcon(IntPtr icon);
        readonly Bitmap tile;
        internal Banner(string title) {
            DoubleBuffered = true;
            TabStop = false;
            Text = title;
            AccessibleRole = AccessibleRole.StaticText;
            AccessibleName = title + ". " + Subtitle;
            IntPtr handle;
            if (SHDefExtractIcon(typeof(Banner).Assembly.Location, 0, 0, out handle, IntPtr.Zero, 128) == 0 &&
                handle != IntPtr.Zero) {
                try { using (var icon = Icon.FromHandle(handle)) tile = icon.ToBitmap(); }
                finally { DestroyIcon(handle); }
            }
        }
        protected override void Dispose(bool disposing) {
            if (disposing && tile != null) tile.Dispose();
            base.Dispose(disposing);
        }
        protected override void OnPaint(PaintEventArgs e) {
            var g = e.Graphics;
            float s = Width / 560f;
            using (var gradient = new LinearGradientBrush(ClientRectangle, Color.FromArgb(15, 44, 86),
                    Color.FromArgb(5, 20, 45), 10f))
                g.FillRectangle(gradient, ClientRectangle);
            if (tile != null) {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(tile, 27*s, 24*s, 60*s, 60*s);
            }
            int x = (int)((tile == null ? 27 : 100)*s);
            using (var heading = new Font("Segoe UI Semibold", 25*s, GraphicsUnit.Pixel))
                Style.Label(g, Text, heading, Color.White, x, (int)(393*s)-x, (int)(36*s), TextFormatFlags.Left, (int)(22*s));
            using (var sub = new Font("Segoe UI", 14*s, GraphicsUnit.Pixel))
                Style.Label(g, Subtitle, sub, Color.FromArgb(201, 222, 255), x+1, (int)(393*s)-x, (int)(24*s), TextFormatFlags.Left, (int)(59*s));
            int[] heights = { 6, 12, 24, 13, 30, 50, 26, 17, 40, 56, 32, 16, 25, 12, 6 };
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var spectrum = new LinearGradientBrush(new PointF(405*s, 0), new PointF(534*s, 0),
                Color.FromArgb(22, 107, 255), Color.FromArgb(117, 223, 255)))
            using (var pen = new Pen(spectrum, 4*s) { StartCap = LineCap.Round, EndCap = LineCap.Round }) {
                for (int i = 0; i < heights.Length; i++) {
                    float px = (406 + i*9)*s, dy = heights[i]*s/2;
                    g.DrawLine(pen, px, 54*s - dy, px, 54*s + dy);
                }
            }
        }
    }

    internal sealed class ModelChoice : CheckBox {
        readonly string title, detail, size;
        bool hover;
        internal ModelChoice(Package model, string description, bool present) {
            DoubleBuffered = true;
            title = model.Title;
            detail = description;
            size = present ? "Installed" : Style.FormatSize(model.Size);
            Text = title + "   " + detail + "   " + size;
            if (SystemInformation.HighContrast) FlatStyle = FlatStyle.System;
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; base.OnMouseEnter(e); Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; base.OnMouseLeave(e); Invalidate(); }
        protected override void OnPaint(PaintEventArgs e) {
            if (SystemInformation.HighContrast) { base.OnPaint(e); return; }
            var g = e.Graphics;
            g.Clear(Style.Background);
            float s = Width / 508f;
            bool selected = Checked && Enabled;
            Color edge = selected || (Enabled && hover) ? Style.Blue : Style.Edge;
            Color ink = Enabled ? Style.Ink : Style.Subtle;
            Style.Box(g, new RectangleF(1, 1, Width-2, Height-2), 10*s,
                selected ? Color.FromArgb(233, 243, 255) : Color.White, edge);
            Color tick = Checked ? (Enabled ? Style.Blue : Style.Subtle) : Color.White;
            Style.Box(g, new RectangleF(15*s, 13*s, 16*s, 16*s), 4*s, tick, Checked ? tick : Style.Subtle);
            if (Checked) using (var pen = new Pen(Color.White, 2*s) { LineJoin = LineJoin.Round })
                g.DrawLines(pen, new[] { new PointF(18.5f*s, 21*s), new PointF(22*s, 24.5f*s), new PointF(28*s, 17.5f*s) });
            using (var label = new Font("Segoe UI Semibold", 14*s, GraphicsUnit.Pixel))
                Style.Label(g, title, label, ink, (int)(42*s), (int)(135*s), Height);
            using (var caption = new Font("Segoe UI", 13*s, GraphicsUnit.Pixel)) {
                Style.Label(g, detail, caption, Style.Subtle, (int)(179*s), (int)(210*s), Height);
                Style.Label(g, size, caption, Style.Subtle, (int)(389*s), (int)(106*s), Height, TextFormatFlags.Right);
            }
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -5, -5));
        }
    }

    internal sealed class SetupButton : Button {
        readonly bool primary;
        bool hover;
        internal SetupButton(bool primary) {
            this.primary = primary;
            DoubleBuffered = true;
            if (SystemInformation.HighContrast) FlatStyle = FlatStyle.System;
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; base.OnMouseEnter(e); Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; base.OnMouseLeave(e); Invalidate(); }
        protected override void OnPaint(PaintEventArgs e) {
            if (SystemInformation.HighContrast) { base.OnPaint(e); return; }
            var g = e.Graphics;
            g.Clear(Style.Background);
            float s = Height / 40f;
            Color fill = primary ? Style.Blue : Color.White;
            if (hover) fill = primary ? Color.FromArgb(0, 82, 214) : Color.FromArgb(234, 241, 252);
            if (!Enabled) fill = Color.FromArgb(225, 233, 244);
            Style.Box(g, new RectangleF(1, 1, Width-2, Height-2), 10*s, fill, primary ? fill : Style.Edge);
            Color ink = !Enabled ? Style.Subtle : primary ? Color.White : Style.Ink;
            using (var label = new Font("Segoe UI Semibold", 14*s, GraphicsUnit.Pixel))
                Style.Label(g, Text, label, ink, 0, Width, Height, TextFormatFlags.HorizontalCenter);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -5, -5), ink, fill);
        }
    }
}