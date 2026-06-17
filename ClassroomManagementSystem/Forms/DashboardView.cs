using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using MySql.Data.MySqlClient;
using ClassroomManagementSystem.Components;
using ClassroomManagementSystem.Models;
using ClassroomManagementSystem.Helpers;

namespace ClassroomManagementSystem.Forms
{
    public class DashboardView : UserControl
    {
        private readonly Color PrimaryBlue = Color.FromArgb(30, 144, 255);
        private readonly Color TextColor = Color.FromArgb(51, 65, 85);
        private readonly Color SubTextColor = Color.FromArgb(100, 116, 139);
        private readonly Color CardBorder = Color.FromArgb(226, 232, 240);

        public event EventHandler<string>? ClassClicked;

        // UI Controls
        private FlowLayoutPanel cardContainer = new FlowLayoutPanel();
        private Panel tabsPanel = new Panel();
        private Label lblCount = new Label();

        // Data & State
        private List<ClassModel> dashboardClasses = new List<ClassModel>();
        private string activeYearTab = "Year 1";

        public DashboardView()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.White;
            this.Size = new Size(900, 800);

            InitializeLayout();
            RenderTabs();

            // Initial load
            LoadDashboardDataFromDatabase();

            // Magic trick: Automatically refresh the data every time this screen becomes visible!
            this.VisibleChanged += (s, e) =>
            {
                if (this.Visible)
                {
                    LoadDashboardDataFromDatabase();
                }
            };
        }

        private void InitializeLayout()
        {
            // Title
            Label lblTitle = new Label { Text = "Classes Dashboard", Font = new Font("Segoe UI", 24, FontStyle.Bold), ForeColor = PrimaryBlue, Location = new Point(40, 30), AutoSize = true };
            this.Controls.Add(lblTitle);

            // Tabs Panel Container
            tabsPanel.Location = new Point(40, 90);
            tabsPanel.Size = new Size(600, 40);
            this.Controls.Add(tabsPanel);

            // Dynamic Count Label
            lblCount.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            lblCount.ForeColor = Color.Black;
            lblCount.Location = new Point(40, 140);
            lblCount.AutoSize = true;
            this.Controls.Add(lblCount);

            // Card Container
            cardContainer.Location = new Point(40, 180);
            cardContainer.Size = new Size(this.Width - 60, this.Height - 200);
            cardContainer.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            cardContainer.AutoScroll = true;
            this.Controls.Add(cardContainer);
        }

        // --- NEW METHOD: Load Real Data & Count Enrolled Students ---
        private void LoadDashboardDataFromDatabase()
        {
            dashboardClasses.Clear();

            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();

                    // We use a LEFT JOIN so classes with 0 students still show up!
                    string query = @"
                        SELECT 
                            c.ClassName, 
                            c.AcademicYear, 
                            COUNT(s.Id) AS EnrolledCount 
                        FROM Classes c 
                        LEFT JOIN Students s ON c.ClassName = s.AssignedClass AND s.IsActive = 1
                        WHERE c.IsActive = 1 
                        GROUP BY c.ClassName, c.AcademicYear
                        ORDER BY c.ClassName ASC";

                    using (var cmd = new MySqlCommand(query, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            dashboardClasses.Add(new ClassModel
                            {
                                ClassName = reader.GetString("ClassName"),
                                Year = reader.GetString("AcademicYear"),
                                Enrolled = reader.GetInt32("EnrolledCount") // The dynamically counted students
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading dashboard data: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            // Redraw the screen with the fresh data
            RefreshCards();
        }

        // Draws the tabs and handles the active underline
        private void RenderTabs()
        {
            tabsPanel.Controls.Clear();
            string[] tabs = { "Year 1", "Year 2", "Year 3", "Year 4" };
            int xPos = 0;

            foreach (var tab in tabs)
            {
                bool isSelected = (tab == activeYearTab);

                Label lblTab = new Label
                {
                    Text = tab,
                    Font = new Font("Segoe UI", 12, isSelected ? FontStyle.Bold : FontStyle.Regular),
                    ForeColor = isSelected ? Color.Black : Color.Gray,
                    AutoSize = true,
                    Location = new Point(xPos, 0),
                    Cursor = Cursors.Hand
                };

                // Add active underline
                if (isSelected)
                {
                    tabsPanel.Controls.Add(new Panel { Height = 3, Width = lblTab.PreferredWidth, BackColor = Color.Black, Location = new Point(xPos, 28) });
                }

                // Click event to change filter
                lblTab.Click += (s, e) => {
                    activeYearTab = tab;
                    RenderTabs(); // Redraw tabs to move the underline
                    RefreshCards(); // Filter the cards
                };

                tabsPanel.Controls.Add(lblTab);
                xPos += 80;
            }
        }

        // Filters the data and redraws the cards
        private void RefreshCards()
        {
            cardContainer.Controls.Clear();

            // Filter the list by the selected tab
            var filteredClasses = dashboardClasses.Where(c => c.Year == activeYearTab).ToList();

            // Update the count label
            lblCount.Text = $"{filteredClasses.Count} Classes Active";

            if (filteredClasses.Count == 0)
            {
                cardContainer.Controls.Add(new Label { Text = "No active classes assigned to this year.", Font = new Font("Segoe UI", 12), ForeColor = SubTextColor, AutoSize = true, Margin = new Padding(10) });
                return;
            }

            // Draw the filtered cards
            foreach (var cls in filteredClasses)
            {
                AddClassCard(cls.ClassName, $"{cls.Enrolled} Students");
            }
        }

        private void AddClassCard(string className, string subtitle)
        {
            RoundedPanel card = new RoundedPanel
            {
                Size = new Size(220, 140),
                BackColor = Color.White,
                BorderColor = CardBorder,
                BorderWidth = 1,
                BorderRadius = 15,
                Margin = new Padding(0, 0, 25, 25),
                Cursor = Cursors.Hand
            };

            Panel accent = new Panel { Size = new Size(5, 50), BackColor = PrimaryBlue, Location = new Point(0, 45) };
            Label lblName = new Label { Text = className, Font = new Font("Segoe UI", 20, FontStyle.Bold), ForeColor = TextColor, AutoSize = true, Location = new Point(25, 40) };
            Label lblSub = new Label { Text = subtitle, Font = new Font("Segoe UI", 9, FontStyle.Regular), ForeColor = SubTextColor, AutoSize = true, Location = new Point(28, 80) };

            card.Controls.Add(accent);
            card.Controls.Add(lblName);
            card.Controls.Add(lblSub);

            // Make the card clickable to navigate to Class Details
            EventHandler onClick = (s, e) => ClassClicked?.Invoke(this, className);

            card.Click += onClick;
            accent.Click += onClick;
            lblName.Click += onClick;
            lblSub.Click += onClick;

            cardContainer.Controls.Add(card);
        }
    }
}