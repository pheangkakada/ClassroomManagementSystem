using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using AForge.Video;
using AForge.Video.DirectShow;
using ZXing;
using ClassroomManagementSystem.Components;

namespace ClassroomManagementSystem.Forms
{
    public class QRScannerDialog : Form
    {
        // Clean White Theme Colors
        private readonly Color PrimaryBlue = Color.FromArgb(30, 144, 255);
        private readonly Color BrandGreen = Color.FromArgb(92, 201, 89);
        private readonly Color TextDark = Color.FromArgb(30, 41, 59);
        private readonly Color TextLight = Color.FromArgb(100, 116, 139);
        private readonly Color CardBorder = Color.FromArgb(210, 215, 225);
        private readonly Color AvatarBlue = Color.FromArgb(200, 225, 255);
        private readonly Color BgColor = Color.FromArgb(248, 250, 252);
        private readonly Color ErrorRed = Color.FromArgb(239, 68, 68);

        // Hardware Controls
        private FilterInfoCollection filterInfoCollection;
        private VideoCaptureDevice captureDevice;
        private PictureBox pbCamera;
        private ComboBox cmbCameras;
        private System.Windows.Forms.Timer timer;

        // Form Events & Data
        public event Action<string>? StudentScanned;
        private List<AttendanceRecord> classStudents;
        private string lastScannedId = "";
        private DateTime lastScanTime = DateTime.MinValue;

        // ID Card Elements
        private Panel pnlIdCard;
        private RoundedPanel pnlAvatar;
        private Label lblCardStatus;
        private Label lblId;
        private Label lblName;
        private Label lblGender;
        private Label lblDOB;
        private Label lblDept;
        private Label lblDegree;
        private Label lblAddress;
        private Label lblPhone;
        private Label lblInstructions;

        // Animation & Dragging
        private int scanLineY = 50;
        private int scanDirection = 10;
        private System.Windows.Forms.Timer animationTimer;
        private bool isDragging = false;
        private Point startPoint = new Point(0, 0);

        public QRScannerDialog(List<AttendanceRecord> students)
        {
            this.classStudents = students;

            this.Size = new Size(1050, 620);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.None;
            this.BackColor = Color.White;

            this.Load += (s, e) => {
                GraphicsPath path = new GraphicsPath();
                int r = 25;
                path.AddArc(0, 0, r, r, 180, 90); path.AddArc(this.Width - r, 0, r, r, 270, 90);
                path.AddArc(this.Width - r, this.Height - r, r, r, 0, 90); path.AddArc(0, this.Height - r, r, r, 90, 90);
                path.CloseFigure(); this.Region = new Region(path);
            };

            this.FormClosing += QRScannerDialog_FormClosing;

            InitializeLayout();
            SetupCamera();
        }

        protected override CreateParams CreateParams { get { const int CS_DROPSHADOW = 0x00020000; CreateParams cp = base.CreateParams; cp.ClassStyle |= CS_DROPSHADOW; return cp; } }
        protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; using (GraphicsPath path = new GraphicsPath()) { int r = 25; Rectangle rect = new Rectangle(1, 1, this.Width - 3, this.Height - 3); path.AddArc(rect.X, rect.Y, r, r, 180, 90); path.AddArc(rect.Right - r, rect.Y, r, r, 270, 90); path.AddArc(rect.Right - r, rect.Bottom - r, r, r, 0, 90); path.AddArc(rect.X, rect.Bottom - r, r, r, 90, 90); path.CloseFigure(); using (Pen pen = new Pen(CardBorder, 2)) { e.Graphics.DrawPath(pen, path); } } }

