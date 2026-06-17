using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Forms;
using AForge.Video;
using AForge.Video.DirectShow;
using ClassroomManagementSystem.Components;
using OpenCvSharp;
using OpenCvSharp.Extensions;
using OpenCvSharp.Dnn;

namespace ClassroomManagementSystem.Forms
{
    public class FaceScannerDialog : Form
    {
        // Clean White Theme Colors
        private readonly Color PurpleViolet = Color.FromArgb(139, 92, 246);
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
        private RoundedButton btnStart;

        public event Action<string>? StudentScanned;
        private List<AttendanceRecord> classStudents;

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

        // UI State
        private bool isDragging = false;
        private System.Drawing.Point startPoint = new System.Drawing.Point(0, 0);
        private string lastUiState = "WAITING";

        // ==========================================
        // SMART DEEP LEARNING (DNN) 128D EMBEDDINGS
        // ==========================================
        private Net faceDetectorNet; 
        private Net faceEmbedderNet; 

        // រក្សាទុកកូដមុខ 128 ខ្ទង់របស់សិស្សម្នាក់ៗ
        private Dictionary<AttendanceRecord, float[]> studentEmbeddings = new Dictionary<AttendanceRecord, float[]>();
        private bool isModelTrained = false;

        public FaceScannerDialog(List<AttendanceRecord> students)
        {
            this.classStudents = students;

            this.Size = new System.Drawing.Size(1050, 620);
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

            this.FormClosing += FaceScannerDialog_FormClosing;

            InitializeLayout();
            SetupCamera();

            this.Shown += async (s, e) => await InitializeDeepLearningAI();
        }

        protected override CreateParams CreateParams { get { const int CS_DROPSHADOW = 0x00020000; CreateParams cp = base.CreateParams; cp.ClassStyle |= CS_DROPSHADOW; return cp; } }
        protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; using (GraphicsPath path = new GraphicsPath()) { int r = 25; System.Drawing.Rectangle rect = new System.Drawing.Rectangle(1, 1, this.Width - 3, this.Height - 3); path.AddArc(rect.X, rect.Y, r, r, 180, 90); path.AddArc(rect.Right - r, rect.Y, r, r, 270, 90); path.AddArc(rect.Right - r, rect.Bottom - r, r, r, 0, 90); path.AddArc(rect.X, rect.Bottom - r, r, r, 90, 90); path.CloseFigure(); using (Pen pen = new Pen(CardBorder, 2)) { e.Graphics.DrawPath(pen, path); } } }

