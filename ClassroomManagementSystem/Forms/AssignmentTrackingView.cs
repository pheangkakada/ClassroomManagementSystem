using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ClassroomManagementSystem.Components;
using ClassroomManagementSystem.Services;

namespace ClassroomManagementSystem.Forms
{
    public class AssignmentTrackingView : UserControl
    {
        private readonly Color PrimaryBlue = Color.FromArgb(30, 144, 255);
        private readonly Color TextDark = Color.FromArgb(15, 23, 42);
        private readonly Color TextLight = Color.FromArgb(71, 85, 105);
        private readonly Color BorderColor = Color.FromArgb(203, 213, 225);
        private readonly Color BgColor = Color.White;
        private readonly Color RowHoverColor = Color.FromArgb(248, 250, 252);

        private readonly Color StatusGreen = Color.FromArgb(16, 185, 129);
        private readonly Color StatusRed = Color.FromArgb(239, 68, 68);
        private readonly Color ActionBlue = Color.FromArgb(14, 165, 233);

        public event EventHandler? BackRequested;
        private AssignmentRecord assignment;
        private string className;

        private DatabaseService db = new DatabaseService();
        private List<AssignmentSubmission> submissions = new List<AssignmentSubmission>();
        private FlowLayoutPanel rowsContainer = new FlowLayoutPanel();

        public AssignmentTrackingView(AssignmentRecord assignmentData, string className)
        {
            this.assignment = assignmentData;
            this.className = className;
            this.Dock = DockStyle.Fill;
            this.BackColor = BgColor;

            LoadDataFromDatabase();
            InitializeLayout();

            rowsContainer.SizeChanged += (s, e) => {
                foreach (Control row in rowsContainer.Controls) row.Width = rowsContainer.Width - 25;
            };
        }

        private void LoadDataFromDatabase()
        {
            var realSubmissions = db.GetSubmissionsByAssignment(assignment.Id);
            submissions.Clear();

            int expectedSubmissions = assignment.TotalStudents > 0 ? assignment.TotalStudents : 8;

            for (int i = 1; i <= expectedSubmissions; i++)
            {
                string groupName = "Group " + i;
                var existingSub = realSubmissions.FirstOrDefault(s => s.GroupNumber == groupName);

                if (existingSub != null)
                {
                    submissions.Add(existingSub);
                }
                else
                {
                    submissions.Add(new AssignmentSubmission
                    {
                        AssignmentId = assignment.Id,
                        GroupNumber = groupName,
                        TeamMembers = "",
                        SubmissionData = "",
                        Status = "Not Submitted",
                        // Topic = "" // Defaults to empty
                    });
                }
            }
        }

        private void InitializeLayout()
        {
            Label lblBack = new Label { Text = "← Back to Assignments", Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = TextLight, Location = new Point(40, 25), Cursor = Cursors.Hand, AutoSize = true };
            lblBack.Click += (s, e) => BackRequested?.Invoke(this, EventArgs.Empty);
            lblBack.MouseEnter += (s, e) => lblBack.ForeColor = PrimaryBlue;
            lblBack.MouseLeave += (s, e) => lblBack.ForeColor = TextLight;
            this.Controls.Add(lblBack);

            this.Controls.Add(new Label { Text = "Class: " + className, Font = new Font("Segoe UI", 12, FontStyle.Bold), ForeColor = PrimaryBlue, Location = new Point(40, 60), AutoSize = true });
            this.Controls.Add(new Label { Text = assignment.Title, Font = new Font("Segoe UI", 24, FontStyle.Bold), ForeColor = TextDark, Location = new Point(36, 85), AutoSize = true });
            this.Controls.Add(new Label { Text = $"Format: {assignment.SubmitType}  •  Category: {assignment.Type}", Font = new Font("Segoe UI", 11), ForeColor = TextLight, Location = new Point(42, 135), AutoSize = true });

            Panel header = new Panel { Location = new Point(40, 190), Size = new Size(this.Width - 80, 40), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, BackColor = Color.Transparent };

            header.Controls.Add(new Label { Text = "NO.", Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = TextLight, Location = new Point(30, 12), AutoSize = true });
            header.Controls.Add(new Label { Text = "GROUP DETAILS", Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = TextLight, Location = new Point(120, 12), AutoSize = true });
            header.Controls.Add(new Label { Text = "STATUS", Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = TextLight, Location = new Point(header.Width - 400, 12), Anchor = AnchorStyles.Top | AnchorStyles.Right, AutoSize = true });
            header.Controls.Add(new Label { Text = "ACTIONS", Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = TextLight, Location = new Point(header.Width - 180, 12), Anchor = AnchorStyles.Top | AnchorStyles.Right, AutoSize = true });
            this.Controls.Add(header);

            rowsContainer.Location = new Point(40, 235);
            rowsContainer.Size = new Size(this.Width - 80, this.Height - 270);
            rowsContainer.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            rowsContainer.AutoScroll = true;
            rowsContainer.FlowDirection = FlowDirection.TopDown;
            rowsContainer.WrapContents = false;
            this.Controls.Add(rowsContainer);

            RenderRows();
        }

        private void RenderRows()
        {
            rowsContainer.Controls.Clear();
            int index = 1;
            foreach (var sub in submissions) { rowsContainer.Controls.Add(CreateRow(sub, index++)); }
        }

