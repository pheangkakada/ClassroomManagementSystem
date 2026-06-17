using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ClassroomManagementSystem.Components;
using ClassroomManagementSystem.Services;

namespace ClassroomManagementSystem.Forms
{
    public class AssignmentRecord
    {
        public int Id { get; set; }

        // NEW: Add this line to fix the error!
        public string ClassName { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;
        public string Type { get; set; } = "Homework";
        public string SubmitType { get; set; } = "Submit by File";
        public int SubmittedCount { get; set; }
        public int TotalStudents { get; set; }
        public string Status { get; set; } = "Active";
    }

    public class ClassAssignmentsView : UserControl
    {
        private readonly Color PrimaryBlue = Color.FromArgb(30, 144, 255);
        private readonly Color TextColor = Color.FromArgb(30, 41, 59);
        private readonly Color SubTextColor = Color.FromArgb(100, 116, 139);
        private readonly Color BorderColor = Color.FromArgb(226, 232, 240);
        private readonly Color BgColor = Color.FromArgb(248, 250, 252);
        private readonly Color PurpleViolet = Color.FromArgb(139, 92, 246);
        private readonly Color EmeraldGreen = Color.FromArgb(16, 185, 129);
        private readonly Color AmberOrange = Color.FromArgb(245, 158, 11);
        private readonly Color DangerRed = Color.FromArgb(239, 68, 68);

        public string ClassName { get; private set; }
        public event EventHandler? BackRequested;

        private DatabaseService db = new DatabaseService();
        private List<AssignmentRecord> assignments = new List<AssignmentRecord>();
        private FlowLayoutPanel rowsContainer = new FlowLayoutPanel();
        private Label lblTotalCount = new Label();
        private Label lblActiveCount = new Label();
        private Label lblInactiveCount = new Label();

        public ClassAssignmentsView(string className)
        {
            this.ClassName = className;
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.White;

            InitializeLayout();
            LoadDataFromDatabase();

            // FIX: Listen to rowsContainer directly for resizing
            rowsContainer.SizeChanged += (s, e) => {
                foreach (Control row in rowsContainer.Controls) row.Width = rowsContainer.Width - 25;
            };
        }

        private void LoadDataFromDatabase()
        {
            assignments = db.GetAssignmentsByClass(this.ClassName);
            RenderRows();
            RefreshStats();
        }

