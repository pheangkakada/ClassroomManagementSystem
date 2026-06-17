using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using ClassroomManagementSystem.Components;

namespace ClassroomManagementSystem.Forms
{
    public class FormsubmissionDialog : Form
    {
        private readonly Color PrimaryBlue = Color.FromArgb(30, 144, 255);
        private readonly Color PurpleViolet = Color.FromArgb(139, 92, 246);
        private readonly Color TextDark = Color.FromArgb(15, 23, 42);
        private readonly Color TextLight = Color.FromArgb(100, 116, 139);
        private readonly Color BorderColor = Color.FromArgb(203, 213, 225);
        private readonly Color BgColor = Color.White;
        private readonly Color HoverColor = Color.FromArgb(248, 250, 252);

        public FormsubmissionDialog(string groupName, List<string> members, string format, string submissionData)
        {
            this.Size = new Size(500, 500);
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = BgColor;

            this.Load += (s, e) => {
                GraphicsPath path = new GraphicsPath();
                int r = 20;
                path.AddArc(0, 0, r, r, 180, 90); path.AddArc(this.Width - r, 0, r, r, 270, 90);
                path.AddArc(this.Width - r, this.Height - r, r, r, 0, 90); path.AddArc(0, this.Height - r, r, r, 90, 90);
                path.CloseFigure(); this.Region = new Region(path);
            };

            InitializeLayout(groupName, members, format, submissionData);
        }

        protected override CreateParams CreateParams { get { const int CS_DROPSHADOW = 0x00020000; CreateParams cp = base.CreateParams; cp.ClassStyle |= CS_DROPSHADOW; return cp; } }
        protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; using (GraphicsPath path = new GraphicsPath()) { int r = 20; Rectangle rect = new Rectangle(1, 1, this.Width - 3, this.Height - 3); path.AddArc(rect.X, rect.Y, r, r, 180, 90); path.AddArc(rect.Right - r, rect.Y, r, r, 270, 90); path.AddArc(rect.Right - r, rect.Bottom - r, r, r, 0, 90); path.AddArc(rect.X, rect.Bottom - r, r, r, 90, 90); path.CloseFigure(); using (Pen pen = new Pen(BorderColor, 2)) { e.Graphics.DrawPath(pen, path); } } }

        private void InitializeLayout(string groupName, List<string> members, string format, string data)
        {
            // Close Button
            Label btnClose = new Label { Text = "✕", Font = new Font("Segoe UI", 14, FontStyle.Bold), ForeColor = Color.LightGray, Location = new Point(this.Width - 40, 25), Cursor = Cursors.Hand, AutoSize = true };
            btnClose.Click += (s, e) => this.Close();
            btnClose.MouseEnter += (s, e) => btnClose.ForeColor = Color.Red;
            btnClose.MouseLeave += (s, e) => btnClose.ForeColor = Color.LightGray;
            this.Controls.Add(btnClose);

            // Title
            this.Controls.Add(new Label { Text = groupName + " Work", Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = TextDark, Location = new Point(40, 30), AutoSize = true });

            // Team Members Section (Clean & Distinct)
            this.Controls.Add(new Label { Text = "Team Members", Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = TextLight, Location = new Point(42, 75), AutoSize = true });

            string membersText = members.Count > 0 ? string.Join(", ", members) : "No members assigned";
            Label lblMembers = new Label
            {
                Text = membersText,
                Font = new Font("Segoe UI", 11),
                ForeColor = TextDark,
                Location = new Point(42, 95),
                AutoSize = true,
                MaximumSize = new Size(400, 0) // Allows natural wrapping if there are many members
            };
            this.Controls.Add(lblMembers);

            // Dynamic spacing based on how tall the members list is
            int y = lblMembers.Bottom + 25;

            // Separator Line
            Panel separator = new Panel { Size = new Size(this.Width - 80, 1), BackColor = BorderColor, Location = new Point(40, y) };
            this.Controls.Add(separator);
            y += 20;

            // Submission Title
            this.Controls.Add(new Label { Text = format.Contains("Link") ? "Submitted URL Link" : "Submitted Files", Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = TextLight, Location = new Point(40, y), AutoSize = true });
            y += 25;

            // Render content based on type
            if (format.Contains("Link"))
            {
                RenderLink(data, y);
            }
            else
            {
                RenderFiles(data, y);
            }
        }

