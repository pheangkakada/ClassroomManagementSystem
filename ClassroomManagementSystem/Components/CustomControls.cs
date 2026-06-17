using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ClassroomManagementSystem.Components
{
    // --- SIDEBAR PANEL ---
    public class SidebarPanel : Panel
    {
        private Color _primaryBlue = Color.FromArgb(30, 144, 255);
        private int _headerHeight = 110;

        public SidebarPanel()
        {
            this.DoubleBuffered = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            using (Brush whiteBrush = new SolidBrush(Color.White))
            {
                e.Graphics.FillRectangle(whiteBrush, 0, 0, this.Width, _headerHeight);
            }

            GraphicsPath path = new GraphicsPath();
            int curveSize = 70;

            path.AddLine(0, _headerHeight, this.Width - curveSize, _headerHeight);
            path.AddArc(this.Width - curveSize, _headerHeight, curveSize, curveSize, 270, 90);
            path.AddLine(this.Width, _headerHeight + curveSize, this.Width, this.Height);
            path.AddLine(this.Width, this.Height, 0, this.Height);
            path.AddLine(0, this.Height, 0, _headerHeight);
            path.CloseFigure();

            using (Brush blueBrush = new SolidBrush(_primaryBlue))
            {
                e.Graphics.FillPath(blueBrush, path);
            }
        }
    }

    // --- ROUNDED BUTTON ---
    public class RoundedButton : Button
    {
        public int BorderRadius { get; set; } = 15;
        public Color BorderColor { get; internal set; }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            pevent.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            pevent.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            Rectangle rect = this.ClientRectangle;
            rect.Width--; rect.Height--;

            GraphicsPath path = GetRoundedPath(rect, BorderRadius);
            this.Region = new Region(path);

            using (Brush brush = new SolidBrush(this.BackColor))
            {
                pevent.Graphics.FillPath(brush, path);
            }

            Size textSize = TextRenderer.MeasureText(this.Text, this.Font);
            int textY = (this.Height - textSize.Height) / 2;

            if (this.Text == "LogOut")
            {
                TextRenderer.DrawText(pevent.Graphics, this.Text, this.Font, new Point(30, textY), this.ForeColor);
                using (Pen p = new Pen(Color.White, 2))
                {
                    int iconX = this.Width - 45;
                    int iconY = (this.Height / 2) - 1;
                    pevent.Graphics.DrawRectangle(p, iconX, iconY - 6, 14, 12);
                    pevent.Graphics.DrawLine(p, iconX + 8, iconY, iconX + 20, iconY);
                    pevent.Graphics.DrawLine(p, iconX + 16, iconY - 3, iconX + 20, iconY);
                    pevent.Graphics.DrawLine(p, iconX + 16, iconY + 3, iconX + 20, iconY);
                }
            }
            else
            {
                TextRenderer.DrawText(pevent.Graphics, this.Text, this.Font, rect, this.ForeColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }

        private GraphicsPath GetRoundedPath(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            float r = radius;
            path.AddArc(rect.X, rect.Y, r, r, 180, 90);
            path.AddArc(rect.Right - r, rect.Y, r, r, 270, 90);
            path.AddArc(rect.Right - r, rect.Bottom - r, r, r, 0, 90);
            path.AddArc(rect.X, rect.Bottom - r, r, r, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    // --- ROUNDED PANEL ---
    public class RoundedPanel : Panel
    {
        public int BorderRadius { get; set; } = 20;
        public Color BorderColor { get; set; } = Color.DodgerBlue;
        public int BorderWidth { get; set; } = 1;

        public RoundedPanel()
        {
            this.DoubleBuffered = true;
            this.SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle rect = this.ClientRectangle;
            rect.Width -= 1; rect.Height -= 1;

            GraphicsPath path = GetRoundedPath(rect, BorderRadius);
            using (Pen pen = new Pen(BorderColor, BorderWidth))
            {
                e.Graphics.DrawPath(pen, path);
            }
        }

        private GraphicsPath GetRoundedPath(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            float r = radius;
            path.AddArc(rect.X, rect.Y, r, r, 180, 90);
            path.AddArc(rect.Right - r, rect.Y, r, r, 270, 90);
            path.AddArc(rect.Right - r, rect.Bottom - r, r, r, 0, 90);
            path.AddArc(rect.X, rect.Bottom - r, r, r, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}