        private void InitializeLayout()
        {
            Label lblBack = new Label { Text = "← Back to Class Details", Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = SubTextColor, Location = new Point(40, 25), Cursor = Cursors.Hand, AutoSize = true };
            lblBack.Click += (s, e) => BackRequested?.Invoke(this, EventArgs.Empty);
            this.Controls.Add(lblBack);

            this.Controls.Add(new Label { Text = "Assignments: " + ClassName, Font = new Font("Segoe UI", 24, FontStyle.Bold), ForeColor = TextColor, Location = new Point(36, 60), AutoSize = true });

            RoundedButton btnCreate = new RoundedButton { Text = "+ Create Assignment", BackColor = PurpleViolet, ForeColor = Color.White, Size = new Size(200, 45), Location = new Point(this.Width - 240, 65), Anchor = AnchorStyles.Top | AnchorStyles.Right, Font = new Font("Segoe UI", 10, FontStyle.Bold), BorderRadius = 12, Cursor = Cursors.Hand };
            btnCreate.Click += (s, e) => {
                using (var dialog = new AssignmentFormDialog())
                {
                    if (dialog.ShowDialog() == DialogResult.OK)
                    {
                        db.AddAssignment(dialog.NewAssignment, this.ClassName);
                        LoadDataFromDatabase();
                    }
                }
            };
            this.Controls.Add(btnCreate);

            lblTotalCount = AddStatCard("Total Assignments", 40, 120, PrimaryBlue);
            lblActiveCount = AddStatCard("Active Assignments", 210, 120, EmeraldGreen);
            lblInactiveCount = AddStatCard("Inactive Assignments", 380, 120, DangerRed);

            Panel header = new Panel { Location = new Point(40, 210), Size = new Size(this.Width - 80, 40), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, BackColor = BgColor };
            int hw = header.Width;

            // FIX: Anchored Header Columns
            header.Controls.Add(new Label { Text = "DETAILS", Font = new Font("Segoe UI", 8, FontStyle.Bold), ForeColor = SubTextColor, Location = new Point(20, 12), AutoSize = true });
            header.Controls.Add(new Label { Text = "SUBMIT TYPE", Font = new Font("Segoe UI", 8, FontStyle.Bold), ForeColor = SubTextColor, Location = new Point(hw - 620, 12), Anchor = AnchorStyles.Top | AnchorStyles.Right, AutoSize = true });
            header.Controls.Add(new Label { Text = "SUBMISSIONS", Font = new Font("Segoe UI", 8, FontStyle.Bold), ForeColor = SubTextColor, Location = new Point(hw - 480, 12), Anchor = AnchorStyles.Top | AnchorStyles.Right, AutoSize = true });
            header.Controls.Add(new Label { Text = "STATUS", Font = new Font("Segoe UI", 8, FontStyle.Bold), ForeColor = SubTextColor, Location = new Point(hw - 330, 12), Anchor = AnchorStyles.Top | AnchorStyles.Right, AutoSize = true });
            header.Controls.Add(new Label { Text = "ACTIONS", Font = new Font("Segoe UI", 8, FontStyle.Bold), ForeColor = SubTextColor, Location = new Point(hw - 220, 12), Anchor = AnchorStyles.Top | AnchorStyles.Right, AutoSize = true });
            this.Controls.Add(header);

            rowsContainer.Location = new Point(40, 255);
            rowsContainer.Size = new Size(this.Width - 80, this.Height - 290);
            rowsContainer.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            rowsContainer.AutoScroll = true;
            rowsContainer.FlowDirection = FlowDirection.TopDown;
            rowsContainer.WrapContents = false;
            this.Controls.Add(rowsContainer);
        }

        private Label AddStatCard(string title, int x, int y, Color accentColor)
        {
            RoundedPanel card = new RoundedPanel { Size = new Size(160, 70), Location = new Point(x, y), BorderColor = BorderColor, BorderRadius = 12 };
            card.Controls.Add(new Label { Text = title, Font = new Font("Segoe UI", 8, FontStyle.Bold), ForeColor = accentColor, Location = new Point(15, 12), AutoSize = true });
            Label valLabel = new Label { Text = "0", Font = new Font("Segoe UI", 16, FontStyle.Bold), ForeColor = TextColor, Location = new Point(15, 32), AutoSize = true };
            card.Controls.Add(valLabel);
            this.Controls.Add(card);
            return valLabel;
        }

        private void RenderRows()
        {
            rowsContainer.Controls.Clear();
            foreach (var a in assignments) { rowsContainer.Controls.Add(CreateRow(a)); }
        }

