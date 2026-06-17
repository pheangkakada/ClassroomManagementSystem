using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using MySql.Data.MySqlClient;
using ClassroomManagementSystem.Components;
using ClassroomManagementSystem.Helpers;

namespace ClassroomManagementSystem.Forms
{
    public class AttendanceRecord
    {
        public int DbId { get; set; }
        public string StudentId { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string Gender { get; set; } = string.Empty;

        public string DOB { get; set; } = string.Empty;
        public string Department { get; set; } = "Department of Computer Science";
        public string Degree { get; set; } = "Bachelor";
        public string Address { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;

        public byte[]? ProfilePicture { get; set; } = null;

        public int TotalPresent { get; set; } = 0;
        public int TotalAbsent { get; set; } = 0;
        public int TotalPermission { get; set; } = 0;
        public string Status { get; set; } = "Present";
    }

    public class StudentAttendanceView : UserControl
    {
        private readonly Color PrimaryBlue = Color.FromArgb(30, 144, 255);
        private readonly Color TextColor = Color.FromArgb(30, 41, 59);
        private readonly Color SubTextColor = Color.FromArgb(100, 116, 139);
        private readonly Color BorderColor = Color.FromArgb(226, 232, 240);
        private readonly Color BgColor = Color.FromArgb(248, 250, 252);
        private readonly Color RowHoverColor = Color.FromArgb(241, 245, 249);
        private readonly Color ColorPresent = Color.FromArgb(34, 197, 94);
        private readonly Color ColorAbsent = Color.FromArgb(239, 68, 68);
        private readonly Color ColorPermission = Color.FromArgb(245, 158, 11);
        private readonly Color ColorUnselected = Color.White;
        private readonly Color TextUnselected = Color.FromArgb(100, 116, 139);
        private readonly Color WarningOrange = Color.FromArgb(245, 158, 11);

        public string ClassName { get; private set; }
        public event EventHandler? BackRequested;

        private List<AttendanceRecord> students = new List<AttendanceRecord>();
        private string currentSearchTerm = "";
        private bool isAttendanceSavedForDate = false;

        // UI Containers
        private Panel listHeader = new Panel();
        private FlowLayoutPanel rowsContainer = new FlowLayoutPanel();
        private Label lblPresentCount = new Label();
        private Label lblAbsentCount = new Label();
        private Label lblPermissionCount = new Label();
        private DateTimePicker datePicker = new DateTimePicker();

        // Action Buttons
        private RoundedButton btnSave = new RoundedButton();
        private RoundedButton btnEdit = new RoundedButton();
        private RoundedButton btnScanQR = new RoundedButton();

        // FOCUS MODE
        private Panel focusContainer = new Panel();
        private RoundedPanel focusCard = new RoundedPanel();
        private int currentFocusIndex = 0;
        private Label lblFocusName = new Label();
        private Label lblFocusNumber = new Label();
        private Label lblFocusTotals = new Label();
        private Button btnFocusPresent = new Button();
        private Button btnFocusAbsent = new Button();
        private Button btnFocusPermission = new Button();
        private RoundedButton btnFocusPrev = new RoundedButton();
        private RoundedButton btnFocusNext = new RoundedButton();
        private RoundedButton btnToggleFocus = new RoundedButton();
        private RoundedButton btnRequests = new RoundedButton();
        private bool isFocusMode = false;

        public StudentAttendanceView(string className)
        {
            this.ClassName = className;
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.White;
            this.Size = new Size(1000, 800);

            LoadStudentsFromDatabase();
            LoadAttendanceHistoryTotals();

            InitializeLayout();
            InitializeFocusModeUI();

            LoadAttendanceForDate(datePicker.Value.Date);

            this.SizeChanged += (s, e) => {
                if (rowsContainer != null)
                {
                    foreach (Control row in rowsContainer.Controls) row.Width = rowsContainer.Width - 25;
                }
                if (focusContainer != null && focusCard != null)
                {
                    focusCard.Location = new Point((focusContainer.Width - focusCard.Width) / 2, (focusContainer.Height - focusCard.Height) / 2);
                    btnFocusPrev.Location = new Point(focusCard.Left - 80, (focusContainer.Height - btnFocusPrev.Height) / 2);
                    btnFocusNext.Location = new Point(focusCard.Right + 20, (focusContainer.Height - btnFocusNext.Height) / 2);
                }
            };

            this.VisibleChanged += (s, e) =>
            {
                if (this.Visible)
                {
                    LoadStudentsFromDatabase();
                    LoadAttendanceHistoryTotals();
                    LoadAttendanceForDate(datePicker.Value.Date);
                }
            };
        }

        private void LoadStudentsFromDatabase()
        {
            students.Clear();
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string query = @"SELECT Id, FullName, Gender, DateOfBirth, ContactNumber, Address, ProfilePicture 
                                     FROM Students 
                                     WHERE AssignedClass = @className AND IsActive = 1 
                                     ORDER BY FullName ASC";

                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@className", this.ClassName);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                students.Add(new AttendanceRecord
                                {
                                    DbId = reader.GetInt32("Id"),
                                    StudentId = "STU-" + reader.GetInt32("Id").ToString("D4"),
                                    StudentName = reader.GetString("FullName"),
                                    Gender = reader.GetString("Gender"),
                                    DOB = reader.GetDateTime("DateOfBirth").ToString("dd/MM/yyyy"),
                                    Phone = reader.IsDBNull(reader.GetOrdinal("ContactNumber")) ? "N/A" : reader.GetString("ContactNumber"),
                                    Address = reader.IsDBNull(reader.GetOrdinal("Address")) ? "N/A" : reader.GetString("Address"),
                                    ProfilePicture = reader.IsDBNull(reader.GetOrdinal("ProfilePicture")) ? null : (byte[])reader["ProfilePicture"],
                                    Status = "Present"
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Error loading students: " + ex.Message); }
        }

        private void LoadAttendanceHistoryTotals()
        {
            foreach (var student in students)
            {
                student.TotalPresent = 0;
                student.TotalAbsent = 0;
                student.TotalPermission = 0;
            }

            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string query = @"SELECT StudentId, Status, COUNT(Id) as TotalCount 
                             FROM AttendanceLogs 
                             WHERE ClassName = @className 
                             GROUP BY StudentId, Status";

                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@className", this.ClassName);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                int studentId = reader.GetInt32("StudentId");
                                string status = reader.GetString("Status");
                                int count = reader.GetInt32("TotalCount");

                                var student = students.FirstOrDefault(s => s.DbId == studentId);
                                if (student != null)
                                {
                                    if (status == "Present") student.TotalPresent = count;
                                    else if (status == "Absent") student.TotalAbsent = count;
                                    else if (status == "Permission") student.TotalPermission = count;
                                }
                            }
                        }
                    }
                }
            }
            catch { }
        }

        private void LoadAttendanceForDate(DateTime targetDate)
        {
            foreach (var student in students) student.Status = "Present";
            isAttendanceSavedForDate = false;

            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string query = "SELECT StudentId, Status FROM AttendanceLogs WHERE ClassName = @className AND AttendanceDate = @attDate";
                    bool hasSavedAttendance = false;

                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@className", this.ClassName);
                        cmd.Parameters.AddWithValue("@attDate", targetDate.ToString("yyyy-MM-dd"));

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                isAttendanceSavedForDate = true;
                                hasSavedAttendance = true;

                                int studentId = reader.GetInt32("StudentId");
                                string status = reader.GetString("Status");

                                var student = students.FirstOrDefault(s => s.DbId == studentId);
                                if (student != null) student.Status = status;
                            }
                        }
                    }

                    if (!hasSavedAttendance)
                    {
                        string reqQuery = "SELECT StudentId FROM PermissionRequests WHERE ClassName = @className AND RequestDate = @attDate AND Status = 'Approved'";
                        using (var reqCmd = new MySqlCommand(reqQuery, conn))
                        {
                            reqCmd.Parameters.AddWithValue("@className", this.ClassName);
                            reqCmd.Parameters.AddWithValue("@attDate", targetDate.ToString("yyyy-MM-dd"));
                            using (var reqReader = reqCmd.ExecuteReader())
                            {
                                while (reqReader.Read())
                                {
                                    int reqStudentId = reqReader.GetInt32("StudentId");
                                    var student = students.FirstOrDefault(s => s.DbId == reqStudentId);
                                    if (student != null) student.Status = "Permission";
                                }
                            }
                        }
                    }

                    string countQuery = "SELECT COUNT(*) FROM PermissionRequests WHERE ClassName = @className AND RequestDate = @date AND Status = 'Pending'";
                    using (var countCmd = new MySqlCommand(countQuery, conn))
                    {
                        countCmd.Parameters.AddWithValue("@className", this.ClassName);
                        countCmd.Parameters.AddWithValue("@date", targetDate.ToString("yyyy-MM-dd"));
                        int pendingCount = Convert.ToInt32(countCmd.ExecuteScalar());

                        btnRequests.Text = $"🔔 Requests ({pendingCount})";
                        btnRequests.BackColor = pendingCount > 0 ? ColorAbsent : ColorPermission;
                    }
                }
            }
            catch { }

            UpdateLockState();
            RenderListRows();
            RefreshStats();
            if (isFocusMode) LoadFocusStudent();
        }

        private void SaveAttendanceToDatabase()
        {
            DateTime selectedDate = datePicker.Value.Date;
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    using (var transaction = conn.BeginTransaction())
                    {
                        string query = @"
                            INSERT INTO AttendanceLogs (StudentId, ClassName, AttendanceDate, Status) 
                            VALUES (@studentId, @className, @attDate, @status)
                            ON DUPLICATE KEY UPDATE Status = @status";

                        using (var cmd = new MySqlCommand(query, conn, transaction))
                        {
                            cmd.Parameters.Add("@studentId", MySqlDbType.Int32);
                            cmd.Parameters.Add("@className", MySqlDbType.VarChar);
                            cmd.Parameters.Add("@attDate", MySqlDbType.Date);
                            cmd.Parameters.Add("@status", MySqlDbType.VarChar);

                            foreach (var student in students)
                            {
                                cmd.Parameters["@studentId"].Value = student.DbId;
                                cmd.Parameters["@className"].Value = this.ClassName;
                                cmd.Parameters["@attDate"].Value = selectedDate;
                                cmd.Parameters["@status"].Value = student.Status;
                                cmd.ExecuteNonQuery();
                            }
                        }
                        transaction.Commit();
                    }
                }

                isAttendanceSavedForDate = true;
                UpdateLockState();
                LoadAttendanceHistoryTotals();
                RenderListRows();
                if (isFocusMode) LoadFocusStudent();

                MessageBox.Show("Attendance saved successfully for " + selectedDate.ToString("MMM dd, yyyy") + "!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving attendance: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateLockState()
        {
            btnSave.Visible = !isAttendanceSavedForDate;
            btnEdit.Visible = isAttendanceSavedForDate;
            btnScanQR.Visible = !isAttendanceSavedForDate;

            btnFocusPresent.Cursor = isAttendanceSavedForDate ? Cursors.Default : Cursors.Hand;
            btnFocusAbsent.Cursor = isAttendanceSavedForDate ? Cursors.Default : Cursors.Hand;
            btnFocusPermission.Cursor = isAttendanceSavedForDate ? Cursors.Default : Cursors.Hand;
        }

        private void InitializeLayout()
        {
            Label lblBack = new Label { Text = "← Back to Class Details", Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = SubTextColor, Location = new Point(40, 25), Cursor = Cursors.Hand, AutoSize = true };
            lblBack.Click += (s, e) => BackRequested?.Invoke(this, EventArgs.Empty);
            lblBack.MouseEnter += (s, e) => lblBack.ForeColor = PrimaryBlue;
            lblBack.MouseLeave += (s, e) => lblBack.ForeColor = SubTextColor;
            this.Controls.Add(lblBack);

            this.Controls.Add(new Label { Text = "Attendance: " + ClassName, Font = new Font("Segoe UI", 24, FontStyle.Bold), ForeColor = TextColor, Location = new Point(36, 60), AutoSize = true });

            RoundedPanel dateNavPill = new RoundedPanel { Location = new Point(40, 115), Size = new Size(330, 42), BackColor = Color.White, BorderColor = Color.White, BorderRadius = 20 };
            Label btnPrevDate = new Label { Text = "❮", Font = new Font("Segoe UI", 12, FontStyle.Bold), ForeColor = SubTextColor, AutoSize = false, Size = new Size(40, 42), Location = new Point(0, 0), TextAlign = ContentAlignment.MiddleCenter, Cursor = Cursors.Hand };
            Label btnNextDate = new Label { Text = "❯", Font = new Font("Segoe UI", 12, FontStyle.Bold), ForeColor = SubTextColor, AutoSize = false, Size = new Size(40, 42), Location = new Point(290, 0), TextAlign = ContentAlignment.MiddleCenter, Cursor = Cursors.Hand };
            Panel dateClipContainer = new Panel { Location = new Point(40, 6), Size = new Size(250, 30), BackColor = Color.White };

            datePicker.Location = new Point(-5, -5);
            datePicker.Width = 270;
            datePicker.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            datePicker.Format = DateTimePickerFormat.Custom;
            datePicker.CustomFormat = "dddd, MMM dd, yyyy";
            datePicker.Cursor = Cursors.Hand;
            datePicker.ValueChanged += (s, e) => LoadAttendanceForDate(datePicker.Value.Date);

            RoundedButton btnToday = new RoundedButton { Text = "Today", BackColor = Color.FromArgb(239, 246, 255), ForeColor = PrimaryBlue, Size = new Size(80, 42), Location = new Point(385, 115), Font = new Font("Segoe UI", 10, FontStyle.Bold), BorderRadius = 15, Cursor = Cursors.Hand };

            btnPrevDate.Click += (s, e) => datePicker.Value = datePicker.Value.AddDays(-1);
            btnNextDate.Click += (s, e) => datePicker.Value = datePicker.Value.AddDays(1);
            btnToday.Click += (s, e) => datePicker.Value = DateTime.Today;

            dateClipContainer.Controls.Add(datePicker);
            dateNavPill.Controls.Add(btnPrevDate);
            dateNavPill.Controls.Add(dateClipContainer);
            dateNavPill.Controls.Add(btnNextDate);

            this.Controls.Add(dateNavPill);
            this.Controls.Add(btnToday);

            // ==========================================
            // ACTION BUTTONS (Resized slightly to fit all of them)
            // ==========================================
            btnSave = new RoundedButton { Text = "Lock & Save", BackColor = PrimaryBlue, ForeColor = Color.White, Size = new Size(120, 45), Location = new Point(this.Width - 160, 65), Anchor = AnchorStyles.Top | AnchorStyles.Right, Font = new Font("Segoe UI", 10, FontStyle.Bold), BorderRadius = 12, Cursor = Cursors.Hand };
            btnSave.Click += (s, e) => SaveAttendanceToDatabase();
            this.Controls.Add(btnSave);

            btnEdit = new RoundedButton { Text = "Edit", BackColor = WarningOrange, ForeColor = Color.White, Size = new Size(120, 45), Location = new Point(this.Width - 160, 65), Anchor = AnchorStyles.Top | AnchorStyles.Right, Font = new Font("Segoe UI", 10, FontStyle.Bold), BorderRadius = 12, Cursor = Cursors.Hand, Visible = false };
            btnEdit.Click += (s, e) => { isAttendanceSavedForDate = false; UpdateLockState(); RenderListRows(); if (isFocusMode) LoadFocusStudent(); };
            this.Controls.Add(btnEdit);

            btnToggleFocus = new RoundedButton { Text = "🔍 Focus", BackColor = Color.FromArgb(30, 41, 59), ForeColor = Color.White, Size = new Size(100, 45), Location = new Point(this.Width - 270, 65), Anchor = AnchorStyles.Top | AnchorStyles.Right, Font = new Font("Segoe UI", 10, FontStyle.Bold), BorderRadius = 12, Cursor = Cursors.Hand };
            btnToggleFocus.Click += (s, e) => ToggleFocusMode();
            this.Controls.Add(btnToggleFocus);

            btnRequests = new RoundedButton { Text = "🔔 Requests", BackColor = ColorPermission, ForeColor = Color.White, Size = new Size(120, 45), Location = new Point(this.Width - 400, 65), Anchor = AnchorStyles.Top | AnchorStyles.Right, Font = new Font("Segoe UI", 10, FontStyle.Bold), BorderRadius = 12, Cursor = Cursors.Hand };
            btnRequests.Click += (s, e) => { using (PermissionRequestsDialog dialog = new PermissionRequestsDialog(this.ClassName, datePicker.Value.Date)) { if (dialog.ShowDialog() == DialogResult.OK) { LoadAttendanceForDate(datePicker.Value.Date); } } };
            this.Controls.Add(btnRequests);

            btnScanQR = new RoundedButton { Text = "📷 QR", BackColor = ColorPresent, ForeColor = Color.White, Size = new Size(90, 45), Location = new Point(this.Width - 500, 65), Anchor = AnchorStyles.Top | AnchorStyles.Right, Font = new Font("Segoe UI", 10, FontStyle.Bold), BorderRadius = 12, Cursor = Cursors.Hand };
            btnScanQR.Click += (s, e) => {
                foreach (var student in students) { if (student.Status != "Permission") student.Status = "Absent"; }
                RenderListRows(); RefreshStats();
                using (var qrDialog = new QRScannerDialog(students))
                {
                    qrDialog.StudentScanned += (scannedId) => { this.Invoke((MethodInvoker)delegate { MarkStudentPresentById(scannedId); }); };
                    qrDialog.ShowDialog();
                }
            };
            this.Controls.Add(btnScanQR);

            // ==========================================
            // NEW: FACE SCAN BUTTON
            // ==========================================
            RoundedButton btnScanFace = new RoundedButton { Text = "👤 Face", BackColor = Color.FromArgb(139, 92, 246), ForeColor = Color.White, Size = new Size(90, 45), Location = new Point(this.Width - 600, 65), Anchor = AnchorStyles.Top | AnchorStyles.Right, Font = new Font("Segoe UI", 10, FontStyle.Bold), BorderRadius = 12, Cursor = Cursors.Hand };
            btnScanFace.Click += (s, e) => {
                foreach (var student in students) { if (student.Status != "Permission") student.Status = "Absent"; }
                RenderListRows(); RefreshStats();
                using (var faceDialog = new FaceScannerDialog(students))
                {
                    faceDialog.StudentScanned += (scannedId) => {
                        this.Invoke((MethodInvoker)delegate {
                            MarkStudentPresentById(scannedId);
                        });
                    };
                    faceDialog.ShowDialog();
                }
            };
            this.Controls.Add(btnScanFace);


            lblPresentCount = AddStatCard("Present", 40, 175, ColorPresent);
            lblAbsentCount = AddStatCard("Absent", 210, 175, ColorAbsent);
            lblPermissionCount = AddStatCard("Permission", 380, 175, ColorPermission);

            RoundedPanel searchContainer = new RoundedPanel { Size = new Size(250, 40), Location = new Point(this.Width - 290, 205), Anchor = AnchorStyles.Top | AnchorStyles.Right, BackColor = Color.White, BorderColor = BorderColor, BorderRadius = 20 };
            TextBox txtSearch = new TextBox { BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 11), ForeColor = Color.Gray, Text = "Search by No. or Name...", Location = new Point(15, 10), Width = 220 };

            txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "Search by No. or Name...") { txtSearch.Text = ""; txtSearch.ForeColor = TextColor; } };
            txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "Search by No. or Name..."; txtSearch.ForeColor = Color.Gray; } };
            txtSearch.KeyUp += (s, e) => { currentSearchTerm = txtSearch.Text == "Search by No. or Name..." ? "" : txtSearch.Text; RenderListRows(); };

            searchContainer.Controls.Add(txtSearch);
            this.Controls.Add(searchContainer);

            listHeader = new Panel { Location = new Point(40, 265), Size = new Size(this.Width - 80, 40), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, BackColor = BgColor };
            string[] cols = { "NO.", "STUDENT NAME", "GENDER", "ATTENDANCE HISTORY", "ATTENDANCE STATUS" };
            int[] widths = { 50, 240, 100, 180, 300 };
            int x = 20;
            for (int i = 0; i < cols.Length; i++)
            {
                listHeader.Controls.Add(new Label { Text = cols[i], Font = new Font("Segoe UI", 8, FontStyle.Bold), ForeColor = SubTextColor, Location = new Point(x, 12), AutoSize = true });
                x += widths[i];
            }
            this.Controls.Add(listHeader);

            rowsContainer.Location = new Point(40, 310);
            rowsContainer.Size = new Size(this.Width - 80, this.Height - 340);
            rowsContainer.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            rowsContainer.AutoScroll = true;
            rowsContainer.FlowDirection = FlowDirection.TopDown;
            rowsContainer.WrapContents = false;
            this.Controls.Add(rowsContainer);
        }

        public void MarkStudentPresentById(string scannedStudentId)
        {
            var student = students.FirstOrDefault(s => s.StudentId == scannedStudentId);
            if (student != null)
            {
                student.Status = "Present";
                RenderListRows();
                RefreshStats();
            }
        }

        private void InitializeFocusModeUI()
        {
            focusContainer.Location = new Point(40, 265);
            focusContainer.Size = new Size(this.Width - 80, this.Height - 295);
            focusContainer.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            focusContainer.BackColor = Color.White;
            focusContainer.Visible = false;

            focusCard.Size = new Size(600, 360);
            focusCard.BackColor = Color.White;
            focusCard.BorderColor = BorderColor;
            focusCard.BorderRadius = 25;

            lblFocusNumber = new Label { Font = new Font("Segoe UI", 20, FontStyle.Bold), ForeColor = PrimaryBlue, AutoSize = false, Size = new Size(500, 40), Location = new Point(50, 45), TextAlign = ContentAlignment.MiddleCenter };
            focusCard.Controls.Add(lblFocusNumber);

            lblFocusName = new Label { Font = new Font("Segoe UI", 36, FontStyle.Bold), ForeColor = TextColor, AutoSize = false, Size = new Size(500, 60), Location = new Point(50, 95), TextAlign = ContentAlignment.MiddleCenter };
            focusCard.Controls.Add(lblFocusName);

            lblFocusTotals = new Label { Font = new Font("Segoe UI", 12, FontStyle.Bold), ForeColor = SubTextColor, AutoSize = false, Size = new Size(500, 30), Location = new Point(50, 170), TextAlign = ContentAlignment.MiddleCenter };
            focusCard.Controls.Add(lblFocusTotals);

            btnFocusPresent = CreateToggleButton("Present", ColorPresent, new Size(140, 55), new Font("Segoe UI", 12, FontStyle.Bold));
            btnFocusAbsent = CreateToggleButton("Absent", ColorAbsent, new Size(140, 55), new Font("Segoe UI", 12, FontStyle.Bold));
            btnFocusPermission = CreateToggleButton("Permission", ColorPermission, new Size(140, 55), new Font("Segoe UI", 12, FontStyle.Bold));

            btnFocusPresent.Location = new Point(60, 240);
            btnFocusAbsent.Location = new Point(230, 240);
            btnFocusPermission.Location = new Point(400, 240);

            btnFocusPresent.Click += (s, e) => SetFocusStatus("Present");
            btnFocusAbsent.Click += (s, e) => SetFocusStatus("Absent");
            btnFocusPermission.Click += (s, e) => SetFocusStatus("Permission");

            focusCard.Controls.Add(btnFocusPresent);
            focusCard.Controls.Add(btnFocusAbsent);
            focusCard.Controls.Add(btnFocusPermission);

            btnFocusPrev = new RoundedButton { Text = "❮", BackColor = RowHoverColor, ForeColor = PrimaryBlue, Size = new Size(60, 60), Font = new Font("Segoe UI", 18, FontStyle.Bold), BorderRadius = 30, Cursor = Cursors.Hand };
            btnFocusNext = new RoundedButton { Text = "❯", BackColor = RowHoverColor, ForeColor = PrimaryBlue, Size = new Size(60, 60), Font = new Font("Segoe UI", 18, FontStyle.Bold), BorderRadius = 30, Cursor = Cursors.Hand };

            btnFocusPrev.Click += (s, e) => { if (currentFocusIndex > 0) { currentFocusIndex--; LoadFocusStudent(); } };
            btnFocusNext.Click += (s, e) => { if (currentFocusIndex < students.Count - 1) { currentFocusIndex++; LoadFocusStudent(); } };

            focusContainer.Controls.Add(focusCard);
            focusContainer.Controls.Add(btnFocusPrev);
            focusContainer.Controls.Add(btnFocusNext);

            this.Controls.Add(focusContainer);
            focusContainer.BringToFront();
        }

        private void ToggleFocusMode()
        {
            isFocusMode = !isFocusMode;

            if (isFocusMode)
            {
                btnToggleFocus.Text = "☰ List Mode";

                // We NO LONGER auto-set to "Present" here!
                // Focus mode simply reflects exactly what is currently shown in the List.

                listHeader.Visible = false;
                rowsContainer.Visible = false;
                focusContainer.Visible = true;
                currentFocusIndex = 0;
                LoadFocusStudent();

                focusCard.Location = new Point((focusContainer.Width - focusCard.Width) / 2, (focusContainer.Height - focusCard.Height) / 2);
                btnFocusPrev.Location = new Point(focusCard.Left - 80, (focusContainer.Height - btnFocusPrev.Height) / 2);
                btnFocusNext.Location = new Point(focusCard.Right + 20, (focusContainer.Height - btnFocusNext.Height) / 2);
            }
            else
            {
                btnToggleFocus.Text = "🔍 Focus";
                focusContainer.Visible = false;
                listHeader.Visible = true;
                rowsContainer.Visible = true;
                RenderListRows();
            }
        }

        private void LoadFocusStudent()
        {
            if (students.Count == 0) return;

            var student = students[currentFocusIndex];
            lblFocusNumber.Text = "Student No. " + (currentFocusIndex + 1).ToString("D2");
            lblFocusName.Text = student.StudentName;
            lblFocusTotals.Text = $"Total Present: {student.TotalPresent}   •   Absent: {student.TotalAbsent}   •   Permission: {student.TotalPermission}";

            UpdateFocusButtons(student.Status);
            btnFocusPrev.Visible = (currentFocusIndex > 0);
            btnFocusNext.Visible = (currentFocusIndex < students.Count - 1);
        }

        private void SetFocusStatus(string status)
        {
            if (isAttendanceSavedForDate) return;
            students[currentFocusIndex].Status = status;
            UpdateFocusButtons(status);
            RefreshStats();
        }

        private void UpdateFocusButtons(string status)
        {
            ResetButton(btnFocusPresent); ResetButton(btnFocusAbsent); ResetButton(btnFocusPermission);

            if (status == "Present") { btnFocusPresent.BackColor = ColorPresent; btnFocusPresent.ForeColor = Color.White; }
            else if (status == "Absent") { btnFocusAbsent.BackColor = ColorAbsent; btnFocusAbsent.ForeColor = Color.White; }
            else if (status == "Permission") { btnFocusPermission.BackColor = ColorPermission; btnFocusPermission.ForeColor = Color.White; }
        }

        private void RenderListRows()
        {
            rowsContainer.Controls.Clear();

            if (students.Count == 0)
            {
                rowsContainer.Controls.Add(new Label { Text = "No active students assigned to this class.", Font = new Font("Segoe UI", 12), ForeColor = SubTextColor, AutoSize = true, Margin = new Padding(20) });
                return;
            }

            int originalIndex = 1;
            foreach (var student in students)
            {
                bool matchName = student.StudentName.ToLower().Contains(currentSearchTerm.ToLower());
                bool matchNo = originalIndex.ToString().Contains(currentSearchTerm) || originalIndex.ToString("D2").Contains(currentSearchTerm);

                if (string.IsNullOrEmpty(currentSearchTerm) || matchName || matchNo)
                {
                    rowsContainer.Controls.Add(CreateRow(student, originalIndex));
                }
                originalIndex++;
            }
        }

        private RoundedPanel CreateRow(AttendanceRecord student, int rowNumber)
        {
            RoundedPanel row = new RoundedPanel { Size = new Size(rowsContainer.Width - 25, 70), BackColor = Color.White, BorderColor = BorderColor, BorderRadius = 10, Margin = new Padding(0, 0, 0, 10) };
            int x = 20;

            row.Controls.Add(new Label { Text = rowNumber.ToString("D2"), Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = SubTextColor, Location = new Point(x, 25), AutoSize = true }); x += 50;

            Label lblName = new Label { Text = student.StudentName, Font = new Font("Segoe UI", 12, FontStyle.Bold), ForeColor = TextColor, Location = new Point(x, 23), AutoSize = true, Cursor = Cursors.Hand };

            lblName.MouseEnter += (s, e) => { lblName.ForeColor = PrimaryBlue; lblName.Font = new Font("Segoe UI", 12, FontStyle.Bold | FontStyle.Underline); };
            lblName.MouseLeave += (s, e) => { lblName.ForeColor = TextColor; lblName.Font = new Font("Segoe UI", 12, FontStyle.Bold); };

            lblName.Click += (s, e) => { using (StudentIdCardDialog idCard = new StudentIdCardDialog(student)) { idCard.ShowDialog(); } };

            row.Controls.Add(lblName); x += 240;
            row.Controls.Add(new Label { Text = student.Gender, Font = new Font("Segoe UI", 10), ForeColor = SubTextColor, Location = new Point(x, 25), AutoSize = true }); x += 100;

            int badgeY = 23;
            RoundedPanel badgeP = CreateHistoryBadge($"{student.TotalPresent} ", ColorPresent, new Point(x, badgeY));
            RoundedPanel badgeA = CreateHistoryBadge($"{student.TotalAbsent} ", ColorAbsent, new Point(x + 50, badgeY));
            RoundedPanel badgePe = CreateHistoryBadge($"{student.TotalPermission} ", ColorPermission, new Point(x + 100, badgeY));

            row.Controls.Add(badgeP); row.Controls.Add(badgeA); row.Controls.Add(badgePe); x += 180;

            Button btnPresent = CreateToggleButton("Present", ColorPresent, new Size(95, 36), new Font("Segoe UI", 9, FontStyle.Bold));
            Button btnAbsent = CreateToggleButton("Absent", ColorAbsent, new Size(95, 36), new Font("Segoe UI", 9, FontStyle.Bold));
            Button btnPermission = CreateToggleButton("Permission", ColorPermission, new Size(95, 36), new Font("Segoe UI", 9, FontStyle.Bold));

            btnPresent.Cursor = isAttendanceSavedForDate ? Cursors.Default : Cursors.Hand;
            btnAbsent.Cursor = isAttendanceSavedForDate ? Cursors.Default : Cursors.Hand;
            btnPermission.Cursor = isAttendanceSavedForDate ? Cursors.Default : Cursors.Hand;

            btnPresent.Location = new Point(x, 17); btnAbsent.Location = new Point(x + 100, 17); btnPermission.Location = new Point(x + 200, 17);

            Action<Button, string> selectStatus = (selectedBtn, statusName) => {
                if (isAttendanceSavedForDate) return;
                student.Status = statusName;
                ResetButton(btnPresent); ResetButton(btnAbsent); ResetButton(btnPermission);
                selectedBtn.BackColor = selectedBtn == btnPresent ? ColorPresent : selectedBtn == btnAbsent ? ColorAbsent : ColorPermission;
                selectedBtn.ForeColor = Color.White;
                RefreshStats();
            };

            btnPresent.Click += (s, e) => selectStatus(btnPresent, "Present");
            btnAbsent.Click += (s, e) => selectStatus(btnAbsent, "Absent");
            btnPermission.Click += (s, e) => selectStatus(btnPermission, "Permission");

            selectStatus(student.Status == "Present" ? btnPresent : student.Status == "Absent" ? btnAbsent : btnPermission, student.Status);

            row.Controls.Add(btnPresent); row.Controls.Add(btnAbsent); row.Controls.Add(btnPermission);

            EventHandler onEnter = (s, e) => row.BackColor = RowHoverColor;
            EventHandler onLeave = (s, e) => row.BackColor = Color.White;

            row.MouseEnter += onEnter; row.MouseLeave += onLeave;
            foreach (Control c in row.Controls)
            {
                if (c is Button || c == lblName) continue;
                c.MouseEnter += onEnter; c.MouseLeave += onLeave;
                if (c is Panel p) { foreach (Control child in p.Controls) { child.MouseEnter += onEnter; child.MouseLeave += onLeave; } }
            }
            return row;
        }

        private Button CreateToggleButton(string text, Color activeColor, Size size, Font font)
        {
            Button btn = new Button { Text = text, Size = size, FlatStyle = FlatStyle.Flat, Font = font, BackColor = Color.White };
            btn.FlatAppearance.BorderColor = BorderColor; return btn;
        }
        private void ResetButton(Button btn) { btn.BackColor = ColorUnselected; btn.ForeColor = TextUnselected; btn.FlatAppearance.BorderColor = BorderColor; }
        private Label AddStatCard(string title, int x, int y, Color accentColor)
        {
            RoundedPanel card = new RoundedPanel { Size = new Size(150, 70), Location = new Point(x, y), BorderColor = BorderColor, BorderRadius = 12 };
            card.Controls.Add(new Label { Text = title, Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = accentColor, Location = new Point(15, 12), AutoSize = true });
            Label valLabel = new Label { Text = "0", Font = new Font("Segoe UI", 16, FontStyle.Bold), ForeColor = TextColor, Location = new Point(15, 32), AutoSize = true };
            card.Controls.Add(valLabel); this.Controls.Add(card); return valLabel;
        }
        private RoundedPanel CreateHistoryBadge(string text, Color color, Point location)
        {
            RoundedPanel badge = new RoundedPanel { Size = new Size(45, 24), Location = location };
            Label lbl = new Label { Text = text, Font = new Font("Segoe UI", 12, FontStyle.Bold), ForeColor = color, AutoSize = false, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
            badge.Controls.Add(lbl); return badge;
        }
        private void RefreshStats()
        {
            lblPresentCount.Text = students.Count(s => s.Status == "Present").ToString();
            lblAbsentCount.Text = students.Count(s => s.Status == "Absent").ToString();
            lblPermissionCount.Text = students.Count(s => s.Status == "Permission").ToString();
        }
    }
}