        private async Task InitializeDeepLearningAI()
        {
            try
            {
                string protoTxt = "deploy.prototxt";
                string caffeModel = "res10_300x300_ssd_iter_140000_fp16.caffemodel";
                string torchModel = "openface.nn4.small2.v1.t7"; // ម៉ូដែលថ្មី សម្រាប់ចំណាំមុខ

                if (!File.Exists(protoTxt) || !File.Exists(caffeModel) || !File.Exists(torchModel))
                {
                    this.Invoke((MethodInvoker)delegate {
                        lblCardStatus.Text = "DOWNLOADING AI MODELS...";
                        lblCardStatus.ForeColor = PurpleViolet;
                    });

                    using (var client = new HttpClient())
                    {
                        System.Net.ServicePointManager.SecurityProtocol = System.Net.SecurityProtocolType.Tls12;
                        client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0");

                        if (!File.Exists(protoTxt))
                        {
                            var bytes = await client.GetByteArrayAsync("https://raw.githubusercontent.com/opencv/opencv/master/samples/dnn/face_detector/deploy.prototxt");
                            File.WriteAllBytes(protoTxt, bytes);
                        }
                        if (!File.Exists(caffeModel))
                        {
                            var bytes = await client.GetByteArrayAsync("https://raw.githubusercontent.com/opencv/opencv_3rdparty/dnn_samples_face_detector_20180205_fp16/res10_300x300_ssd_iter_140000_fp16.caffemodel");
                            File.WriteAllBytes(caffeModel, bytes);
                        }
                        // Download the SMART Recognition Model (OpenFace 128D)
                        if (!File.Exists(torchModel))
                        {
                            var bytes = await client.GetByteArrayAsync("https://storage.cmusatyalab.org/openface-models/nn4.small2.v1.t7");
                            File.WriteAllBytes(torchModel, bytes);
                        }
                    }
                }

                this.Invoke((MethodInvoker)delegate { lblCardStatus.Text = "LOADING AI ENGINE..."; });

                faceDetectorNet = CvDnn.ReadNetFromCaffe(protoTxt, caffeModel);
                faceEmbedderNet = CvDnn.ReadNetFromTorch(torchModel); // ម៉ូដែលឆ្លាតវៃ

                await Task.Run(() => TrainAIFromStudentProfiles());
            }
            catch (Exception ex)
            {
                this.Invoke((MethodInvoker)delegate {
                    lblCardStatus.Text = "NETWORK ERROR";
                    lblCardStatus.ForeColor = ErrorRed;
                    MessageBox.Show("Failed to download AI Models.\n\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                });
            }
        }

        private void TrainAIFromStudentProfiles()
        {
            studentEmbeddings.Clear();

            foreach (var student in classStudents)
            {
                if (student.ProfilePicture != null && student.ProfilePicture.Length > 0)
                {
                    try
                    {
                        using (var ms = new MemoryStream(student.ProfilePicture))
                        using (var bmp = new Bitmap(ms))
                        using (Mat imgMat = BitmapConverter.ToMat(bmp))
                        using (Mat bgrMat = new Mat())
                        {
                            if (imgMat.Channels() == 4) Cv2.CvtColor(imgMat, bgrMat, ColorConversionCodes.BGRA2BGR);
                            else imgMat.CopyTo(bgrMat);

                            // ១. ចាប់ទីតាំងមុខពីរូបថតក្នុង Database
                            using (var blob = CvDnn.BlobFromImage(bgrMat, 1.0, new OpenCvSharp.Size(300, 300), new Scalar(104, 117, 123), false, false))
                            {
                                faceDetectorNet.SetInput(blob, "data");
                                using (var detection = faceDetectorNet.Forward("detection_out"))
                                using (var detectionMat = Mat.FromPixelData(detection.Size(2), detection.Size(3), MatType.CV_32F, detection.Ptr(0)))
                                {
                                    float bestConf = 0;
                                    OpenCvSharp.Rect bestFace = new OpenCvSharp.Rect();

                                    for (int i = 0; i < detectionMat.Rows; i++)
                                    {
                                        float conf = detectionMat.At<float>(i, 2);
                                        if (conf > bestConf && conf > 0.6f)
                                        {
                                            bestConf = conf;
                                            int x1 = Math.Max(0, (int)(detectionMat.At<float>(i, 3) * bgrMat.Cols));
                                            int y1 = Math.Max(0, (int)(detectionMat.At<float>(i, 4) * bgrMat.Rows));
                                            int x2 = Math.Min(bgrMat.Cols - 1, (int)(detectionMat.At<float>(i, 5) * bgrMat.Cols));
                                            int y2 = Math.Min(bgrMat.Rows - 1, (int)(detectionMat.At<float>(i, 6) * bgrMat.Rows));
                                            bestFace = new OpenCvSharp.Rect(x1, y1, x2 - x1, y2 - y1);
                                        }
                                    }

                                    // ២. បំប្លែងមុខសិស្សទៅជាកូដ 128D (Face Embeddings)
                                    if (bestConf > 0)
                                    {
                                        using (Mat faceRoi = new Mat(bgrMat, bestFace))
                                        using (Mat embedBlob = CvDnn.BlobFromImage(faceRoi, 1.0 / 255.0, new OpenCvSharp.Size(96, 96), new Scalar(0, 0, 0), true, false))
                                        {
                                            faceEmbedderNet.SetInput(embedBlob);
                                            using (Mat embedMat = faceEmbedderNet.Forward())
                                            {
                                                float[] embedding = new float[128];
                                                System.Runtime.InteropServices.Marshal.Copy(embedMat.Data, embedding, 0, 128);
                                                studentEmbeddings[student] = embedding; // រក្សាទុកកូដមុខនេះ
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                    catch { }
                }
            }

            if (studentEmbeddings.Count > 0)
            {
                isModelTrained = true;
                this.Invoke((MethodInvoker)delegate {
                    lblCardStatus.Text = $"✓ AI READY ({studentEmbeddings.Count} SMART SECURE PROFILES)";
                    lblCardStatus.ForeColor = BrandGreen;
                    btnStart.Enabled = true;
                    btnStart.BackColor = PurpleViolet;
                    btnStart.Text = "ACTIVATE AI CAMERA";
                });
            }
            else
            {
                this.Invoke((MethodInvoker)delegate {
                    lblCardStatus.Text = "NO DB PROFILES TO TRAIN";
                    lblCardStatus.ForeColor = ErrorRed;
                    btnStart.Enabled = true;
                    btnStart.BackColor = PurpleViolet;
                    btnStart.Text = "ACTIVATE AI CAMERA";
                });
            }
        }

        // រូបមន្តគណិតវិទ្យាប្រៀបធៀបភាគរយភាពដូចគ្នា (Cosine Similarity)
        private double GetCosineSimilarity(float[] vectorA, float[] vectorB)
        {
            double dotProduct = 0.0, normA = 0.0, normB = 0.0;
            for (int i = 0; i < vectorA.Length; i++)
            {
                dotProduct += vectorA[i] * vectorB[i];
                normA += vectorA[i] * vectorA[i];
                normB += vectorB[i] * vectorB[i];
            }
            if (normA == 0 || normB == 0) return 0;
            return dotProduct / (Math.Sqrt(normA) * Math.Sqrt(normB));
        }

        private void InitializeLayout()
        {
            Panel pnlHeader = new Panel { Size = new System.Drawing.Size(this.Width, 60), Location = new System.Drawing.Point(0, 0), BackColor = BgColor };
            pnlHeader.MouseDown += (s, e) => { isDragging = true; startPoint = new System.Drawing.Point(e.X, e.Y); };
            pnlHeader.MouseMove += (s, e) => { if (isDragging) { System.Drawing.Point p = PointToScreen(e.Location); Location = new System.Drawing.Point(p.X - this.startPoint.X, p.Y - this.startPoint.Y); } };
            pnlHeader.MouseUp += (s, e) => isDragging = false;
            this.Controls.Add(pnlHeader);

            Label lblIcon = new Label { Text = "🧠", Font = new Font("Segoe UI", 16), ForeColor = PurpleViolet, Location = new System.Drawing.Point(20, 15), AutoSize = true };
            Label lblTitle = new Label { Text = "Smart DNN Face Recognition", Font = new Font("Segoe UI", 14, FontStyle.Bold), ForeColor = TextDark, Location = new System.Drawing.Point(60, 15), AutoSize = true };
            lblIcon.MouseDown += (s, e) => { isDragging = true; startPoint = new System.Drawing.Point(e.X + lblIcon.Left, e.Y + lblIcon.Top); };
            lblTitle.MouseDown += (s, e) => { isDragging = true; startPoint = new System.Drawing.Point(e.X + lblTitle.Left, e.Y + lblTitle.Top); };

            Label btnClose = new Label { Text = "✕", Font = new Font("Segoe UI", 14, FontStyle.Bold), ForeColor = Color.LightGray, Location = new System.Drawing.Point(this.Width - 40, 15), Cursor = Cursors.Hand, AutoSize = true };
            btnClose.Click += (s, e) => this.Close();
            btnClose.MouseEnter += (s, e) => btnClose.ForeColor = ErrorRed;
            btnClose.MouseLeave += (s, e) => btnClose.ForeColor = Color.LightGray;

            pnlHeader.Controls.Add(lblIcon); pnlHeader.Controls.Add(lblTitle); pnlHeader.Controls.Add(btnClose);
            this.Controls.Add(new Panel { Size = new System.Drawing.Size(this.Width, 1), BackColor = CardBorder, Location = new System.Drawing.Point(0, 60) });

            pnlIdCard = new Panel { Size = new System.Drawing.Size(550, 320), Location = new System.Drawing.Point(40, 120), BackColor = Color.White };
            pnlIdCard.Paint += PnlIdCard_Paint;

            GraphicsPath cardPath = new GraphicsPath();
            cardPath.AddArc(0, 0, 30, 30, 180, 90); cardPath.AddArc(pnlIdCard.Width - 30, 0, 30, 30, 270, 90);
            cardPath.AddArc(pnlIdCard.Width - 30, pnlIdCard.Height - 30, 30, 30, 0, 90); cardPath.AddArc(0, pnlIdCard.Height - 30, 30, 30, 90, 90);
            cardPath.CloseFigure(); pnlIdCard.Region = new Region(cardPath);
            this.Controls.Add(pnlIdCard);

            lblCardStatus = new Label { Text = "INITIALIZING AI...", Font = new Font("Segoe UI", 14, FontStyle.Bold), ForeColor = TextLight, Location = new System.Drawing.Point(250, 25), AutoSize = true };
            pnlIdCard.Controls.Add(lblCardStatus);

            pnlAvatar = new RoundedPanel { Size = new System.Drawing.Size(90, 90), Location = new System.Drawing.Point(90, 60), BackColor = AvatarBlue, BorderRadius = 45, BorderColor = AvatarBlue };
            Label lblInitial = new Label { Text = "?", Font = new Font("Segoe UI", 36, FontStyle.Bold), ForeColor = Color.FromArgb(20, 100, 200), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
            pnlAvatar.Controls.Add(lblInitial);
            pnlIdCard.Controls.Add(pnlAvatar);

            lblId = new Label { Text = "---", Font = new Font("Segoe UI", 10), ForeColor = TextDark, Location = new System.Drawing.Point(90, 160), Size = new System.Drawing.Size(90, 20), TextAlign = ContentAlignment.MiddleCenter };
            pnlIdCard.Controls.Add(lblId);

            int infoX = 220; int infoY = 65; int spacing = 26;
            lblName = new Label { Text = "Camera Offline", Font = new Font("Segoe UI", 16, FontStyle.Bold), ForeColor = TextDark, Location = new System.Drawing.Point(infoX, infoY), AutoSize = true };
            pnlIdCard.Controls.Add(lblName); infoY += 35;

            lblGender = AddDetailRow("Gender: ---", infoX, infoY); infoY += spacing;
            lblDOB = AddDetailRow("DOB: ---", infoX, infoY); infoY += spacing;
            lblDept = AddDetailRow("Department: ---", infoX, infoY); infoY += spacing;
            lblDegree = AddDetailRow("Degree: ---", infoX, infoY); infoY += spacing;
            lblAddress = AddDetailRow("Address: ---", infoX, infoY); infoY += spacing;
            lblPhone = AddDetailRow("Tel: ---", infoX, infoY);

            Label lblSelect = new Label { Text = "Camera Source:", Location = new System.Drawing.Point(620, 85), AutoSize = true, Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = TextLight };
            this.Controls.Add(lblSelect);

            cmbCameras = new ComboBox { Location = new System.Drawing.Point(740, 83), Width = 270, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10), BackColor = Color.White };
            this.Controls.Add(cmbCameras);

            pbCamera = new PictureBox
            {
                Location = new System.Drawing.Point(620, 120),
                Size = new System.Drawing.Size(390, 320),
                BackColor = Color.Black,
                SizeMode = PictureBoxSizeMode.Zoom
            };
            this.Controls.Add(pbCamera);

            btnStart = new RoundedButton { Text = "LOADING AI ENGINE...", Enabled = false, Location = new System.Drawing.Point(620, 460), Size = new System.Drawing.Size(390, 50), BackColor = Color.Gray, ForeColor = Color.White, Font = new Font("Segoe UI", 12, FontStyle.Bold), BorderRadius = 15, Cursor = Cursors.Hand };
            btnStart.Click += BtnStart_Click;
            this.Controls.Add(btnStart);
        }

        private Label AddDetailRow(string text, int x, int y)
        {
            Label lbl = new Label { Text = text, Font = new Font("Segoe UI", 11), ForeColor = TextLight, Location = new System.Drawing.Point(x, y), AutoSize = true };
            pnlIdCard.Controls.Add(lbl);
            return lbl;
        }

        private void PnlIdCard_Paint(object? sender, PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            using (SolidBrush greenBrush = new SolidBrush(BrandGreen)) { e.Graphics.FillRectangle(greenBrush, 0, 0, 60, pnlIdCard.Height); }
            using (Font font = new Font("Segoe UI", 15, FontStyle.Bold))
            {
                var state = e.Graphics.Save();
                e.Graphics.TranslateTransform(15, pnlIdCard.Height - 30);
                e.Graphics.RotateTransform(-90);
                e.Graphics.DrawString("I N F O R M A T I O N", font, Brushes.White, new PointF(20, 0));
                e.Graphics.Restore(state);
            }
            using (GraphicsPath path = new GraphicsPath())
            {
                int r = 30; System.Drawing.Rectangle rect = new System.Drawing.Rectangle(1, 1, pnlIdCard.Width - 3, pnlIdCard.Height - 3);
                path.AddArc(rect.X, rect.Y, r, r, 180, 90); path.AddArc(rect.Right - r, rect.Y, r, r, 270, 90);
                path.AddArc(rect.Right - r, rect.Bottom - r, r, r, 0, 90); path.AddArc(rect.X, rect.Bottom - r, r, r, 90, 90);
                path.CloseFigure(); using (Pen pen = new Pen(CardBorder, 2)) { e.Graphics.DrawPath(pen, path); }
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
            if (cmbCameras.SelectedIndex == -1 || faceDetectorNet == null || faceEmbedderNet == null) return;

            if (captureDevice != null && captureDevice.IsRunning)
            {
                captureDevice.SignalToStop();
                btnStart.Text = "ACTIVATE AI CAMERA"; btnStart.BackColor = PurpleViolet; pbCamera.Image = null;
                ResetIdCardUI();
            }
            else
            {
                captureDevice = new VideoCaptureDevice(filterInfoCollection[cmbCameras.SelectedIndex].MonikerString);
                if (captureDevice.VideoCapabilities.Length > 0) captureDevice.VideoResolution = captureDevice.VideoCapabilities[0];
                captureDevice.NewFrame += CaptureDevice_NewFrame;
                captureDevice.Start();
                btnStart.Text = "STOP CAMERA"; btnStart.BackColor = ErrorRed;
            }
        }

        // ==========================================
        // SMART LIVE FACE RECOGNITION (COSINE SIMILARITY)
        // ==========================================
        private void CaptureDevice_NewFrame(object sender, NewFrameEventArgs eventArgs)
        {
            if (faceDetectorNet == null || faceEmbedderNet == null || !isModelTrained) return;

            Bitmap bmp = (Bitmap)eventArgs.Frame.Clone();

            try
            {
                using (Mat mat = BitmapConverter.ToMat(bmp))
                using (Mat bgrMat = new Mat())
                {
                    if (mat.Channels() == 4) Cv2.CvtColor(mat, bgrMat, ColorConversionCodes.BGRA2BGR);
                    else mat.CopyTo(bgrMat);

                    int frameHeight = bgrMat.Rows;
                    int frameWidth = bgrMat.Cols;

                    // ១. ចាប់ទីតាំងមុខ (Face Detection)
                    using (var blob = CvDnn.BlobFromImage(bgrMat, 1.0, new OpenCvSharp.Size(300, 300), new Scalar(104, 117, 123), false, false))
                    {
                        faceDetectorNet.SetInput(blob, "data");
                        using (var detection = faceDetectorNet.Forward("detection_out"))
                        using (var detectionMat = Mat.FromPixelData(detection.Size(2), detection.Size(3), MatType.CV_32F, detection.Ptr(0)))
                        {
                            bool anyMatch = false;
                            AttendanceRecord? bestMatchRecord = null;
                            bool faceDetected = false;

                            using (Graphics g = Graphics.FromImage(bmp))
                            {
                                g.SmoothingMode = SmoothingMode.AntiAlias;

                                for (int i = 0; i < detectionMat.Rows; i++)
                                {
                                    float conf = detectionMat.At<float>(i, 2);
                                    if (conf > 0.80f) // ទំនុកចិត្តអប្បបរមា 80% ថាវាជាមុខមនុស្ស
                                    {
                                        faceDetected = true;

                                        int x1 = Math.Max(0, (int)(detectionMat.At<float>(i, 3) * frameWidth));
                                        int y1 = Math.Max(0, (int)(detectionMat.At<float>(i, 4) * frameHeight));
                                        int x2 = Math.Min(frameWidth - 1, (int)(detectionMat.At<float>(i, 5) * frameWidth));
                                        int y2 = Math.Min(frameHeight - 1, (int)(detectionMat.At<float>(i, 6) * frameHeight));

                                        if (x2 <= x1 || y2 <= y1) continue;

                                        OpenCvSharp.Rect faceRect = new OpenCvSharp.Rect(x1, y1, x2 - x1, y2 - y1);
                                        bool isMatch = false;
                                        AttendanceRecord? matchedStudent = null;
                                        double maxSimilarity = 0.0;

                                        // 128D 
                                        using (Mat faceRoi = new Mat(bgrMat, faceRect))
                                        using (Mat embedBlob = CvDnn.BlobFromImage(faceRoi, 1.0 / 255.0, new OpenCvSharp.Size(96, 96), new Scalar(0, 0, 0), true, false))
                                        {
                                            faceEmbedderNet.SetInput(embedBlob);
                                            using (Mat liveEmbedMat = faceEmbedderNet.Forward())
                                            {
                                                float[] liveEmbedding = new float[128];
                                                System.Runtime.InteropServices.Marshal.Copy(liveEmbedMat.Data, liveEmbedding, 0, 128);

                                                // ៣. ប្រៀបធៀបជាមួយ Database សិស្សទាំងអស់ តាមរយៈ Cosine Similarity
                                                foreach (var kvp in studentEmbeddings)
                                                {
                                                    double similarity = GetCosineSimilarity(liveEmbedding, kvp.Value);
                                                    if (similarity > maxSimilarity)
                                                    {
                                                        maxSimilarity = similarity;
                                                        matchedStudent = kvp.Key;
                                                    }
                                                }
                                            }
                                        }

                                        // Threshold កាត់ក្តី (០.៦៥ គឺ ៦៥% ដូចគ្នា)
                                        if (maxSimilarity > 0.65f && matchedStudent != null)
                                        {
                                            isMatch = true;
                                            anyMatch = true;
                                            bestMatchRecord = matchedStudent;
                                        }

                                        // គូរប្រអប់ Tracking
                                        System.Drawing.Rectangle drwRect = new System.Drawing.Rectangle(x1, y1, x2 - x1, y2 - y1);
                                        Color boxColor = isMatch ? BrandGreen : ErrorRed;

                                        using (Pen pen = new Pen(boxColor, 3))
                                            g.DrawRectangle(pen, drwRect);

                                        using (Font font = new Font("Consolas", 14, FontStyle.Bold))
                                        {
                                            string labelText = isMatch ? $"{matchedStudent!.StudentName} ({(maxSimilarity * 100):0}%)" : "Unknown Face";
                                            SizeF textSize = g.MeasureString(labelText, font);
                                            RectangleF bgRect = new RectangleF(x1, y1 - 28, textSize.Width + 6, textSize.Height + 4);
                                            g.FillRectangle(new SolidBrush(Color.FromArgb(180, 0, 0, 0)), bgRect);
                                            g.DrawString(labelText, font, new SolidBrush(boxColor), x1 + 3, y1 - 26);
                                        }
                                    }
                                }
                            }

                            // STICKY ID LOGIC
                            if (anyMatch && bestMatchRecord != null)
                            {
                                this.Invoke((MethodInvoker)delegate { ProcessSuccessfulFaceMatch(bestMatchRecord); });
                            }
                            else if (faceDetected)
                            {
                                if (!lastUiState.StartsWith("MATCH_"))
                                {
                                    this.Invoke((MethodInvoker)delegate { ProcessUnknownFace(); });
                                }
                            }
                        }
                    }
                }
            }
            catch { }

            pbCamera.Invoke((MethodInvoker)delegate {
                Image old = pbCamera.Image;
                pbCamera.Image = bmp;
                old?.Dispose();
            });
        }

        private void ProcessUnknownFace()
        {
            if (lastUiState == "UNKNOWN") return;
            lastUiState = "UNKNOWN";

            System.Media.SystemSounds.Exclamation.Play();

            pnlAvatar.Controls.Clear();
            lblCardStatus.Text = "✕ SECURE ACCESS DENIED";
            lblCardStatus.ForeColor = ErrorRed;

            lblName.Text = "Unknown Face";
            lblId.Text = "---";
            lblGender.Text = "Gender: ---";
            lblDOB.Text = "DOB: ---";
            lblDept.Text = "Department: ---";
            lblDegree.Text = "Degree: ---";
            lblAddress.Text = "Address: ---";
            lblPhone.Text = "Tel: ---";

            Label lblErr = new Label { Text = "!", Font = new Font("Segoe UI", 36, FontStyle.Bold), ForeColor = ErrorRed, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
            pnlAvatar.Controls.Add(lblErr);
        }

        private void ProcessSuccessfulFaceMatch(AttendanceRecord student)
        {
            if (lastUiState == "MATCH_" + student.StudentId) return;

            lastUiState = "MATCH_" + student.StudentId;

            System.Media.SystemSounds.Asterisk.Play();

            pnlAvatar.Controls.Clear();
            lblCardStatus.Text = "✓ IDENTITY CONFIRMED";
            lblCardStatus.ForeColor = BrandGreen;

            lblName.Text = student.StudentName;
            lblId.Text = student.StudentId;
            lblGender.Text = "Gender: " + student.Gender;
            lblDOB.Text = "DOB: " + student.DOB;
            lblDept.Text = "Department: " + student.Department;
            lblDegree.Text = "Degree: " + student.Degree;
            lblAddress.Text = "Address: " + student.Address;
            lblPhone.Text = "Tel: " + student.Phone;

            if (student.ProfilePicture != null && student.ProfilePicture.Length > 0)
            {
                PictureBox pb = new PictureBox { Size = new System.Drawing.Size(90, 90), SizeMode = PictureBoxSizeMode.Zoom };
                GraphicsPath path = new GraphicsPath(); path.AddEllipse(0, 0, 90, 90); pb.Region = new Region(path);
                using (var ms = new MemoryStream(student.ProfilePicture)) pb.Image = Image.FromStream(ms);
                pnlAvatar.Controls.Add(pb);
            }
            else
            {
                Label lblInitial = new Label { Text = student.StudentName.Substring(0, 1), Font = new Font("Segoe UI", 36, FontStyle.Bold), ForeColor = Color.FromArgb(20, 100, 200), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
                pnlAvatar.Controls.Add(lblInitial);
            }

            StudentScanned?.Invoke(student.StudentId);
        }

        private void ResetIdCardUI()
        {
            if (lastUiState == "WAITING") return;
            lastUiState = "WAITING";
            pnlAvatar.Controls.Clear();

            lblCardStatus.Text = "WAITING FOR CAMERA...";
            lblCardStatus.ForeColor = TextLight;

            lblName.Text = "Show face to camera";
            lblId.Text = "---";
            lblGender.Text = "Gender: ---";
            lblDOB.Text = "DOB: ---";
            lblDept.Text = "Department: ---";
            lblDegree.Text = "Degree: ---";
            lblAddress.Text = "Address: ---";
            lblPhone.Text = "Tel: ---";

            Label lblInitial = new Label { Text = "?", Font = new Font("Segoe UI", 36, FontStyle.Bold), ForeColor = Color.FromArgb(20, 100, 200), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
            pnlAvatar.Controls.Add(lblInitial);
        }

        private void FaceScannerDialog_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (captureDevice != null && captureDevice.IsRunning) { captureDevice.SignalToStop(); captureDevice.WaitForStop(); }
        }
    }
}