using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ClassroomManagementSystem.Components;
using ClassroomManagementSystem.Forms;

namespace ClassroomManagementSystem
{
    public class MainForm : Form
    {
        private readonly Color PrimaryBlue = Color.FromArgb(30, 144, 255);
        private readonly Color MenuTextInactive = Color.FromArgb(200, 255, 255, 255);

        private SidebarPanel sidebar = null!;
        private Panel mainContent = null!;

        // NEW: Store the current user's data
        private string currentUserFullName;
        private string currentUserRole;

        // View Caches
        private DashboardView? dashboardView;
        private ClassesManagementView? classesView;
        private StudentsView? studentsView;

        private Dictionary<string, StudentAttendanceView> attendanceCache = new Dictionary<string, StudentAttendanceView>();

        // NEW: Add parameters to the constructor (they have defaults so Program.cs doesn't break)
        public MainForm(string fullName = "Admin User", string role = "Administrator")
        {
            currentUserFullName = fullName;
            currentUserRole = role;

            this.Text = "Classroom Dashboard";
            this.Size = new Size(1280, 850);
            this.MinimumSize = new Size(1000, 720);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.White;

            InitializeLayout();
        }

        private void InitializeLayout()
        {
            sidebar = new SidebarPanel { Dock = DockStyle.Left, Width = 280, BackColor = Color.White, Padding = new Padding(0) };
            mainContent = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(40, 30, 40, 30) };

            this.Controls.Add(mainContent);
            this.Controls.Add(sidebar);

            BuildSidebar();

            LoadView("Dashboard");
        }

