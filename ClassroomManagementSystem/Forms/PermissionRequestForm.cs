using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using MySql.Data.MySqlClient;
using ClassroomManagementSystem.Helpers;

namespace ClassroomManagementSystem.Forms
{
    public class PermissionRequestForm : Form
    {
        private readonly Color PrimaryBlue = Color.FromArgb(30, 144, 255);
        private readonly Color BorderColor = Color.FromArgb(226, 232, 240);
        private readonly Color SuccessGreen = Color.FromArgb(16, 185, 129);

        private ComboBox cmbClass = new ComboBox();
        private TextBox txtSearchStudent = new TextBox();
        private ComboBox cmbStudent = new ComboBox();
        private DateTimePicker dtpDate = new DateTimePicker();
        private TextBox txtReason = new TextBox();

        private byte[]? proofImageBytes = null;
        private Button btnUpload = new Button();

        private List<ComboBoxItem> currentClassStudents = new List<ComboBoxItem>();

        public PermissionRequestForm()
        {
            this.Size = new Size(500, 650);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.White;
            this.Text = "Student Permission Request Portal";

            InitializeLayout();
            LoadClasses();
        }

        private void InitializeLayout()
        {
            this.Controls.Add(new Label { Text = "Request Absence Permission", Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = Color.FromArgb(30, 41, 59), Location = new Point(40, 20), AutoSize = true });
            this.Controls.Add(new Label { Text = "Submit your request and attach proof if available.", Font = new Font("Segoe UI", 10), ForeColor = Color.Gray, Location = new Point(42, 55), AutoSize = true });

            int y = 90;

            // 1. Class Selection
            this.Controls.Add(new Label { Text = "Select Class", Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = Color.Gray, Location = new Point(40, y), AutoSize = true });
            cmbClass.DropDownStyle = ComboBoxStyle.DropDownList; cmbClass.Font = new Font("Segoe UI", 11); cmbClass.Size = new Size(400, 30); cmbClass.Location = new Point(40, y + 20);
            cmbClass.SelectedIndexChanged += (s, e) => LoadStudents(cmbClass.SelectedItem?.ToString());
            this.Controls.Add(cmbClass);
            y += 65;

            // 2. UPDATED: Search Box explicitly mentions ID No. again
            this.Controls.Add(new Label { Text = "Search Student (Name or ID No.)", Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = Color.Gray, Location = new Point(40, y), AutoSize = true });
            txtSearchStudent.Font = new Font("Segoe UI", 11); txtSearchStudent.Size = new Size(400, 30); txtSearchStudent.Location = new Point(40, y + 20);
            txtSearchStudent.PlaceholderText = "e.g., Sokha or 0001";
            txtSearchStudent.TextChanged += (s, e) => FilterStudents(txtSearchStudent.Text);
            this.Controls.Add(txtSearchStudent);
            y += 65;

            // 3. Student Dropdown (Only shows names)
            this.Controls.Add(new Label { Text = "Select Your Name", Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = Color.Gray, Location = new Point(40, y), AutoSize = true });
            cmbStudent.DropDownStyle = ComboBoxStyle.DropDownList; cmbStudent.Font = new Font("Segoe UI", 11); cmbStudent.Size = new Size(400, 30); cmbStudent.Location = new Point(40, y + 20);
            this.Controls.Add(cmbStudent);
            y += 65;

            // 4. Date
            this.Controls.Add(new Label { Text = "Date of Absence", Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = Color.Gray, Location = new Point(40, y), AutoSize = true });
            dtpDate.Font = new Font("Segoe UI", 11); dtpDate.Size = new Size(400, 30); dtpDate.Location = new Point(40, y + 20);
            this.Controls.Add(dtpDate);
            y += 65;

            // 5. Reason
            this.Controls.Add(new Label { Text = "Reason for Absence", Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = Color.Gray, Location = new Point(40, y), AutoSize = true });
            txtReason.Multiline = true; txtReason.Font = new Font("Segoe UI", 11); txtReason.Size = new Size(400, 50); txtReason.Location = new Point(40, y + 20);
            this.Controls.Add(txtReason);
            y += 85;

            // 6. Upload Proof
            this.Controls.Add(new Label { Text = "Attach Document/Proof (Optional)", Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = Color.Gray, Location = new Point(40, y), AutoSize = true });
            btnUpload = new Button { Text = "📷 Upload Image...", BackColor = Color.FromArgb(241, 245, 249), ForeColor = PrimaryBlue, Font = new Font("Segoe UI", 10, FontStyle.Bold), Size = new Size(400, 40), Location = new Point(40, y + 20), Cursor = Cursors.Hand, FlatStyle = FlatStyle.Flat };
            btnUpload.FlatAppearance.BorderColor = BorderColor;
            btnUpload.Click += BtnUpload_Click;
            this.Controls.Add(btnUpload);
            y += 75;

            // 7. Submit
            Button btnSubmit = new Button { Text = "Submit Request", BackColor = PrimaryBlue, ForeColor = Color.White, Font = new Font("Segoe UI", 12, FontStyle.Bold), Size = new Size(400, 45), Location = new Point(40, y), Cursor = Cursors.Hand, FlatStyle = FlatStyle.Flat };
            btnSubmit.FlatAppearance.BorderSize = 0;
            btnSubmit.Click += BtnSubmit_Click;
            this.Controls.Add(btnSubmit);
        }

