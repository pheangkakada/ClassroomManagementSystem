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
    public class ClassesManagementView : UserControl
    {
        // Colors
        private readonly Color PrimaryBlue = Color.FromArgb(30, 144, 255);
        private readonly Color TextColor = Color.FromArgb(51, 65, 85);
        private readonly Color SubTextColor = Color.FromArgb(100, 116, 139);
        private readonly Color BorderColor = Color.FromArgb(226, 232, 240);
        private readonly Color BgColor = Color.FromArgb(248, 250, 252);
        private readonly Color SuccessGreen = Color.FromArgb(34, 197, 94);
        private readonly Color WarningOrange = Color.FromArgb(245, 158, 11);
        private readonly Color DangerRed = Color.FromArgb(239, 68, 68);
        private readonly Color ActivePill = Color.FromArgb(239, 246, 255);
        private readonly Color ActivePillText = Color.FromArgb(30, 144, 255);

        private List<ClassModel> classesList = new List<ClassModel>();
        private string currentYearFilter = "All";
        private List<Button> yearPills = new List<Button>();

        private FlowLayoutPanel rowsContainer = new FlowLayoutPanel();
        private Panel filtersPanel = new Panel();
        private Label lblTotalClasses = new Label();
        private Label lblActiveClasses = new Label();
        private Label lblInactiveClasses = new Label();

        public ClassesManagementView()
        {
            this.Size = new Size(1000, 800);
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.White;

            InitializeLayout();
            LoadClassesFromDatabase();

            this.SizeChanged += (s, e) =>
            {
                if (rowsContainer != null)
                {
                    foreach (Control row in rowsContainer.Controls) row.Width = rowsContainer.Width - 25;
                }
            };
        }

        private void InitializeLayout()
        {
            this.Controls.Add(new Label { Text = "Class Management", Font = new Font("Segoe UI", 24, FontStyle.Bold), ForeColor = TextColor, Location = new Point(40, 30), AutoSize = true });

            RoundedButton btnAdd = new RoundedButton
            {
                Text = "+ Add New Class",
                BackColor = PrimaryBlue,
                ForeColor = Color.White,
                Size = new Size(160, 45),
                Location = new Point(this.Width - 220, 35),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                BorderRadius = 12,
                Cursor = Cursors.Hand
            };
            btnAdd.Click += (s, e) => OpenClassForm(null); // Passing null is now supported
            this.Controls.Add(btnAdd);

            lblTotalClasses = AddStatCard("Total Classes", 40, 90);
            lblActiveClasses = AddStatCard("Active Classes", 210, 90);
            lblInactiveClasses = AddStatCard("Inactive Classes", 380, 90);

            filtersPanel.Location = new Point(40, 180);
            filtersPanel.Size = new Size(this.Width - 80, 50);
            filtersPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            this.Controls.Add(filtersPanel);

            int pillX = 0;
            string[] years = { "All", "Year 1", "Year 2", "Year 3", "Year 4" };
            foreach (var year in years)
            {
                Button pill = CreateFilterPill(year);
                pill.Location = new Point(pillX, 5);
                filtersPanel.Controls.Add(pill);
                yearPills.Add(pill);
                pillX += pill.Width + 10;
            }
            SetActivePill(yearPills[0]);

            Panel header = new Panel { Location = new Point(40, 240), Size = new Size(this.Width - 80, 40), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, BackColor = BgColor };
            string[] cols = { "Class Name", "Subject", "Year", "Room", "Status", "Actions" };
            int[] widths = { 180, 160, 100, 120, 100, 200 };
            int x = 20;
            for (int i = 0; i < cols.Length; i++)
            {
                header.Controls.Add(new Label { Text = cols[i].ToUpper(), Font = new Font("Segoe UI", 8, FontStyle.Bold), ForeColor = SubTextColor, Location = new Point(x, 12), AutoSize = true });
                x += widths[i];
            }
            this.Controls.Add(header);

            rowsContainer.Location = new Point(40, 285);
            rowsContainer.Size = new Size(this.Width - 80, this.Height - 310);
            rowsContainer.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            rowsContainer.AutoScroll = true;
            rowsContainer.FlowDirection = FlowDirection.TopDown;
            rowsContainer.WrapContents = false;
            this.Controls.Add(rowsContainer);
        }

        private void LoadClassesFromDatabase()
        {
            classesList.Clear();
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string query = "SELECT Id, ClassName, Subject, AcademicYear, Room, IsActive FROM Classes";
                    using (var cmd = new MySqlCommand(query, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            classesList.Add(new ClassModel
                            {
                                Id = reader.GetInt32("Id"),
                                ClassName = reader.GetString("ClassName"),
                                Subject = reader.GetString("Subject"),
                                Year = reader.GetString("AcademicYear"),
                                Room = reader.GetString("Room"),
                                IsActive = reader.GetBoolean("IsActive")
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("DB Error: " + ex.Message);
            }
            RefreshData();
        }

        private Button CreateFilterPill(string text)
        {
            Button btn = new Button { Text = text, AutoSize = true, Padding = new Padding(15, 5, 15, 5), FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10, FontStyle.Bold), Cursor = Cursors.Hand };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += (s, e) => { SetActivePill(btn); currentYearFilter = text; RefreshData(); };
            return btn;
        }

        private void SetActivePill(Button activeBtn)
        {
            foreach (var btn in yearPills) { btn.BackColor = Color.White; btn.ForeColor = SubTextColor; }
            activeBtn.BackColor = ActivePill; activeBtn.ForeColor = ActivePillText;
        }

        private Label AddStatCard(string title, int x, int y)
        {
            RoundedPanel card = new RoundedPanel { Size = new Size(150, 70), Location = new Point(x, y), BorderColor = BorderColor, BorderRadius = 12 };
            card.Controls.Add(new Label { Text = title, Font = new Font("Segoe UI", 8), ForeColor = SubTextColor, Location = new Point(15, 12), AutoSize = true });
            Label valLabel = new Label { Text = "0", Font = new Font("Segoe UI", 14, FontStyle.Bold), ForeColor = TextColor, Location = new Point(15, 32), AutoSize = true };
            card.Controls.Add(valLabel);
            this.Controls.Add(card);
            return valLabel;
        }

        private void RefreshData()
        {
            lblTotalClasses.Text = classesList.Count.ToString();
            lblActiveClasses.Text = classesList.Count(c => c.IsActive).ToString();
            lblInactiveClasses.Text = classesList.Count(c => !c.IsActive).ToString();

            rowsContainer.Controls.Clear();
            var filtered = classesList.Where(c => currentYearFilter == "All" || c.Year == currentYearFilter).ToList();

            foreach (var cls in filtered)
                rowsContainer.Controls.Add(CreateRow(cls));
        }

        private RoundedPanel CreateRow(ClassModel cls)
        {
            RoundedPanel row = new RoundedPanel { Size = new Size(rowsContainer.Width - 25, 60), BackColor = Color.White, BorderColor = BorderColor, BorderRadius = 10, Margin = new Padding(0, 0, 0, 10) };

            int x = 20;
            row.Controls.Add(new Label { Text = cls.ClassName, Font = new Font("Segoe UI", 11, FontStyle.Bold), ForeColor = TextColor, Location = new Point(x, 18), AutoSize = true }); x += 180;
            row.Controls.Add(new Label { Text = cls.Subject, Font = new Font("Segoe UI", 10), ForeColor = SubTextColor, Location = new Point(x, 20), AutoSize = true }); x += 160;
            row.Controls.Add(new Label { Text = cls.Year, Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = PrimaryBlue, AutoSize = true, Location = new Point(x, 20) }); x += 100;
            row.Controls.Add(new Label { Text = cls.Room, Font = new Font("Segoe UI", 10), ForeColor = SubTextColor, Location = new Point(x, 20), AutoSize = true }); x += 120;

            Color statusColor = cls.IsActive ? SuccessGreen : Color.LightGray;
            Panel statusDot = new Panel { Size = new Size(10, 10), BackColor = statusColor, Location = new Point(x, 25) };
            System.Drawing.Drawing2D.GraphicsPath path = new System.Drawing.Drawing2D.GraphicsPath(); path.AddEllipse(0, 0, 10, 10); statusDot.Region = new Region(path);
            row.Controls.Add(statusDot);
            row.Controls.Add(new Label { Text = cls.IsActive ? "Active" : "Inactive", Font = new Font("Segoe UI", 9), ForeColor = SubTextColor, Location = new Point(x + 15, 20), AutoSize = true }); x += 100;

            Label lblToggle = new Label { Text = cls.IsActive ? "Deactivate" : "Activate", ForeColor = cls.IsActive ? WarningOrange : SuccessGreen, Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(x, 20), Cursor = Cursors.Hand, AutoSize = true };
            AddHoverEffect(lblToggle);
            lblToggle.Click += (s, e) => ToggleClassStatus(cls);
            row.Controls.Add(lblToggle); x += 80;

            Label lblEdit = new Label { Text = "Edit", ForeColor = PrimaryBlue, Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(x, 20), Cursor = Cursors.Hand, AutoSize = true };
            AddHoverEffect(lblEdit);
            lblEdit.Click += (s, e) => OpenClassForm(cls);
            row.Controls.Add(lblEdit); x += 50;

            Label lblDelete = new Label { Text = "Delete", ForeColor = DangerRed, Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(x, 20), Cursor = Cursors.Hand, AutoSize = true };
            AddHoverEffect(lblDelete);
            lblDelete.Click += (s, e) => DeleteClass(cls);
            row.Controls.Add(lblDelete);

            return row;
        }

        private void AddHoverEffect(Label label)
        {
            label.MouseEnter += (s, e) => label.Font = new Font("Segoe UI", 9, FontStyle.Bold | FontStyle.Underline);
            label.MouseLeave += (s, e) => label.Font = new Font("Segoe UI", 9, FontStyle.Bold);
        }

        private void ToggleClassStatus(ClassModel cls)
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("UPDATE Classes SET IsActive = @active WHERE Id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@active", !cls.IsActive);
                        cmd.Parameters.AddWithValue("@id", cls.Id);
                        cmd.ExecuteNonQuery();
                    }
                }
                LoadClassesFromDatabase();
            }
            catch (Exception ex) { MessageBox.Show("Error toggling status: " + ex.Message); }
        }

        private void DeleteClass(ClassModel cls)
        {
            // Updated warning message so the user knows students will be wiped out
            if (MessageBox.Show($"Delete {cls.ClassName} permanently?\n\nWARNING: All students currently assigned to this class will also be deleted from the database!", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Error) == DialogResult.Yes)
            {
                try
                {
                    using (var conn = DatabaseHelper.GetConnection())
                    {
                        conn.Open();

                        // 1. FIRST: Delete all students assigned to this class
                        using (var cmdDeleteStudents = new MySqlCommand("DELETE FROM Students WHERE AssignedClass = @className", conn))
                        {
                            cmdDeleteStudents.Parameters.AddWithValue("@className", cls.ClassName);
                            cmdDeleteStudents.ExecuteNonQuery();
                        }

                        // 2. THEN: Delete the class itself
                        using (var cmdDeleteClass = new MySqlCommand("DELETE FROM Classes WHERE Id = @id", conn))
                        {
                            cmdDeleteClass.Parameters.AddWithValue("@id", cls.Id);
                            cmdDeleteClass.ExecuteNonQuery();
                        }
                    }

                    LoadClassesFromDatabase(); // Refresh the table
                    MessageBox.Show($"Class '{cls.ClassName}' and all its students have been deleted.", "Deleted", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error deleting: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // FIXED: ADDED QUESTION MARK TO PARAMETER TYPE
        private void OpenClassForm(ClassModel? classToEdit)
        {
            using (ClassFormDialog dialog = new ClassFormDialog(classToEdit))
            {
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    ClassFormData data = dialog.ClassData;
                    try
                    {
                        using (var conn = DatabaseHelper.GetConnection())
                        {
                            conn.Open();
                            MySqlCommand cmd;
                            if (classToEdit == null) // INSERT
                            {
                                cmd = new MySqlCommand("INSERT INTO Classes (ClassName, Subject, AcademicYear, Room, IsActive) VALUES (@cName, @sub, @year, @room, 1)", conn);
                            }
                            else // UPDATE
                            {
                                cmd = new MySqlCommand("UPDATE Classes SET ClassName=@cName, Subject=@sub, AcademicYear=@year, Room=@room WHERE Id=@id", conn);
                                cmd.Parameters.AddWithValue("@id", classToEdit.Id);
                            }

                            cmd.Parameters.AddWithValue("@cName", data.ClassName);
                            cmd.Parameters.AddWithValue("@sub", data.Subject);
                            cmd.Parameters.AddWithValue("@year", data.AcademicYear);
                            cmd.Parameters.AddWithValue("@room", data.Room);
                            cmd.ExecuteNonQuery();
                        }
                        LoadClassesFromDatabase();
                    }
                    catch (Exception ex) { MessageBox.Show("Error saving: " + ex.Message); }
                }
            }
        }
    }
}