        private void BuildSidebar()
        {
            sidebar.Controls.Add(new Label { Text = "CLASSROOM", ForeColor = PrimaryBlue, Font = new Font("Segoe UI", 20, FontStyle.Bold), AutoSize = true, Location = new Point(25, 20), BackColor = Color.Transparent });
            sidebar.Controls.Add(new Label { Text = "DASHBOARD", ForeColor = Color.FromArgb(30, 41, 59), Font = new Font("Segoe UI", 16, FontStyle.Bold), AutoSize = true, Location = new Point(35, 55), BackColor = Color.Transparent });

            // PROFILE SECTION 
            Panel profilePanel = new Panel
            {
                Size = new Size(230, 70),
                Location = new Point(25, 125), 
                BackColor = Color.Transparent
            };

            // Crisp White Avatar with Blue Text & Online Dot
            PictureBox pbProfile = new PictureBox { Size = new Size(48, 48), Location = new Point(0, 10), BackColor = Color.Transparent };
            pbProfile.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.FillEllipse(new SolidBrush(Color.White), 0, 0, 47, 47); // White circle background

                // NEW: Get the first letter of their name dynamically!
                string initial = string.IsNullOrWhiteSpace(currentUserFullName) ? "U" : currentUserFullName.Substring(0, 1).ToUpper();

                using (Font f = new Font("Segoe UI", 18, FontStyle.Bold))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    e.Graphics.DrawString(initial, f, new SolidBrush(PrimaryBlue), new Rectangle(0, 0, 48, 48), sf);
                }

            };
            profilePanel.Controls.Add(pbProfile);

            // DYNAMIC Name Text
            Label lblName = new Label
            {
                Text = currentUserFullName,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                Location = new Point(58, 14),
                AutoSize = true
            };
            profilePanel.Controls.Add(lblName);

            // DYNAMIC Role Text
            Label lblRole = new Label
            {
                Text = currentUserRole,
                ForeColor = Color.FromArgb(200, 255, 255, 255),
                Font = new Font("Segoe UI", 9, FontStyle.Regular),
                Location = new Point(60, 36),
                AutoSize = true
            };
            profilePanel.Controls.Add(lblRole);

            sidebar.Controls.Add(profilePanel);

            //MINIMALIST MENU SECTION
            sidebar.Controls.Add(new Label { Text = "MAIN MENU", ForeColor = Color.FromArgb(150, 255, 255, 255), Font = new Font("Segoe UI", 10, FontStyle.Bold), Location = new Point(25, 220), AutoSize = true, BackColor = Color.Transparent });

            string[] menus = { "Dashboard", "Classes Management", "Student Management"};
            int yPos = 260;

            foreach (var menu in menus)
            {
                bool isActive = menu == "Dashboard";
                Button btn = new Button
                {
                    Text = menu,
                    ForeColor = isActive ? Color.White : Color.FromArgb(180, 255, 255, 255),
                    BackColor = Color.Transparent,
                    Font = new Font("Segoe UI", 11, isActive ? FontStyle.Bold : FontStyle.Regular),
                    TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(25, 0, 0, 0), 
                    Size = new Size(280, 45), 
                    Location = new Point(0, yPos),
                    Cursor = Cursors.Hand,
                    FlatStyle = FlatStyle.Flat
                };

                btn.FlatAppearance.BorderSize = 0;
                btn.FlatAppearance.MouseDownBackColor = Color.Transparent;
                btn.FlatAppearance.MouseOverBackColor = Color.Transparent;

                btn.Paint += (s, e) =>
                {
                    if (btn.ForeColor == Color.White) 
                    {
                        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                        using (SolidBrush brush = new SolidBrush(Color.White))
                        {
                            e.Graphics.FillRectangle(brush, 0, 10, 4, 25); 
                        }
                    }
                };

                btn.Click += MenuButton_Click;
                sidebar.Controls.Add(btn);
                yPos += 45;
            }

         // LOGOUT BUTTON 
            Panel btnLogout = new Panel
            {
                Size = new Size(50, 50),
                Location = new Point(25, this.Height - 85), 
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
                Cursor = Cursors.Hand,
                BackColor = Color.Transparent
            };

            btnLogout.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen p = new Pen(Color.FromArgb(200, 255, 255, 255), 2))
                {
                    int iconX = 4;
                    int iconY = 10;

                    e.Graphics.DrawRectangle(p, iconX, iconY - 8, 12, 16);
                    e.Graphics.DrawLine(p, iconX + 8, iconY, iconX + 24, iconY);
                    e.Graphics.DrawLine(p, iconX + 18, iconY - 5, iconX + 24, iconY);
                    e.Graphics.DrawLine(p, iconX + 18, iconY + 5, iconX + 24, iconY);
                }
            };

            btnLogout.Click += (s, e) => {
                if (MessageBox.Show("Are you sure you want to log out?", "Confirm Logout", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    this.Hide();
                    var login = new Forms.LoginForm();
                    login.Closed += (sArgs, eArgs) => this.Close();
                    login.Show();
                }
            };

            sidebar.Controls.Add(btnLogout);
        }

        private void MenuButton_Click(object? sender, EventArgs e)
        {
            if (sender is Button clickedBtn)
            {
                foreach (Control ctrl in sidebar.Controls)
                {
                    if (ctrl is Button btn && btn.Text != "LogOut" && btn.Size.Width == 280)
                    {
                        btn.ForeColor = Color.FromArgb(180, 255, 255, 255);
                        btn.Font = new Font("Segoe UI", 11, FontStyle.Regular);
                        btn.Invalidate(); 
                    }
                }

                clickedBtn.ForeColor = Color.White;
                clickedBtn.Font = new Font("Segoe UI", 11, FontStyle.Bold);
                clickedBtn.Invalidate(); 

                // 3. Load the requested screen
                LoadView(clickedBtn.Text);
            }
        }

        private void LoadView(string viewName)
        {
            mainContent.Controls.Clear();

            if (viewName == "Dashboard")
            {
                if (dashboardView == null)
                {
                    dashboardView = new DashboardView();
                    dashboardView.ClassClicked += (s, className) => OpenClassDetails(className);
                }
                mainContent.Controls.Add(dashboardView);
            }
            else if (viewName == "Classes Management")
            {
                classesView ??= new ClassesManagementView();
                mainContent.Controls.Add(classesView);
            }
            else if (viewName == "Student Management")
            {
                studentsView ??= new StudentsView();
                mainContent.Controls.Add(studentsView);
            }
            else
            {
                Label lblPlaceholder = new Label { Text = viewName + " (Under Construction)", Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = Color.LightGray, Location = new Point(40, 30), AutoSize = true };
                mainContent.Controls.Add(lblPlaceholder);
            }
        }

        private void OpenClassDetails(string className)
        {
            mainContent.Controls.Clear();

            ClassDetailView detailView = new ClassDetailView(className);

            detailView.BackRequested += (s, e) => LoadView("Dashboard");
            detailView.AttendanceRequested += (s, clickedClassName) => OpenStudentAttendance(clickedClassName);
            detailView.AssignmentsRequested += (s, clickedClassName) => OpenAssignments(clickedClassName);
            detailView.ReportsRequested += (s, clickedClassName) => OpenClassReports(clickedClassName);

            mainContent.Controls.Add(detailView);
        }

        private void OpenStudentAttendance(string className)
        {
            mainContent.Controls.Clear();

            if (!attendanceCache.ContainsKey(className))
            {
                StudentAttendanceView newView = new StudentAttendanceView(className);
                newView.BackRequested += (s, e) => OpenClassDetails(className);
                attendanceCache[className] = newView;
            }

            mainContent.Controls.Add(attendanceCache[className]);
        }

        private void OpenAssignments(string className)
        {
            mainContent.Controls.Clear();

            ClassAssignmentsView assignmentsView = new ClassAssignmentsView(className);
            assignmentsView.BackRequested += (s, e) => OpenClassDetails(className);

            mainContent.Controls.Add(assignmentsView);
        }

        private void OpenClassReports(string className)
        {
            mainContent.Controls.Clear();

            ClassReportsView reportsView = new ClassReportsView(className);
            reportsView.BackRequested += (s, e) => OpenClassDetails(className);

            mainContent.Controls.Add(reportsView);
        }
    }
}