        private void InitializeLayout()
        {
            // --- HEADER PANEL (Draggable) ---
            Panel pnlHeader = new Panel { Size = new Size(this.Width, 60), Location = new Point(0, 0), BackColor = BgColor };
            pnlHeader.MouseDown += (s, e) => { isDragging = true; startPoint = new Point(e.X, e.Y); };
            pnlHeader.MouseMove += (s, e) => { if (isDragging) { Point p = PointToScreen(e.Location); Location = new Point(p.X - this.startPoint.X, p.Y - this.startPoint.Y); } };
            pnlHeader.MouseUp += (s, e) => isDragging = false;
            this.Controls.Add(pnlHeader);

            //Label lblIcon = new Label { Text = "📷", Font = new Font("Segoe UI", 16), ForeColor = PrimaryBlue, Location = new Point(20, 15), AutoSize = true };
            //Label lblTitle = new Label { Text = "Live Attendance Scanner", Font = new Font("Segoe UI", 14, FontStyle.Bold), ForeColor = TextDark, Location = new Point(60, 15), AutoSize = true };
            //lblIcon.MouseDown += (s, e) => { isDragging = true; startPoint = new Point(e.X + lblIcon.Left, e.Y + lblIcon.Top); };
            //lblTitle.MouseDown += (s, e) => { isDragging = true; startPoint = new Point(e.X + lblTitle.Left, e.Y + lblTitle.Top); };

            Label btnClose = new Label { Text = "✕", Font = new Font("Segoe UI", 14, FontStyle.Bold), ForeColor = Color.LightGray, Location = new Point(this.Width - 40, 15), Cursor = Cursors.Hand, AutoSize = true };
            btnClose.Click += (s, e) => this.Close();
            btnClose.MouseEnter += (s, e) => btnClose.ForeColor = ErrorRed;
            btnClose.MouseLeave += (s, e) => btnClose.ForeColor = Color.LightGray;

            //pnlHeader.Controls.Add(lblIcon);
            //pnlHeader.Controls.Add(lblTitle);
            pnlHeader.Controls.Add(btnClose);

            Panel separator = new Panel { Size = new Size(this.Width, 1), BackColor = CardBorder, Location = new Point(0, 60) };
            this.Controls.Add(separator);


            // ==========================================
            // LEFT SIDE: REAL-TIME ID CARD UI
            // ==========================================
            pnlIdCard = new Panel { Size = new Size(550, 320), Location = new Point(40, 120), BackColor = Color.White };
            pnlIdCard.Paint += PnlIdCard_Paint;

            // Clip Panel to rounded corners perfectly
            GraphicsPath cardPath = new GraphicsPath();
            cardPath.AddArc(0, 0, 30, 30, 180, 90); cardPath.AddArc(pnlIdCard.Width - 30, 0, 30, 30, 270, 90);
            cardPath.AddArc(pnlIdCard.Width - 30, pnlIdCard.Height - 30, 30, 30, 0, 90); cardPath.AddArc(0, pnlIdCard.Height - 30, 30, 30, 90, 90);
            cardPath.CloseFigure(); pnlIdCard.Region = new Region(cardPath);

            this.Controls.Add(pnlIdCard);

            lblCardStatus = new Label { Text = "WAITING FOR SCAN", Font = new Font("Segoe UI", 14, FontStyle.Bold), ForeColor = TextLight, Location = new Point(250, 25), AutoSize = true };
            pnlIdCard.Controls.Add(lblCardStatus);

            pnlAvatar = new RoundedPanel { Size = new Size(90, 90), Location = new Point(90, 60), BackColor = AvatarBlue, BorderRadius = 45, BorderColor = AvatarBlue };
            Label lblInitial = new Label { Text = "?", Font = new Font("Segoe UI", 36, FontStyle.Bold), ForeColor = PrimaryBlueDarker(), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
            pnlAvatar.Controls.Add(lblInitial);
            pnlIdCard.Controls.Add(pnlAvatar);

            lblId = new Label { Text = "---", Font = new Font("Segoe UI", 10), ForeColor = TextDark, Location = new Point(90, 160), Size = new Size(90, 20), TextAlign = ContentAlignment.MiddleCenter };
            pnlIdCard.Controls.Add(lblId);

            int infoX = 220; int infoY = 70; int spacing = 28;
            lblName = new Label { Text = "Ready to Scan", Font = new Font("Segoe UI", 16, FontStyle.Bold), ForeColor = TextDark, Location = new Point(infoX, infoY), AutoSize = true };
            pnlIdCard.Controls.Add(lblName); infoY += 35;

            lblGender = AddDetailRow("Gender: ---", infoX, infoY); infoY += spacing;
            lblDOB = AddDetailRow("DOB: ---", infoX, infoY); infoY += spacing;
            lblDept = AddDetailRow("Department: ---", infoX, infoY); infoY += spacing;
            lblDegree = AddDetailRow("Degree: ---", infoX, infoY); infoY += spacing;
            lblAddress = AddDetailRow("Address: ---", infoX, infoY); infoY += 25;
            lblPhone = AddDetailRow("Tel: ---", infoX, infoY);

            lblInstructions = new Label { Text = "Camera is active. Hold a Virtual University student QR code up to the camera to mark them as Present.", Font = new Font("Segoe UI", 12, FontStyle.Regular), ForeColor = TextLight, Size = new Size(550, 50), Location = new Point(40, 470), TextAlign = ContentAlignment.MiddleCenter };
            this.Controls.Add(lblInstructions);

            // ==========================================
            // RIGHT SIDE: CAMERA CONTROLS
            // ==========================================
            Label lblSelect = new Label { Text = "Camera Source:", Location = new Point(620, 85), AutoSize = true, Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = TextLight };
            this.Controls.Add(lblSelect);

            cmbCameras = new ComboBox { Location = new Point(740, 83), Width = 270, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10), BackColor = Color.White };
            this.Controls.Add(cmbCameras);

            pbCamera = new PictureBox
            {
                Location = new Point(620, 120),
                Size = new Size(390, 320),
                BackColor = Color.Black,
                SizeMode = PictureBoxSizeMode.Zoom,
                Cursor = Cursors.Cross
            };
            pbCamera.Paint += PbCamera_Paint;
            this.Controls.Add(pbCamera);

            RoundedButton btnStart = new RoundedButton { Text = "START SCANNING", Location = new Point(620, 460), Size = new Size(390, 50), BackColor = PrimaryBlue, ForeColor = Color.White, Font = new Font("Segoe UI", 12, FontStyle.Bold), BorderRadius = 15, Cursor = Cursors.Hand };
            btnStart.Click += BtnStart_Click;
            this.Controls.Add(btnStart);

            // Setup Animation Timer
            animationTimer = new System.Windows.Forms.Timer { Interval = 16 };
            animationTimer.Tick += (s, e) => {
                scanLineY += scanDirection;
                if (scanLineY >= pbCamera.Height - 40 || scanLineY <= 40) scanDirection *= -1;
                pbCamera.Invalidate();
            };
        }