        private RoundedPanel CreateRow(AssignmentRecord a)
        {
            int rowWidth = rowsContainer.Width - 25;
            if (rowWidth < 500) rowWidth = 1150;

            RoundedPanel row = new RoundedPanel { Size = new Size(rowWidth, 75), BackColor = Color.White, BorderColor = BorderColor, BorderRadius = 10, Margin = new Padding(0, 0, 0, 10) };

            // Fixed Left Side
            Color typeColor = a.Status == "Active" ? PrimaryBlue : SubTextColor;
            RoundedPanel iconBox = new RoundedPanel { Size = new Size(45, 45), Location = new Point(20, 15), BackColor = Color.FromArgb(20, typeColor), BorderRadius = 12, BorderColor = Color.Transparent };
            iconBox.Controls.Add(new Label { Text = a.Type.Substring(0, 1), ForeColor = typeColor, Font = new Font("Segoe UI", 14, FontStyle.Bold), AutoSize = false, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter });
            row.Controls.Add(iconBox);
            row.Controls.Add(new Label { Text = a.Title, Font = new Font("Segoe UI", 11, FontStyle.Bold), ForeColor = TextColor, Location = new Point(80, 16), AutoSize = true });
            row.Controls.Add(new Label { Text = a.Type, Font = new Font("Segoe UI", 9), ForeColor = SubTextColor, Location = new Point(82, 38), AutoSize = true });

            // FIX: Anchored Right-Side Elements
            bool isLink = a.SubmitType.Contains("Link");
            row.Controls.Add(new Label { Text = isLink ? "🔗 Link" : "📁 File", Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = isLink ? PurpleViolet : PrimaryBlue, Location = new Point(rowWidth - 620, 28), Anchor = AnchorStyles.Top | AnchorStyles.Right, AutoSize = true });

            row.Controls.Add(new Label { Text = $"{a.SubmittedCount} / {a.TotalStudents}", Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = TextColor, Location = new Point(rowWidth - 480, 26), Anchor = AnchorStyles.Top | AnchorStyles.Right, AutoSize = true });

            Color statusColor = a.Status == "Active" ? EmeraldGreen : DangerRed;
            RoundedPanel badge = new RoundedPanel { Size = new Size(80, 26), Location = new Point(rowWidth - 330, 24), BackColor = Color.FromArgb(20, statusColor), BorderRadius = 13, BorderColor = Color.Transparent, Anchor = AnchorStyles.Top | AnchorStyles.Right };
            badge.Controls.Add(new Label { Text = a.Status, Font = new Font("Segoe UI", 8, FontStyle.Bold), ForeColor = statusColor, AutoSize = false, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter });
            row.Controls.Add(badge);

            Label lblView = new Label { Text = "View", ForeColor = PurpleViolet, Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(rowWidth - 230, 28), Cursor = Cursors.Hand, AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right };
            lblView.Click += (s, e) => {
                var view = new AssignmentTrackingView(a, this.ClassName);
                view.BackRequested += (sender, args) => { this.Controls.Remove(view); view.Dispose(); LoadDataFromDatabase(); };
                this.Controls.Add(view); view.BringToFront();
            };
            row.Controls.Add(lblView);

            Label lblEdit = new Label { Text = "Edit", ForeColor = PrimaryBlue, Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(rowWidth - 180, 28), Cursor = Cursors.Hand, AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right };
            lblEdit.Click += (s, e) => {
                using (var dialog = new AssignmentFormDialog(a))
                {
                    if (dialog.ShowDialog() == DialogResult.OK) { db.UpdateAssignment(a); LoadDataFromDatabase(); }
                }
            };
            row.Controls.Add(lblEdit);

            bool isActive = a.Status == "Active";
            Label lblToggle = new Label { Text = isActive ? "Deactivate" : "Activate", ForeColor = isActive ? AmberOrange : EmeraldGreen, Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(rowWidth - 130, 28), Cursor = Cursors.Hand, AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right };
            lblToggle.Click += (s, e) => { a.Status = isActive ? "Inactive" : "Active"; db.UpdateAssignment(a); LoadDataFromDatabase(); };
            row.Controls.Add(lblToggle);

            Label lblDel = new Label { Text = "Delete", ForeColor = DangerRed, Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(rowWidth - 50, 28), Cursor = Cursors.Hand, AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Right };
            lblDel.Click += (s, e) => { if (MessageBox.Show("Delete assignment?", "Confirm", MessageBoxButtons.YesNo) == DialogResult.Yes) { db.DeleteAssignment(a.Id); LoadDataFromDatabase(); } };
            row.Controls.Add(lblDel);

            return row;
        }

        private void RefreshStats()
        {
            lblTotalCount.Text = assignments.Count.ToString();
            lblActiveCount.Text = assignments.Count(a => a.Status == "Active").ToString();
            lblInactiveCount.Text = assignments.Count(a => a.Status == "Inactive").ToString();
        }
    }
}