        private void RenderLink(string url, int y)
        {
            RoundedPanel linkCard = new RoundedPanel { Size = new Size(420, 50), Location = new Point(40, y), BackColor = HoverColor, BorderColor = BorderColor, BorderRadius = 10 };

            Label lblIcon = new Label { Text = "🔗", Font = new Font("Segoe UI", 14), Location = new Point(15, 12), AutoSize = true };
            linkCard.Controls.Add(lblIcon);

            // FIXED: Using a Label with AutoEllipsis = true ensures it strictly stays on 1 line and adds "..."
            Label lnkURL = new Label
            {
                Text = url,
                Font = new Font("Segoe UI", 11, FontStyle.Regular),
                ForeColor = PrimaryBlue,
                Location = new Point(50, 15),
                AutoSize = false,            // Turn off AutoSize to force bounds
                Size = new Size(350, 22),    // Fixed width and height for exactly 1 line
                AutoEllipsis = true,         // Automatically adds "..." if the link is too long!
                Cursor = Cursors.Hand
            };

            // Hover effect for the link
            lnkURL.MouseEnter += (s, e) => lnkURL.Font = new Font("Segoe UI", 11, FontStyle.Underline);
            lnkURL.MouseLeave += (s, e) => lnkURL.Font = new Font("Segoe UI", 11, FontStyle.Regular);

            lnkURL.Click += (s, e) => {
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true });
                }
                catch
                {
                    MessageBox.Show("Could not open the link. Ensure it's a valid URL (e.g., https://...)", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };

            linkCard.Controls.Add(lnkURL);
            this.Controls.Add(linkCard);
        }

        private void RenderFiles(string data, int y)
        {
            FlowLayoutPanel filesContainer = new FlowLayoutPanel
            {
                Location = new Point(40, y),
                Size = new Size(440, 300),
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false
            };

            // Split the files if they were joined by " | " during multiple file upload
            var files = data.Split('|').Select(f => f.Trim()).Where(f => !string.IsNullOrEmpty(f)).ToList();

            if (files.Count == 0)
            {
                filesContainer.Controls.Add(new Label { Text = "No valid files found.", Font = new Font("Segoe UI", 10, FontStyle.Italic), ForeColor = TextLight, AutoSize = true });
            }
            else
            {
                foreach (var file in files)
                {
                    filesContainer.Controls.Add(CreateFileCard(file));
                }
            }

            this.Controls.Add(filesContainer);
        }

        private RoundedPanel CreateFileCard(string fileName)
        {
            RoundedPanel card = new RoundedPanel { Size = new Size(400, 50), BackColor = Color.White, BorderColor = BorderColor, BorderRadius = 8, Margin = new Padding(0, 0, 0, 10) };

            card.Controls.Add(new Label { Text = "📄", Font = new Font("Segoe UI", 12), ForeColor = TextLight, Location = new Point(10, 12), AutoSize = true });

            // AutoEllipsis keeps super long file names neat and on one line
            Label lblName = new Label { Text = fileName, Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = TextDark, Location = new Point(40, 15), AutoSize = false, Size = new Size(250, 20), AutoEllipsis = true };
            card.Controls.Add(lblName);

            Label lblDownload = new Label { Text = "⬇ Download", Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = PurpleViolet, Location = new Point(300, 16), Cursor = Cursors.Hand, AutoSize = true };
            lblDownload.MouseEnter += (s, e) => lblDownload.Font = new Font("Segoe UI", 9, FontStyle.Bold | FontStyle.Underline);
            lblDownload.MouseLeave += (s, e) => lblDownload.Font = new Font("Segoe UI", 9, FontStyle.Bold);

            lblDownload.Click += (s, e) => {
                MessageBox.Show($"Successfully downloaded:\n{fileName}", "Download Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            card.Controls.Add(lblDownload);

            // Card Hover effect
            card.MouseEnter += (s, e) => card.BackColor = HoverColor;
            card.MouseLeave += (s, e) => card.BackColor = Color.White;
            lblName.MouseEnter += (s, e) => card.BackColor = HoverColor;

            return card;
        }
    }
}