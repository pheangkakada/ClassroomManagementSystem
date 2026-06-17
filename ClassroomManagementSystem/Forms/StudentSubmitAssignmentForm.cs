using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using ClassroomManagementSystem.Components;
using ClassroomManagementSystem.Services;

namespace ClassroomManagementSystem.Forms
{
    public class StudentSubmitAssignmentForm : Form
    {
        private readonly Color PurpleViolet = Color.FromArgb(139, 92, 246);
        private readonly Color PrimaryBlue = Color.FromArgb(30, 144, 255);
        private readonly Color TextDark = Color.FromArgb(15, 23, 42);
        private readonly Color TextLight = Color.FromArgb(100, 116, 139);
        private readonly Color BorderColor = Color.FromArgb(203, 213, 225);
        private readonly Color BgColor = Color.White;

        // Form Controls
        private ComboBox cmbClasses = new ComboBox();
        private ComboBox cmbAssignments = new ComboBox();
        private ComboBox cmbGroups = new ComboBox();
        private CheckedListBox clbMembers = new CheckedListBox();

        // Dynamic Input Controls
        private TextBox txtTopic = new TextBox(); // NEW: Topic Input
        private Panel pnlSubmission = new Panel();
        private TextBox txtLink = new TextBox();
        private Button btnUploadFile = new Button();
        private Label lblFileName = new Label();

        private List<string> selectedFilePaths = new List<string>();
        private DatabaseService db = new DatabaseService();
        private List<AssignmentRecord> currentAssignments = new List<AssignmentRecord>();

        public StudentSubmitAssignmentForm()
        {
            // Increased height to 860 to fit the new Topic field
            this.Size = new Size(500, 860);
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = BgColor;

            this.Load += (s, e) => {
                GraphicsPath path = new GraphicsPath();
                int r = 20;
                path.AddArc(0, 0, r, r, 180, 90); path.AddArc(this.Width - r, 0, r, r, 270, 90);
                path.AddArc(this.Width - r, this.Height - r, r, r, 0, 90); path.AddArc(0, this.Height - r, r, r, 90, 90);
                path.CloseFigure(); this.Region = new Region(path);
            };

            InitializeLayout();
            LoadClasses();
        }

        protected override CreateParams CreateParams { get { const int CS_DROPSHADOW = 0x00020000; CreateParams cp = base.CreateParams; cp.ClassStyle |= CS_DROPSHADOW; return cp; } }
        protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; using (GraphicsPath path = new GraphicsPath()) { int r = 20; Rectangle rect = new Rectangle(1, 1, this.Width - 3, this.Height - 3); path.AddArc(rect.X, rect.Y, r, r, 180, 90); path.AddArc(rect.Right - r, rect.Y, r, r, 270, 90); path.AddArc(rect.Right - r, rect.Bottom - r, r, r, 0, 90); path.AddArc(rect.X, rect.Bottom - r, r, r, 90, 90); path.CloseFigure(); using (Pen pen = new Pen(BorderColor, 2)) { e.Graphics.DrawPath(pen, path); } } }