        private RoundedPanel CreateRow(AssignmentSubmission sub, int index)
        {
            int rowWidth = rowsContainer.Width - 25;
            if (rowWidth < 500) rowWidth = 1050;

            List<string> membersList = string.IsNullOrWhiteSpace(sub.TeamMembers)
                ? new List<string>()
                : sub.TeamMembers.Split(',').Select(m => m.Trim()).ToList();
            bool hasMembers = membersList.Count > 0;

            // Increased base height to accommodate the new Topic line
            int baseHeight = 110;
            int membersHeight = hasMembers ? (membersList.Count * 22) : 0;
            int rowHeight = hasMembers ? (baseHeight + membersHeight) : 110;

            RoundedPanel row = new RoundedPanel { Size = new Size(rowWidth, rowHeight), BackColor = Color.White, BorderColor = BorderColor, BorderRadius = 15, Margin = new Padding(0, 0, 0, 15) };

            row.Controls.Add(new Label { Text = index.ToString("D2"), Font = new Font("Segoe UI", 16, FontStyle.Bold), ForeColor = TextDark, Location = new Point(30, 25), AutoSize = true });
            row.Controls.Add(new Label { Text = sub.GroupNumber, Font = new Font("Segoe UI", 14, FontStyle.Bold), ForeColor = TextDark, Location = new Point(120, 25), AutoSize = true });

            // ==========================================
            // NEW: DISPLAY TOPIC
            // ==========================================
            // (Assumes you add sub.Topic to your AssignmentSubmission class)
            // Uncomment the actual variable once you add it to the model:
            // string topicText = string.IsNullOrWhiteSpace(sub.Topic) ? "No topic specified" : sub.Topic;
            string topicText = string.IsNullOrWhiteSpace(sub.Topic) ? "No topic specified" : sub.Topic;

            row.Controls.Add(new Label
            {
                Text = "Topic: " + topicText,
                Font = new Font("Segoe UI", 11, FontStyle.Italic),
                ForeColor = PrimaryBlue,
                Location = new Point(122, 52),
                AutoSize = true
            });
            if (hasMembers)
            {
                row.Controls.Add(new Label { Text = "Team Member", Font = new Font("Segoe UI", 10), ForeColor = TextDark, Location = new Point(122, 80), AutoSize = true });
                string formattedList = string.Join("\n", membersList.Select((name, i) => $"{i + 1}. {name}"));
                row.Controls.Add(new Label { Text = formattedList, Font = new Font("Segoe UI", 10), ForeColor = TextDark, Location = new Point(122, 100), AutoSize = true });
            }
            else
            {
                row.Controls.Add(new Label { Text = "No members assigned", Font = new Font("Segoe UI", 10, FontStyle.Italic), ForeColor = TextLight, Location = new Point(122, 80), AutoSize = true });
            }

            Color statusColor = sub.Status == "Submitted" ? StatusGreen : StatusRed;
            row.Controls.Add(new Label { Text = sub.Status, Font = new Font("Segoe UI", 13, FontStyle.Bold), ForeColor = statusColor, Location = new Point(rowWidth - 400, 25), Anchor = AnchorStyles.Top | AnchorStyles.Right, AutoSize = true });

            if (sub.Status == "Submitted")
            {
                Label lblView = new Label { Text = "View Work", Font = new Font("Segoe UI", 12, FontStyle.Bold), ForeColor = ActionBlue, Location = new Point(rowWidth - 230, 25), Anchor = AnchorStyles.Top | AnchorStyles.Right, Cursor = Cursors.Hand, AutoSize = true };
                lblView.Click += (s, e) => {
                    using (var dialog = new FormsubmissionDialog(sub.GroupNumber, membersList, assignment.SubmitType, sub.SubmissionData))
                    {
                        dialog.ShowDialog();
                    }
                };
                lblView.MouseEnter += (s, e) => lblView.Font = new Font("Segoe UI", 12, FontStyle.Bold | FontStyle.Underline);
                lblView.MouseLeave += (s, e) => lblView.Font = new Font("Segoe UI", 12, FontStyle.Bold);
                row.Controls.Add(lblView);

                Label lblResubmit = new Label { Text = "ReSubmit", Font = new Font("Segoe UI", 12, FontStyle.Bold), ForeColor = StatusRed, Location = new Point(rowWidth - 110, 25), Anchor = AnchorStyles.Top | AnchorStyles.Right, Cursor = Cursors.Hand, AutoSize = true };
                lblResubmit.Click += (s, e) => {
                    var confirmResult = MessageBox.Show($"Are you sure you want to request a ReSubmit for {sub.GroupNumber}?\n\nThis will clear their current submission.", "Confirm ReSubmit", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                    if (confirmResult == DialogResult.Yes)
                    {
                        db.DeleteSubmission(assignment.Id, sub.GroupNumber);
                        LoadDataFromDatabase();
                        RenderRows();
                    }
                };
                lblResubmit.MouseEnter += (s, e) => lblResubmit.Font = new Font("Segoe UI", 12, FontStyle.Bold | FontStyle.Underline);
                lblResubmit.MouseLeave += (s, e) => lblResubmit.Font = new Font("Segoe UI", 12, FontStyle.Bold);
                row.Controls.Add(lblResubmit);
            }

            EventHandler onEnter = (s, e) => row.BackColor = RowHoverColor;
            EventHandler onLeave = (s, e) => row.BackColor = Color.White;
            row.MouseEnter += onEnter; row.MouseLeave += onLeave;

            foreach (Control c in row.Controls)
            {
                if (c is Label lbl && lbl.Text != "View Work" && lbl.Text != "ReSubmit")
                {
                    c.MouseEnter += onEnter; c.MouseLeave += onLeave;
                }
            }

            return row;
        }
    }
}