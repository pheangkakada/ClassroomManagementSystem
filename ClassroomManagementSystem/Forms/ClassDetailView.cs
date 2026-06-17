using System;
using System.Drawing;
using System.Windows.Forms;
using ClassroomManagementSystem.Components;
using ClassroomManagementSystem.Services; // IMPORTANT: Added to use DatabaseService

namespace ClassroomManagementSystem.Forms
{
    public class ClassDetailView : UserControl
    {
        // Modern Color Palette
        private readonly Color PrimaryBlue = Color.FromArgb(30, 144, 255);
        private readonly Color TextColor = Color.FromArgb(30, 41, 59);
        private readonly Color SubTextColor = Color.FromArgb(100, 116, 139);
        private readonly Color CardBorder = Color.FromArgb(226, 232, 240);
        private readonly Color BgColor = Color.White;

        // Accent Colors for Cards
        private readonly Color EmeraldGreen = Color.FromArgb(16, 185, 129);
        private readonly Color PurpleViolet = Color.FromArgb(139, 92, 246);
        private readonly Color AmberOrange = Color.FromArgb(245, 158, 11);

        public event EventHandler<string>? AttendanceRequested;
        public event EventHandler<string>? AssignmentsRequested;
        public event EventHandler<string>? ReportsRequested;
        public event EventHandler? BackRequested;

        public string ClassName { get; private set; }

        // Database connection
        private DatabaseService db = new DatabaseService();

        public ClassDetailView(string className)
        {
            this.ClassName = className;
            this.Dock = DockStyle.Fill;
            this.BackColor = BgColor;
            this.Size = new Size(900, 800);

            InitializeLayout();
        }