        private void InitializeLayout()
        {
            Label btnClose = new Label { Text = "✕", Font = new Font("Segoe UI", 14, FontStyle.Bold), ForeColor = Color.LightGray, Location = new Point(this.Width - 40, 25), Cursor = Cursors.Hand, AutoSize = true };
            btnClose.Click += (s, e) => this.Close();
            this.Controls.Add(btnClose);

            this.Controls.Add(new Label { Text = "Student Submission Portal", Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = TextDark, Location = new Point(40, 30), AutoSize = true });
            this.Controls.Add(new Label { Text = "Fill out the details to hand in your work.", Font = new Font("Segoe UI", 10), ForeColor = TextLight, Location = new Point(42, 65), AutoSize = true });

            int y = 110; int colX = 40; int width = 420; int spacing = 75;

            this.Controls.Add(CreateLabel("1. Select Class", colX, y));
            cmbClasses.SelectedIndexChanged += CmbClasses_SelectedIndexChanged;
            this.Controls.Add(CreateCleanComboBox(cmbClasses, colX, y + 25, width));
            y += spacing;

            this.Controls.Add(CreateLabel("2. Select Assignment", colX, y));
            cmbAssignments.SelectedIndexChanged += CmbAssignments_SelectedIndexChanged;
            this.Controls.Add(CreateCleanComboBox(cmbAssignments, colX, y + 25, width));
            y += spacing;

            this.Controls.Add(CreateLabel("3. Select Group Number", colX, y));
            this.Controls.Add(CreateCleanComboBox(cmbGroups, colX, y + 25, width));
            y += spacing;

            this.Controls.Add(CreateLabel("4. Select Team Members", colX, y));
            RoundedPanel listWrapper = new RoundedPanel { Size = new Size(width, 140), Location = new Point(colX, y + 25), BackColor = Color.White, BorderColor = BorderColor, BorderRadius = 8 };
            clbMembers.BorderStyle = BorderStyle.None;
            clbMembers.Font = new Font("Segoe UI", 10);
            clbMembers.Location = new Point(10, 10);
            clbMembers.Size = new Size(width - 20, 120);
            clbMembers.CheckOnClick = true;
            listWrapper.Controls.Add(clbMembers);
            this.Controls.Add(listWrapper);

            y += 180;

            // ==========================================
            // NEW: PROJECT TOPIC FIELD
            // ==========================================
            this.Controls.Add(CreateLabel("5. Project Topic / Title", colX, y));
            this.Controls.Add(CreateRoundedTextBox(txtTopic, colX, y + 25, width));
            y += spacing;

            this.Controls.Add(CreateLabel("6. Submit Work", colX, y));
            pnlSubmission.Location = new Point(colX, y + 25);
            pnlSubmission.Size = new Size(width, 50);
            this.Controls.Add(pnlSubmission);
            y += 80;

            Panel separator = new Panel { Size = new Size(this.Width, 1), BackColor = BorderColor, Location = new Point(0, y) };
            this.Controls.Add(separator);

            RoundedButton btnSubmit = new RoundedButton { Text = "Submit Assignment", BackColor = PurpleViolet, ForeColor = Color.White, Size = new Size(180, 40), Location = new Point(this.Width - 220, y + 15), Font = new Font("Segoe UI", 10, FontStyle.Bold), BorderRadius = 8, Cursor = Cursors.Hand };
            btnSubmit.Click += BtnSubmit_Click;
            this.Controls.Add(btnSubmit);
        }

        private void LoadClasses()
        {
            cmbClasses.Items.Clear();
            var classes = db.GetActiveClasses();
            foreach (var c in classes) cmbClasses.Items.Add(c);
        }

        private void CmbClasses_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (cmbClasses.SelectedIndex < 0) return;
            string selectedClass = cmbClasses.SelectedItem.ToString()!;

            currentAssignments = db.GetActiveAssignmentsByClass(selectedClass);
            cmbAssignments.Items.Clear();
            foreach (var a in currentAssignments) cmbAssignments.Items.Add(a.Title);