        private Label AddDetailRow(string text, int x, int y)
        {
            Label lbl = new Label { Text = text, Font = new Font("Segoe UI", 10), ForeColor = TextLight, Location = new Point(x, y), AutoSize = true };
            pnlIdCard.Controls.Add(lbl);
            return lbl;
        }

        private void PnlIdCard_Paint(object? sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            // 1. Draw Green Banner
            using (SolidBrush greenBrush = new SolidBrush(BrandGreen)) { e.Graphics.FillRectangle(greenBrush, 0, 0, 60, pnlIdCard.Height); }

            // 2. Draw "INFORMATION" text
            using (Font font = new Font("Segoe UI", 15, FontStyle.Bold))
            {
                var state = e.Graphics.Save();
                e.Graphics.TranslateTransform(15, pnlIdCard.Height - 30);
                e.Graphics.RotateTransform(-90);
                e.Graphics.DrawString("I N F O R M A T I O N", font, Brushes.White, new PointF(20, 0));
                e.Graphics.Restore(state);
            }

            // 3. Draw Inner Border
            using (GraphicsPath path = new GraphicsPath())
            {
                int r = 30; Rectangle rect = new Rectangle(1, 1, pnlIdCard.Width - 3, pnlIdCard.Height - 3);
                path.AddArc(rect.X, rect.Y, r, r, 180, 90); path.AddArc(rect.Right - r, rect.Y, r, r, 270, 90);
                path.AddArc(rect.Right - r, rect.Bottom - r, r, r, 0, 90); path.AddArc(rect.X, rect.Bottom - r, r, r, 90, 90);
                path.CloseFigure(); using (Pen pen = new Pen(CardBorder, 2)) { e.Graphics.DrawPath(pen, path); }
            }
        }

        private void PbCamera_Paint(object? sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int margin = 20; int length = 40;
            using (Pen bracketPen = new Pen(PrimaryBlue, 4))
            {
                int w = pbCamera.Width; int h = pbCamera.Height;
                g.DrawLine(bracketPen, margin, margin, margin + length, margin); g.DrawLine(bracketPen, margin, margin, margin, margin + length);
                g.DrawLine(bracketPen, w - margin, margin, w - margin - length, margin); g.DrawLine(bracketPen, w - margin, margin, w - margin, margin + length);
                g.DrawLine(bracketPen, margin, h - margin, margin + length, h - margin); g.DrawLine(bracketPen, margin, h - margin, margin, h - margin - length);
                g.DrawLine(bracketPen, w - margin, h - margin, w - margin - length, h - margin); g.DrawLine(bracketPen, w - margin, h - margin, w - margin, h - margin - length);
            }

            if (captureDevice != null && captureDevice.IsRunning)
            {
                using (Pen laserPen = new Pen(Color.FromArgb(180, 30, 144, 255), 3)) { g.DrawLine(laserPen, margin + 10, scanLineY, pbCamera.Width - margin - 10, scanLineY); }
            }
        }

        private void SetupCamera()
        {
            filterInfoCollection = new FilterInfoCollection(FilterCategory.VideoInputDevice);
            foreach (FilterInfo filterInfo in filterInfoCollection) cmbCameras.Items.Add(filterInfo.Name);
            if (cmbCameras.Items.Count > 0) cmbCameras.SelectedIndex = 0;
        }