        private void InitializeLayout()
        {
            // --- Fetch Dynamic Data from Database ---
            int studentCount = db.GetStudentCountByClass(this.ClassName);
            string roomName = db.GetClassRoom(this.ClassName);

            // --- 1. Clean Back Button ---
            Label lblBack = new Label
            {
                Text = "← Back to Dashboard",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = SubTextColor,
                Location = new Point(40, 25),
                Cursor = Cursors.Hand,
                AutoSize = true
            };
            lblBack.Click += (s, e) => BackRequested?.Invoke(this, EventArgs.Empty);
            lblBack.MouseEnter += (s, e) => lblBack.ForeColor = PrimaryBlue;
            lblBack.MouseLeave += (s, e) => lblBack.ForeColor = SubTextColor;
            this.Controls.Add(lblBack);

            // --- 2. "Hero" Banner Section ---
            RoundedPanel heroBanner = new RoundedPanel
            {
                Size = new Size(this.Width - 80, 140),
                Location = new Point(40, 65),
                BackColor = Color.FromArgb(239, 246, 255),
                BorderColor = Color.FromArgb(219, 234, 254),
                BorderRadius = 20,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            heroBanner.Controls.Add(new Label
            {
                Text = ClassName,
                Font = new Font("Segoe UI", 28, FontStyle.Bold),
                ForeColor = PrimaryBlue,
                Location = new Point(30, 25),
                AutoSize = true
            });

            // --- DYNAMIC BADGES ---
            int badgeY = 85;
            int currentX = 35;

            // 1. DYNAMIC Students Badge
            var badgeStudents = CreateBadge($"{studentCount} Students", SubTextColor, currentX, badgeY);
            heroBanner.Controls.Add(badgeStudents);
            currentX += badgeStudents.Width + 15;

            // 2. DYNAMIC Room Badge
            // Formats to "Room X" unless the database already contains the word "Room"
            string formattedRoom = roomName.StartsWith("Room", StringComparison.OrdinalIgnoreCase) ? roomName : $"Room {roomName}";
            var badgeRoom = CreateBadge(formattedRoom, SubTextColor, currentX, badgeY);
            heroBanner.Controls.Add(badgeRoom);
            currentX += badgeRoom.Width + 15;

            // 3. Status Badge
            var badgeStatus = CreateBadge("Active", EmeraldGreen, currentX, badgeY);
            heroBanner.Controls.Add(badgeStatus);

            this.Controls.Add(heroBanner);

            // --- 3. Section Title ---
            this.Controls.Add(new Label
            {
                Text = "Class Modules",
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = TextColor,
                Location = new Point(40, 240),
                AutoSize = true
            });

            // --- 4. Horizontal Action Cards ---
            FlowLayoutPanel cardContainer = new FlowLayoutPanel
            {
                Location = new Point(40, 280),
                Size = new Size(this.Width - 80, 450),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                WrapContents = true
            };
            this.Controls.Add(cardContainer);

            cardContainer.Controls.Add(CreateActionCard(
                "Student Attendance", "A", PrimaryBlue,
                "Manage daily attendance records, mark students present, late, or absent."
            ));

            cardContainer.Controls.Add(CreateActionCard(
                "Assignments & Grades", "G", PurpleViolet,
                "Create new assignments, grade submissions, and track class performance."
            ));

            cardContainer.Controls.Add(CreateActionCard(
                "Class Reports", "R", AmberOrange,
                "Generate printable PDF reports for student progress and attendance."
            ));
        }

        private RoundedPanel CreateActionCard(string title, string iconLetter, Color accentColor, string description)
        {
            RoundedPanel card = new RoundedPanel
            {
                Size = new Size(380, 130),
                BackColor = Color.White,
                BorderColor = CardBorder,
                BorderRadius = 15,
                Margin = new Padding(0, 0, 20, 20),
                Cursor = Cursors.Hand
            };

            RoundedPanel iconBox = new RoundedPanel
            {
                Size = new Size(60, 60),
                Location = new Point(20, 35),
                BackColor = Color.FromArgb(20, accentColor),
                BorderColor = Color.Transparent,
                BorderRadius = 12
            };

            Label lblIcon = new Label
            {
                Text = iconLetter,
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                ForeColor = accentColor,
                AutoSize = false,
                Size = new Size(60, 60),
                TextAlign = ContentAlignment.MiddleCenter
            };
            iconBox.Controls.Add(lblIcon);
            card.Controls.Add(iconBox);

            Label lblTitle = new Label { Text = title, Font = new Font("Segoe UI", 14, FontStyle.Bold), ForeColor = TextColor, Location = new Point(95, 25), AutoSize = true };
            Label lblDesc = new Label { Text = description, Font = new Font("Segoe UI", 10), ForeColor = SubTextColor, Location = new Point(97, 55), Size = new Size(260, 45) };
            Label lblArrow = new Label { Text = "Open →", Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = accentColor, Location = new Point(97, 100), AutoSize = true };

            card.Controls.Add(lblTitle);
            card.Controls.Add(lblDesc);
            card.Controls.Add(lblArrow);

            EventHandler onEnter = (s, e) => { card.BorderColor = accentColor; card.Invalidate(); };
            EventHandler onLeave = (s, e) => { card.BorderColor = CardBorder; card.Invalidate(); };

            EventHandler onClick = (s, e) => {
                if (title == "Student Attendance")
                {
                    AttendanceRequested?.Invoke(this, ClassName);
                }
                else if (title == "Assignments & Grades")
                {
                    AssignmentsRequested?.Invoke(this, ClassName);
                }
                else if (title == "Class Reports")
                {
                    ReportsRequested?.Invoke(this, ClassName);
                }
            };

            WireUpEvents(card, onEnter, onLeave, onClick);

            return card;
        }

        private RoundedPanel CreateBadge(string text, Color textColor, int x, int y)
        {
            Font badgeFont = new Font("Segoe UI", 10, FontStyle.Bold);
            int textWidth = TextRenderer.MeasureText(text, badgeFont).Width;

            RoundedPanel badge = new RoundedPanel
            {
                Location = new Point(x, y),
                Size = new Size(textWidth + 16, 32),
                BackColor = Color.White,
                BorderColor = Color.White,
                BorderRadius = 6
            };

            Label lbl = new Label
            {
                Text = text,
                Font = badgeFont,
                ForeColor = textColor,
                AutoSize = true,
                Location = new Point(8, 5)
            };

            badge.Controls.Add(lbl);
            return badge;
        }

        private void WireUpEvents(Control parent, EventHandler onEnter, EventHandler onLeave, EventHandler onClick)
        {
            parent.MouseEnter += onEnter;
            parent.MouseLeave += onLeave;
            parent.Click += onClick;

            foreach (Control child in parent.Controls)
            {
                child.MouseEnter += onEnter;
                child.MouseLeave += onLeave;
                child.Click += onClick;

                if (child is Panel p)
                {
                    foreach (Control c in p.Controls)
                    {
                        c.MouseEnter += onEnter;
                        c.MouseLeave += onLeave;
                        c.Click += onClick;
                    }
                }
            }
        }
    }
}