            cmbGroups.Items.Clear();
            clbMembers.Items.Clear();
            pnlSubmission.Controls.Clear();
        }

        private void CmbAssignments_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (cmbAssignments.SelectedIndex < 0) return;
            var selectedAssignment = currentAssignments[cmbAssignments.SelectedIndex];
            string selectedClass = cmbClasses.SelectedItem?.ToString() ?? "";

            var existingSubs = db.GetSubmissionsByAssignment(selectedAssignment.Id);
            var usedGroups = existingSubs.Select(s => s.GroupNumber).ToList();
            var usedStudents = new List<string>();
            foreach (var sub in existingSubs)
            {
                var members = sub.TeamMembers.Split(',').Select(m => m.Trim()).Where(m => !string.IsNullOrEmpty(m));
                usedStudents.AddRange(members);
            }

            cmbGroups.Items.Clear();
            int groupsCount = selectedAssignment.TotalStudents > 0 ? selectedAssignment.TotalStudents : 8;
            for (int i = 1; i <= groupsCount; i++)
            {
                string gName = "Group " + i;
                if (!usedGroups.Contains(gName)) cmbGroups.Items.Add(gName);
            }
            if (cmbGroups.Items.Count > 0) cmbGroups.SelectedIndex = 0;

            clbMembers.Items.Clear();
            var allStudents = db.GetStudentsByClass(selectedClass);
            foreach (var s in allStudents)
            {
                if (!usedStudents.Contains(s)) clbMembers.Items.Add(s);
            }

            pnlSubmission.Controls.Clear();
            selectedFilePaths.Clear();

            if (selectedAssignment.SubmitType.Contains("Link"))
            {
                RoundedPanel txtWrapper = CreateRoundedTextBox(txtLink, 0, 0, pnlSubmission.Width);
                pnlSubmission.Controls.Add(txtWrapper);
            }
            else
            {
                btnUploadFile.Text = "Choose Files";
                btnUploadFile.Size = new Size(130, 38);
                btnUploadFile.Location = new Point(0, 0);
                btnUploadFile.BackColor = PrimaryBlue;
                btnUploadFile.ForeColor = Color.White;
                btnUploadFile.FlatStyle = FlatStyle.Flat;
                btnUploadFile.Cursor = Cursors.Hand;
                btnUploadFile.FlatAppearance.BorderSize = 0;

                btnUploadFile.Click -= BtnUploadFile_Click;
                btnUploadFile.Click += BtnUploadFile_Click;

                lblFileName.Text = "No files selected";
                lblFileName.Location = new Point(145, 10);
                lblFileName.AutoSize = true;
                lblFileName.Font = new Font("Segoe UI", 10);
                lblFileName.ForeColor = TextLight;

                pnlSubmission.Controls.Add(btnUploadFile);
                pnlSubmission.Controls.Add(lblFileName);
            }
        }

        private void BtnUploadFile_Click(object? sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "All Files (*.*)|*.*";
                ofd.Multiselect = true;

                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    selectedFilePaths = ofd.FileNames.ToList();
                    lblFileName.Text = $"{selectedFilePaths.Count} file(s) selected";
                    lblFileName.ForeColor = TextDark;
                }
            }
        }

        private void BtnSubmit_Click(object? sender, EventArgs e)
        {
            if (cmbAssignments.SelectedIndex < 0) { MessageBox.Show("Please select an assignment.", "Required", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            if (cmbGroups.SelectedIndex < 0) { MessageBox.Show("No available groups left. All groups may have already submitted.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            if (clbMembers.CheckedItems.Count == 0) { MessageBox.Show("Please check at least one team member from the list.", "Required", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

            // Validate the New Topic Field
            string topic = txtTopic.Text.Trim();
            if (string.IsNullOrWhiteSpace(topic)) { MessageBox.Show("Please enter a Project Topic.", "Required", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

            var assignment = currentAssignments[cmbAssignments.SelectedIndex];
            string submissionData = "";

            if (assignment.SubmitType.Contains("Link"))
            {
                submissionData = txtLink.Text.Trim();
                if (string.IsNullOrWhiteSpace(submissionData)) { MessageBox.Show("Please provide a valid URL link.", "Required", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            }
            else
            {
                if (selectedFilePaths.Count == 0) { MessageBox.Show("Please select at least one file to upload.", "Required", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                submissionData = string.Join("  |  ", selectedFilePaths.Select(System.IO.Path.GetFileName));
            }

            var selectedMembers = clbMembers.CheckedItems.Cast<string>().ToList();
            string membersString = string.Join(", ", selectedMembers);

            AssignmentSubmission newSub = new AssignmentSubmission
            {
                AssignmentId = assignment.Id,
                GroupNumber = cmbGroups.SelectedItem.ToString()!,
                TeamMembers = membersString,
                SubmissionData = submissionData,
                Status = "Submitted",
                // ASSUMES YOU ADDED 'Topic' PROPERTY TO YOUR MODEL
                 Topic = topic
            };

            db.AddSubmission(newSub);

            MessageBox.Show("Assignment submitted successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            this.Close();
        }

        // --- UI Helper Methods ---
        private Label CreateLabel(string text, int x, int y) => new Label { Text = text, Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = TextLight, Location = new Point(x, y), AutoSize = true };
        private RoundedPanel CreateRoundedTextBox(TextBox txt, int x, int y, int width) { RoundedPanel wrapper = new RoundedPanel { Size = new Size(width, 40), Location = new Point(x, y), BackColor = Color.White, BorderColor = BorderColor, BorderRadius = 8 }; txt.BorderStyle = BorderStyle.None; txt.Font = new Font("Segoe UI", 11); txt.Width = width - 20; txt.Location = new Point(10, 10); wrapper.Controls.Add(txt); return wrapper; }
        private RoundedPanel CreateCleanComboBox(ComboBox cmb, int x, int y, int width) { RoundedPanel wrapper = new RoundedPanel { Size = new Size(width, 40), Location = new Point(x, y), BackColor = Color.White, BorderColor = BorderColor, BorderRadius = 8 }; cmb.FlatStyle = FlatStyle.Flat; cmb.DropDownStyle = ComboBoxStyle.DropDownList; cmb.Font = new Font("Segoe UI", 11); cmb.Width = width - 10; cmb.Location = new Point(5, 7); wrapper.Controls.Add(cmb); return wrapper; }
    }
}