        private void BtnUpload_Click(object? sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp";
                ofd.Title = "Select Proof Image";

                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        Image img = Image.FromFile(ofd.FileName);
                        using (var ms = new System.IO.MemoryStream())
                        {
                            img.Save(ms, img.RawFormat);
                            proofImageBytes = ms.ToArray();
                        }

                        btnUpload.Text = "✔ Image Attached Successfully!";
                        btnUpload.BackColor = Color.FromArgb(236, 253, 245);
                        btnUpload.ForeColor = SuccessGreen;
                        btnUpload.FlatAppearance.BorderColor = SuccessGreen;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error loading image: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void LoadClasses()
        {
            cmbClass.Items.Clear();
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("SELECT ClassName FROM Classes WHERE IsActive = 1", conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read()) cmbClass.Items.Add(reader.GetString(0));
                    }
                }
            }
            catch { }
        }

        private void LoadStudents(string? className)
        {
            currentClassStudents.Clear();
            txtSearchStudent.Text = "";

            if (string.IsNullOrEmpty(className)) return;

            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new MySqlCommand("SELECT Id, FullName FROM Students WHERE AssignedClass = @class AND IsActive = 1", conn))
                    {
                        cmd.Parameters.AddWithValue("@class", className);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                int id = reader.GetInt32(0);
                                string name = reader.GetString(1);

                                // Text is Name, Value is ID (so it stays hidden but accessible)
                                currentClassStudents.Add(new ComboBoxItem { Text = name, Value = id });
                            }
                        }
                    }
                }
            }
            catch { }

            FilterStudents("");
        }

        // UPDATED: Now searches by checking the Name OR the ID Number
        private void FilterStudents(string searchTerm)
        {
            cmbStudent.Items.Clear();

            var filtered = currentClassStudents
                .Where(s =>
                    s.Text.IndexOf(searchTerm, StringComparison.OrdinalIgnoreCase) >= 0 || // Checks the Name
                    s.Value.ToString().Contains(searchTerm) || // Checks ID (e.g., "4")
                    s.Value.ToString("D4").Contains(searchTerm) // Checks formatted ID (e.g., "0004")
                )
                .ToArray();

            cmbStudent.Items.AddRange(filtered);

            if (cmbStudent.Items.Count > 0)
                cmbStudent.SelectedIndex = 0;
        }

        private void BtnSubmit_Click(object? sender, EventArgs e)
        {
            if (cmbClass.SelectedItem == null || cmbStudent.SelectedItem == null || string.IsNullOrWhiteSpace(txtReason.Text))
            {
                MessageBox.Show("Please fill out all required fields.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int studentId = ((ComboBoxItem)cmbStudent.SelectedItem).Value;

            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string query = "INSERT INTO PermissionRequests (StudentId, ClassName, RequestDate, Reason, Status, ProofImage) VALUES (@sId, @cName, @date, @reason, 'Pending', @proof)";
                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@sId", studentId);
                        cmd.Parameters.AddWithValue("@cName", cmbClass.SelectedItem!.ToString());
                        cmd.Parameters.AddWithValue("@date", dtpDate.Value.Date);
                        cmd.Parameters.AddWithValue("@reason", txtReason.Text.Trim());

                        if (proofImageBytes != null)
                            cmd.Parameters.AddWithValue("@proof", proofImageBytes);
                        else
                            cmd.Parameters.AddWithValue("@proof", DBNull.Value);

                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Your permission request has been sent to the teacher!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.Close();
            }
            catch (Exception ex) { MessageBox.Show("Error submitting: " + ex.Message); }
        }

        private class ComboBoxItem
        {
            public string Text { get; set; } = "";
            public int Value { get; set; }
            public override string ToString() => Text; // Only the Name displays in the ComboBox
        }
    }
}