        private void BtnStart_Click(object? sender, EventArgs e)
        {
            if (cmbCameras.SelectedIndex == -1) return;
            RoundedButton btn = (RoundedButton)sender!;

            if (captureDevice != null && captureDevice.IsRunning)
            {
                timer.Stop(); animationTimer.Stop(); captureDevice.SignalToStop();
                btn.Text = "START SCANNING"; btn.BackColor = PrimaryBlue; pbCamera.Image = null;
            }
            else
            {
                captureDevice = new VideoCaptureDevice(filterInfoCollection[cmbCameras.SelectedIndex].MonikerString);
                captureDevice.NewFrame += CaptureDevice_NewFrame; captureDevice.Start();
                timer = new System.Windows.Forms.Timer { Interval = 400 }; timer.Tick += Timer_Tick; timer.Start();
                animationTimer.Start();
                btn.Text = "STOP CAMERA"; btn.BackColor = ErrorRed;
            }
        }

        private void CaptureDevice_NewFrame(object sender, NewFrameEventArgs eventArgs)
        {
            Image img = (Bitmap)eventArgs.Frame.Clone();
            pbCamera.Invoke((MethodInvoker)delegate { pbCamera.Image = img; });
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            if (pbCamera.Image != null)
            {
                try
                {
                    var barcodeReader = new ZXing.Windows.Compatibility.BarcodeReader();
                    Result result = barcodeReader.Decode((Bitmap)pbCamera.Image);

                    if (result != null)
                    {
                        if (result.Text != lastScannedId || (DateTime.Now - lastScanTime).TotalSeconds > 3)
                        {
                            lastScannedId = result.Text;
                            lastScanTime = DateTime.Now;

                            var scannedStudent = classStudents.FirstOrDefault(s => s.StudentId == result.Text);

                            if (scannedStudent != null)
                            {
                                System.Media.SystemSounds.Asterisk.Play();
                                UpdateIdCardDisplay(scannedStudent, true);

                                pbCamera.BackColor = BrandGreen;
                                System.Threading.Tasks.Task.Delay(150).ContinueWith(_ => pbCamera.Invoke((MethodInvoker)delegate { pbCamera.BackColor = Color.Black; }));

                                StudentScanned?.Invoke(result.Text);
                            }
                            else
                            {
                                System.Media.SystemSounds.Exclamation.Play();
                                UpdateIdCardDisplay(null, false);

                                pbCamera.BackColor = ErrorRed;
                                System.Threading.Tasks.Task.Delay(150).ContinueWith(_ => pbCamera.Invoke((MethodInvoker)delegate { pbCamera.BackColor = Color.Black; }));
                            }
                        }
                    }
                }
                catch { }
            }
        }

        private void UpdateIdCardDisplay(AttendanceRecord? student, bool success)
        {
            pnlAvatar.Controls.Clear();

            if (success && student != null)
            {
                lblCardStatus.Text = "✓ MARKED PRESENT";
                lblCardStatus.ForeColor = BrandGreen;

                lblName.Text = student.StudentName;
                lblId.Text = student.StudentId;
                lblGender.Text = student.Gender;
                lblDOB.Text = student.DOB;
                lblDept.Text = student.Department;
                lblDegree.Text = student.Degree;
                lblAddress.Text = student.Address;
                lblPhone.Text = "Tel: " + student.Phone;

                if (student.ProfilePicture != null && student.ProfilePicture.Length > 0)
                {
                    PictureBox pb = new PictureBox { Size = new Size(90, 90), SizeMode = PictureBoxSizeMode.Zoom };
                    GraphicsPath path = new GraphicsPath(); path.AddEllipse(0, 0, 90, 90); pb.Region = new Region(path);
                    using (var ms = new MemoryStream(student.ProfilePicture)) pb.Image = Image.FromStream(ms);
                    pnlAvatar.Controls.Add(pb);
                }
                else
                {
                    Label lblInitial = new Label { Text = student.StudentName.Substring(0, 1), Font = new Font("Segoe UI", 36, FontStyle.Bold), ForeColor = PrimaryBlueDarker(), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
                    pnlAvatar.Controls.Add(lblInitial);
                }
            }
            else
            {
                lblCardStatus.Text = "✕ INVALID STUDENT";
                lblCardStatus.ForeColor = ErrorRed;
                lblName.Text = "Record Not Found";
                lblId.Text = lastScannedId;
                lblGender.Text = "---"; lblDOB.Text = "---"; lblDept.Text = "---";
                lblDegree.Text = "---"; lblAddress.Text = "---"; lblPhone.Text = "---";

                Label lblErr = new Label { Text = "?", Font = new Font("Segoe UI", 36, FontStyle.Bold), ForeColor = ErrorRed, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
                pnlAvatar.Controls.Add(lblErr);
            }
        }

        private Color PrimaryBlueDarker() => Color.FromArgb(20, 100, 200);

        private void QRScannerDialog_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (captureDevice != null && captureDevice.IsRunning) { captureDevice.SignalToStop(); captureDevice.WaitForStop(); }
            if (timer != null) timer.Stop();
            if (animationTimer != null) animationTimer.Stop();
        }
    }
}