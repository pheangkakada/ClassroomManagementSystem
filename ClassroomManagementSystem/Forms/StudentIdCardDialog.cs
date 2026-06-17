using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using ClassroomManagementSystem.Components;
using ClassroomManagementSystem.Helpers;

namespace ClassroomManagementSystem.Forms
{
    public class StudentIdCardDialog : Form
    {
        private readonly Color BrandGreen = Color.FromArgb(92, 201, 89);
        private readonly Color TextDark = Color.FromArgb(30, 41, 59);
        private readonly Color TextLight = Color.FromArgb(71, 85, 105);
        private readonly Color AvatarBlue = Color.FromArgb(200, 225, 255);
        private readonly Color CardBorder = Color.FromArgb(210, 215, 225);

        private AttendanceRecord Student;

        public StudentIdCardDialog(AttendanceRecord student)
        {
            this.Student = student;
            this.Size = new Size(550, 320);
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.White;

            this.Load += (s, e) => {
                GraphicsPath path = new GraphicsPath();
                path.AddArc(0, 0, 30, 30, 180, 90);
                path.AddArc(this.Width - 30, 0, 30, 30, 270, 90);
                path.AddArc(this.Width - 30, this.Height - 30, 30, 30, 0, 90);
                path.AddArc(0, this.Height - 30, 30, 30, 90, 90);
                path.CloseFigure();
                this.Region = new Region(path);
            };

            InitializeLayout();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                const int CS_DROPSHADOW = 0x00020000;
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= CS_DROPSHADOW;
                return cp;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            // Green side banner
            using (SolidBrush greenBrush = new SolidBrush(BrandGreen))
            {
                e.Graphics.FillRectangle(greenBrush, 0, 0, 60, this.Height);
            }

            // Rotated "INFORMATION" text
            using (Font font = new Font("Segoe UI", 15, FontStyle.Bold))
            {
                var state = e.Graphics.Save();
                e.Graphics.TranslateTransform(15, this.Height - 30);
                e.Graphics.RotateTransform(-90);
                e.Graphics.DrawString("I N F O R M A T I O N", font, Brushes.White, new PointF(20, 0));
                e.Graphics.Restore(state);
            }

            // Rounded Card Border
            using (GraphicsPath path = new GraphicsPath())
            {
                int r = 30;
                Rectangle rect = new Rectangle(1, 1, this.Width - 3, this.Height - 3);

                path.AddArc(rect.X, rect.Y, r, r, 180, 90);
                path.AddArc(rect.Right - r, rect.Y, r, r, 270, 90);
                path.AddArc(rect.Right - r, rect.Bottom - r, r, r, 0, 90);
                path.AddArc(rect.X, rect.Bottom - r, r, r, 90, 90);
                path.CloseFigure();

                using (Pen pen = new Pen(CardBorder, 2))
                {
                    e.Graphics.DrawPath(pen, path);
                }
            }
        }

        private void InitializeLayout()
        {
            Label btnClose = new Label { Text = "✕", Font = new Font("Segoe UI", 12, FontStyle.Bold), ForeColor = Color.LightGray, Location = new Point(this.Width - 30, 10), Cursor = Cursors.Hand, AutoSize = true };
            btnClose.Click += (s, e) => this.Close();
            btnClose.MouseEnter += (s, e) => btnClose.ForeColor = Color.Red;
            btnClose.MouseLeave += (s, e) => btnClose.ForeColor = Color.LightGray;
            this.Controls.Add(btnClose);

            this.Controls.Add(new Label { Text = "STUDENT ID CARD", Font = new Font("Segoe UI", 14, FontStyle.Bold), ForeColor = BrandGreen, Location = new Point(250, 25), AutoSize = true });

            // ==========================================
            // SQUARE BOX AVATAR LOGIC
            // ==========================================
            if (Student.ProfilePicture != null && Student.ProfilePicture.Length > 0)
            {
                PictureBox pbAvatar = new PictureBox
                {
                    Size = new Size(90, 90),
                    Location = new Point(90, 60),
                    BackColor = Color.White,
                    SizeMode = PictureBoxSizeMode.Zoom // Fits the image nicely inside the box
                };

                using (var ms = new MemoryStream(Student.ProfilePicture))
                {
                    pbAvatar.Image = Image.FromStream(ms);
                }

                // Draw a sleek, sharp 2px border around the square image
                pbAvatar.Paint += (s, e) =>
                {
                    using (Pen pen = new Pen(Color.FromArgb(226, 232, 240), 2))
                    {
                        e.Graphics.DrawRectangle(pen, 1, 1, pbAvatar.Width - 3, pbAvatar.Height - 3);
                    }
                };

                this.Controls.Add(pbAvatar);
            }
            else
            {
                // Fallback: Blue Square Box with Name Initial
                Panel pnlInitial = new Panel
                {
                    Size = new Size(90, 90),
                    Location = new Point(90, 60),
                    BackColor = AvatarBlue
                };

                Label lblInitial = new Label
                {
                    Text = Student.StudentName.Substring(0, 1).ToUpper(),
                    Font = new Font("Segoe UI", 36, FontStyle.Bold),
                    ForeColor = PrimaryBlueDarker(),
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter
                };

                pnlInitial.Controls.Add(lblInitial);

                // Add the same sharp border to the fallback box
                pnlInitial.Paint += (s, e) =>
                {
                    using (Pen pen = new Pen(Color.FromArgb(226, 232, 240), 2))
                    {
                        e.Graphics.DrawRectangle(pen, 1, 1, pnlInitial.Width - 3, pnlInitial.Height - 3);
                    }
                };

                this.Controls.Add(pnlInitial);
            }

            // Student ID below photo
            this.Controls.Add(new Label { Text = Student.StudentId, Font = new Font("Segoe UI", 10), ForeColor = TextDark, Location = new Point(90, 160), Size = new Size(90, 20), TextAlign = ContentAlignment.MiddleCenter });

            // ==========================================
            // REAL GENERATED QR CODE 
            // ==========================================
            PictureBox pbQR = new PictureBox
            {
                Size = new Size(80, 80),
                Location = new Point(95, 190),
                BackColor = Color.White,
                SizeMode = PictureBoxSizeMode.Zoom
            };
            pbQR.Image = QRCodeHelper.GenerateQRCode(Student.StudentId);
            this.Controls.Add(pbQR);

            // ==========================================
            // TEXT INFORMATION ALIGNMENT
            // ==========================================
            int infoX = 220;
            int infoY = 70;
            int spacing = 28;

            this.Controls.Add(new Label { Text = Student.StudentName, Font = new Font("Segoe UI", 16, FontStyle.Bold), ForeColor = TextDark, Location = new Point(infoX, infoY), AutoSize = true });
            infoY += 35;

            AddDetailRow(Student.Gender, infoX, infoY); infoY += spacing;
            AddDetailRow(Student.DOB, infoX, infoY); infoY += spacing;
            AddDetailRow(Student.Department, infoX, infoY); infoY += spacing;
            AddDetailRow(Student.Degree, infoX, infoY); infoY += spacing;

            AddDetailRow(Student.Address, infoX, infoY); infoY += 25;
            AddDetailRow("Tel: " + Student.Phone, infoX, infoY);
        }

        private void AddDetailRow(string text, int x, int y)
        {
            this.Controls.Add(new Label { Text = text, Font = new Font("Segoe UI", 10), ForeColor = TextLight, Location = new Point(x, y), AutoSize = true });
        }

        private Color PrimaryBlueDarker() => Color.FromArgb(20, 100, 200);
    }
}