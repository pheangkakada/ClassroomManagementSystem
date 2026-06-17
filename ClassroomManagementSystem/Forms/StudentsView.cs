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
    public class StudentsView : UserControl
    {
        private readonly Color PrimaryBlue = Color.FromArgb(30, 144, 255);
        private readonly Color TextColor = Color.FromArgb(51, 65, 85);
        private readonly Color SubTextColor = Color.FromArgb(100, 116, 139);
        private readonly Color BorderColor = Color.FromArgb(226, 232, 240);
        private readonly Color BgColor = Color.FromArgb(248, 250, 252);
        private readonly Color ActivePill = Color.FromArgb(239, 246, 255);
        private readonly Color ActivePillText = Color.FromArgb(30, 144, 255);
        private readonly Color WarningOrange = Color.FromArgb(245, 158, 11);
        private readonly Color DangerRed = Color.FromArgb(239, 68, 68);
        private readonly Color SuccessGreen = Color.FromArgb(34, 197, 94);

        private List<StudentModel> studentsList = new List<StudentModel>();
        private string currentClassFilter = "All"; // Changed to filter by class
        private string currentSearchTerm = "";

        private FlowLayoutPanel rowsContainer = new FlowLayoutPanel();
        private Panel filtersPanel = new Panel();
        private TextBox txtSearch = new TextBox();
        private List<Button> classPills = new List<Button>();

        public StudentsView()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.White;

            InitializeLayout();

            // Initial load
            LoadDynamicFilterPills();
            LoadStudentsFromDatabase();

            // Magic trick: reload the filter pills and students if this screen is opened again
            this.VisibleChanged += (s, e) => {
                if (this.Visible)
                {
                    LoadDynamicFilterPills();
                    LoadStudentsFromDatabase();
                }
            };

            this.SizeChanged += (s, e) => {
                if (rowsContainer != null)
                {
                    foreach (Control row in rowsContainer.Controls) row.Width = rowsContainer.Width - 25;
                }
            };
        }

        private void InitializeLayout()
        {
            Label title = new Label { Text = "Students Management", Font = new Font("Segoe UI", 24, FontStyle.Bold), ForeColor = TextColor, Location = new Point(40, 30), AutoSize = true };
            this.Controls.Add(title);
            // --- NEW: Google Sheets Import Button ---
            RoundedButton btnImport = new RoundedButton
            {
                Text = "⭳ Import from Sheets",
                BackColor = Color.FromArgb(16, 185, 129), // Emerald Green
                ForeColor = Color.White,
                Size = new Size(180, 45),
                Location = new Point(this.Width - 410, 35), // Placed to the left of Add button
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                BorderRadius = 12,
                Cursor = Cursors.Hand
            };

            btnImport.Click += (s, e) => {
                using (ImportSheetDialog dialog = new ImportSheetDialog())
                {
                    if (dialog.ShowDialog() == DialogResult.OK)
                    {
                        // Refresh the table automatically after a successful import
                        LoadStudentsFromDatabase();
                    }
                }
            };

            this.Controls.Add(btnImport);
            RoundedButton btnAdd = new RoundedButton
            {
                Text = "+ Add Student",
                BackColor = PrimaryBlue,
                ForeColor = Color.White,
                Size = new Size(160, 45),
                Location = new Point(this.Width - 220, 35),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                BorderRadius = 12,
                Cursor = Cursors.Hand
            };
            btnAdd.Click += (s, e) => OpenStudentForm(null);
            this.Controls.Add(btnAdd);

            filtersPanel.Location = new Point(40, 100);
            filtersPanel.Size = new Size(this.Width - 80, 50);
            filtersPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            filtersPanel.AutoScroll = true; // Added scroll in case you have many classes
            this.Controls.Add(filtersPanel);

            RoundedPanel searchContainer = new RoundedPanel { Size = new Size(250, 40), Location = new Point(filtersPanel.Width - 250, 2), Anchor = AnchorStyles.Top | AnchorStyles.Right, BackColor = Color.White, BorderColor = BorderColor, BorderRadius = 20 };
            txtSearch.BorderStyle = BorderStyle.None; txtSearch.Font = new Font("Segoe UI", 11); txtSearch.ForeColor = Color.Gray; txtSearch.Text = "Search name..."; txtSearch.Location = new Point(15, 10); txtSearch.Width = 220;
            txtSearch.GotFocus += (s, e) => { if (txtSearch.Text == "Search name...") { txtSearch.Text = ""; txtSearch.ForeColor = TextColor; } };
            txtSearch.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(txtSearch.Text)) { txtSearch.Text = "Search name..."; txtSearch.ForeColor = Color.Gray; } };
            txtSearch.KeyUp += (s, e) => { currentSearchTerm = txtSearch.Text == "Search name..." ? "" : txtSearch.Text; RefreshData(); };
            searchContainer.Controls.Add(txtSearch);
            filtersPanel.Controls.Add(searchContainer);

            Panel tableHeader = new Panel { Location = new Point(40, 170), Size = new Size(this.Width - 80, 40), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, BackColor = BgColor };

            // Removed Year column, adjusted widths slightly
            string[] cols = { "NO.", "STUDENT NAME", "GENDER", "ASSIGNED CLASS", "STATUS", "ACTIONS" };
            int[] widths = { 50, 200, 100, 180, 120, 200 };
            int x = 20;
            for (int i = 0; i < cols.Length; i++)
            {
                tableHeader.Controls.Add(new Label { Text = cols[i], Font = new Font("Segoe UI", 8, FontStyle.Bold), ForeColor = SubTextColor, Location = new Point(x, 12), AutoSize = true });
                x += widths[i];
            }
            this.Controls.Add(tableHeader);

            rowsContainer.Location = new Point(40, 215);
            rowsContainer.Size = new Size(this.Width - 80, this.Height - 230);
            rowsContainer.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            rowsContainer.AutoScroll = true;
            rowsContainer.FlowDirection = FlowDirection.TopDown;
            rowsContainer.WrapContents = false;
            this.Controls.Add(rowsContainer);
        }

        // --- NEW: dynamically fetch class names for the pills ---
        private void LoadDynamicFilterPills()
        {
            // Clear existing pills (but keep the search bar)
            for (int i = filtersPanel.Controls.Count - 1; i >= 0; i--)
            {
                if (filtersPanel.Controls[i] is Button) filtersPanel.Controls.RemoveAt(i);
            }
            classPills.Clear();

            List<string> activeClasses = new List<string> { "All" };

            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string query = "SELECT ClassName FROM Classes WHERE IsActive = 1 ORDER BY ClassName ASC";
                    using (var cmd = new MySqlCommand(query, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            activeClasses.Add(reader.GetString("ClassName"));
                        }
                    }
                }
            }
            catch { /* Ignore error, just load 'All' */ }

            int pillX = 0;
            foreach (var cls in activeClasses)
            {
                Button pill = CreateFilterPill(cls);
                pill.Location = new Point(pillX, 5);
                filtersPanel.Controls.Add(pill);
                classPills.Add(pill);
                pillX += pill.Width + 10;
            }

            // Ensure "All" is active by default
            if (classPills.Count > 0)
            {
                // Find the pill matching the current filter, otherwise default to the first one ("All")
                var activePillToSet = classPills.FirstOrDefault(p => p.Text == currentClassFilter) ?? classPills[0];
                SetActivePill(activePillToSet);
            }
        }

        private void LoadStudentsFromDatabase()
        {
            studentsList.Clear();
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    // ADDED ProfilePicture to the SELECT query
                    string query = "SELECT Id, FullName, Gender, DateOfBirth, AssignedClass, ContactNumber, Address, ProfilePicture, IsActive FROM Students";
                    using (var cmd = new MySqlCommand(query, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var student = new StudentModel
                            {
                                Id = reader.GetInt32("Id"),
                                FullName = reader.GetString("FullName"),
                                Gender = reader.GetString("Gender"),
                                DateOfBirth = reader.GetDateTime("DateOfBirth"),
                                ClassName = reader.GetString("AssignedClass"),
                                ContactNumber = reader.IsDBNull(reader.GetOrdinal("ContactNumber")) ? "" : reader.GetString("ContactNumber"),
                                Address = reader.IsDBNull(reader.GetOrdinal("Address")) ? "" : reader.GetString("Address"),
                                IsActive = reader.GetBoolean("IsActive")
                            };

                            // Check if they have a photo!
                            if (!reader.IsDBNull(reader.GetOrdinal("ProfilePicture")))
                            {
                                student.ProfilePicture = (byte[])reader["ProfilePicture"];
                            }

                            studentsList.Add(student);
                        }
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("DB Error: " + ex.Message); }
            RefreshData();
        }

        private Button CreateFilterPill(string text)
        {
            Button btn = new Button { Text = text, AutoSize = true, Padding = new Padding(15, 5, 15, 5), FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10, FontStyle.Bold), Cursor = Cursors.Hand };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += (s, e) => { SetActivePill(btn); currentClassFilter = text; RefreshData(); };
            return btn;
        }

        private void SetActivePill(Button activeBtn)
        {
            foreach (var btn in classPills) { btn.BackColor = Color.White; btn.ForeColor = SubTextColor; }
            activeBtn.BackColor = ActivePill; activeBtn.ForeColor = ActivePillText;
        }

        private void RefreshData()
        {
            rowsContainer.Controls.Clear();
            var filtered = studentsList.Where(s =>
            {
                // Now filtering by the exact Class Name instead of Year
                bool matchClass = (currentClassFilter == "All") || (s.ClassName == currentClassFilter);
                bool matchSearch = string.IsNullOrEmpty(currentSearchTerm) || s.FullName.ToLower().Contains(currentSearchTerm.ToLower());
                return matchClass && matchSearch;
            }).ToList();

            if (filtered.Count == 0) return;

            int index = 1;
            foreach (var student in filtered)
            {
                rowsContainer.Controls.Add(CreateRow(student, index));
                index++;
            }
        }

        private RoundedPanel CreateRow(StudentModel student, int rowIndex)
        {
            RoundedPanel row = new RoundedPanel { Size = new Size(rowsContainer.Width - 25, 60), BackColor = Color.White, BorderColor = BorderColor, BorderRadius = 10, Margin = new Padding(0, 0, 0, 10) };
            int x = 20;

            row.Controls.Add(new Label { Text = rowIndex.ToString("D2"), Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = SubTextColor, Location = new Point(x, 20), AutoSize = true }); x += 50;
            row.Controls.Add(new Label { Text = student.FullName, Font = new Font("Segoe UI", 11, FontStyle.Bold), ForeColor = TextColor, Location = new Point(x, 18), AutoSize = true }); x += 200;
            row.Controls.Add(new Label { Text = student.Gender, Font = new Font("Segoe UI", 10), ForeColor = SubTextColor, Location = new Point(x, 20), AutoSize = true }); x += 100;
            row.Controls.Add(new Label { Text = student.ClassName, Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = PrimaryBlue, Location = new Point(x, 20), AutoSize = true }); x += 180;

            Color statusColor = student.IsActive ? SuccessGreen : Color.LightGray;
            Panel statusDot = new Panel { Size = new Size(10, 10), BackColor = statusColor, Location = new Point(x, 25) };
            System.Drawing.Drawing2D.GraphicsPath path = new System.Drawing.Drawing2D.GraphicsPath(); path.AddEllipse(0, 0, 10, 10); statusDot.Region = new Region(path);
            row.Controls.Add(statusDot);
            row.Controls.Add(new Label { Text = student.IsActive ? "Active" : "Inactive", Font = new Font("Segoe UI", 9), ForeColor = SubTextColor, Location = new Point(x + 15, 20), AutoSize = true }); x += 120;

            Label lblToggle = new Label { Text = student.IsActive ? "Deactivate" : "Activate", ForeColor = student.IsActive ? WarningOrange : SuccessGreen, Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(x, 20), Cursor = Cursors.Hand, AutoSize = true };
            AddHoverEffect(lblToggle, student.IsActive ? WarningOrange : SuccessGreen);
            lblToggle.Click += (s, e) => ToggleStudentStatus(student);
            row.Controls.Add(lblToggle); x += 80;

            Label lblEdit = new Label { Text = "Edit", ForeColor = PrimaryBlue, Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(x, 20), Cursor = Cursors.Hand, AutoSize = true };
            AddHoverEffect(lblEdit, PrimaryBlue);
            lblEdit.Click += (s, e) => OpenStudentForm(student);
            row.Controls.Add(lblEdit); x += 50;

            Label lblDelete = new Label { Text = "Delete", ForeColor = DangerRed, Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(x, 20), Cursor = Cursors.Hand, AutoSize = true };
            AddHoverEffect(lblDelete, DangerRed);
            lblDelete.Click += (s, e) => DeleteStudent(student);
            row.Controls.Add(lblDelete);

            return row;
        }

        private void AddHoverEffect(Label label, Color baseColor)
        {
            label.MouseEnter += (s, e) => label.Font = new Font("Segoe UI", 9, FontStyle.Bold | FontStyle.Underline);
            label.MouseLeave += (s, e) => label.Font = new Font("Segoe UI", 9, FontStyle.Bold);
        }

        private void ToggleStudentStatus(StudentModel student)
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("UPDATE Students SET IsActive = @active WHERE Id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@active", !student.IsActive);
                        cmd.Parameters.AddWithValue("@id", student.Id);
                        cmd.ExecuteNonQuery();
                    }
                }
                LoadStudentsFromDatabase();
            }
            catch (Exception ex) { MessageBox.Show("Error toggling status: " + ex.Message); }
        }

        private void DeleteStudent(StudentModel student)
        {
            if (MessageBox.Show($"Delete {student.FullName} permanently?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                try
                {
                    using (var conn = DatabaseHelper.GetConnection())
                    {
                        conn.Open();
                        using (var cmd = new MySqlCommand("DELETE FROM Students WHERE Id = @id", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", student.Id);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    LoadStudentsFromDatabase();
                }
                catch (Exception ex) { MessageBox.Show("Error deleting: " + ex.Message); }
            }
        }

        private void OpenStudentForm(StudentModel? studentToEdit)
        {
            using (StudentFormDialog dialog = new StudentFormDialog(studentToEdit))
            {
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    StudentFormData data = dialog.StudentData;
                    try
                    {
                        using (var conn = DatabaseHelper.GetConnection())
                        {
                            conn.Open();
                            MySqlCommand cmd;
                            if (studentToEdit == null)
                            {
                                // INSERT (Now includes ProfilePicture)
                                cmd = new MySqlCommand("INSERT INTO Students (FullName, Gender, DateOfBirth, AssignedClass, ContactNumber, Address, ProfilePicture, IsActive) VALUES (@name, @gender, @dob, @class, @contact, @address, @profilePic, 1)", conn);
                            }
                            else
                            {
                                // UPDATE (Now includes ProfilePicture)
                                cmd = new MySqlCommand("UPDATE Students SET FullName=@name, Gender=@gender, DateOfBirth=@dob, AssignedClass=@class, ContactNumber=@contact, Address=@address, ProfilePicture=@profilePic WHERE Id=@id", conn);
                                cmd.Parameters.AddWithValue("@id", studentToEdit.Id);
                            }

                            cmd.Parameters.AddWithValue("@name", data.FullName);
                            cmd.Parameters.AddWithValue("@gender", data.Gender);
                            cmd.Parameters.AddWithValue("@dob", data.DateOfBirth);
                            cmd.Parameters.AddWithValue("@class", data.AssignedClass);
                            cmd.Parameters.AddWithValue("@contact", data.ContactNumber);
                            cmd.Parameters.AddWithValue("@address", data.Address);

                            // Safely pass the picture bytes, or pass DBNull if no picture exists
                            if (data.ProfilePicture != null)
                            {
                                cmd.Parameters.AddWithValue("@profilePic", data.ProfilePicture);
                            }
                            else
                            {
                                cmd.Parameters.AddWithValue("@profilePic", DBNull.Value);
                            }

                            cmd.ExecuteNonQuery();
                        }
                        LoadStudentsFromDatabase();
                    }
                    catch (Exception ex) { MessageBox.Show("Error saving: " + ex.Message); }
                }
            }
        }
    }
}