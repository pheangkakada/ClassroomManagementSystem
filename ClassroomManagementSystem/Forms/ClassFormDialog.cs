using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MySql.Data.MySqlClient;
using ClassroomManagementSystem.Components;
using ClassroomManagementSystem.Models;
using ClassroomManagementSystem.Helpers;

namespace ClassroomManagementSystem.Forms
{
    public class ClassFormData
    {
        public string ClassName { get; set; } = string.Empty;
        public string AcademicYear { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Room { get; set; } = string.Empty;
    }

    public class ClassFormDialog : Form
    {
        private readonly Color PrimaryBlue = Color.FromArgb(30, 144, 255);
        private readonly Color TextDark = Color.FromArgb(30, 41, 59);
        private readonly Color TextLight = Color.FromArgb(100, 116, 139);
        private readonly Color BorderColor = Color.FromArgb(226, 232, 240);
        private readonly Color BgColor = Color.White;

        // បានជួសជុលទី១៖ បង្កើត Object ClassData ទុកជាមុន ការពារកុំឱ្យគាំង (NullReferenceException) ពេលចុច Save
        public ClassFormData ClassData { get; private set; } = new ClassFormData();

        private int currentEditingId = -1;

        // Input Fields
        private TextBox txtClassName = new TextBox();
        private TextBox txtSubject = new TextBox();
        private TextBox txtRoom = new TextBox();
        private ComboBox cmbAcademicYear = new ComboBox();

        public ClassFormDialog(ClassModel? existingClass = null)
        {
            this.Size = new Size(500, 600);
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = BgColor;

            // បានជួសជុលទី២៖ ទាញយក ID មកទុកសិន មុននឹងហៅ InitializeLayout() ដើម្បីឱ្យចំណងជើងដូរទៅជា "Edit Class"
            if (existingClass != null)
            {
                currentEditingId = existingClass.Id;
            }

            this.Load += (s, e) => {
                GraphicsPath path = new GraphicsPath();
                int r = 20;
                path.AddArc(0, 0, r, r, 180, 90);
                path.AddArc(this.Width - r, 0, r, r, 270, 90);
                path.AddArc(this.Width - r, this.Height - r, r, r, 0, 90);
                path.AddArc(0, this.Height - r, r, r, 90, 90);
                path.CloseFigure();
                this.Region = new Region(path);
            };

            InitializeLayout();

            // បានជួសជុលទី៣៖ ទាញទិន្នន័យចាស់ទាំងអស់មកបំពេញចូលក្នុងប្រអប់វិញ (Pre-fill data) ពេលចុច Edit
            if (existingClass != null)
            {
                txtClassName.Text = existingClass.ClassName ?? "";
                txtSubject.Text = existingClass.Subject ?? "";
                txtRoom.Text = existingClass.Room ?? "";

                if (!string.IsNullOrEmpty(existingClass.Year))
                {
                    cmbAcademicYear.SelectedItem = existingClass.Year;
                }
            }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                const int CS_DROPSHADOW = 0x00020000;
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= CS_DROPSHADOW;
                return cp;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            using (GraphicsPath path = new GraphicsPath())
            {
                int r = 20;
                Rectangle rect = new Rectangle(1, 1, this.Width - 3, this.Height - 3);

                path.AddArc(rect.X, rect.Y, r, r, 180, 90);
                path.AddArc(rect.Right - r, rect.Y, r, r, 270, 90);
                path.AddArc(rect.Right - r, rect.Bottom - r, r, r, 0, 90);
                path.AddArc(rect.X, rect.Bottom - r, r, r, 90, 90);
                path.CloseFigure();

                using (Pen pen = new Pen(BorderColor, 2))
                {
                    e.Graphics.DrawPath(pen, path);
                }
            }
        }

        private void InitializeLayout()
        {
            Label lblTitle = new Label { Text = currentEditingId == -1 ? "Add New Class" : "Edit Class", Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = TextDark, Location = new Point(40, 30), AutoSize = true };
            this.Controls.Add(lblTitle);

            Label lblSubTitle = new Label { Text = "Enter the details for this class.", Font = new Font("Segoe UI", 10), ForeColor = TextLight, Location = new Point(42, 65), AutoSize = true };
            this.Controls.Add(lblSubTitle);

            Label btnClose = new Label { Text = "✕", Font = new Font("Segoe UI", 14, FontStyle.Bold), ForeColor = Color.LightGray, Location = new Point(this.Width - 40, 30), Cursor = Cursors.Hand, AutoSize = true };
            btnClose.Click += (s, e) => this.Close();
            btnClose.MouseEnter += (s, e) => btnClose.ForeColor = Color.Red;
            btnClose.MouseLeave += (s, e) => btnClose.ForeColor = Color.LightGray;
            this.Controls.Add(btnClose);

            int y = 110;
            int colX = 40;
            int width = 420;
            int spacing = 85;

            // Row 1: Class Name
            this.Controls.Add(CreateLabel("Class Name (e.g., M1 - Calculus)", colX, y));
            this.Controls.Add(CreateRoundedTextBox(txtClassName, colX, y + 25, width));
            y += spacing;

            // Row 2: Subject
            this.Controls.Add(CreateLabel("Subject (e.g., Mathematics)", colX, y));
            this.Controls.Add(CreateRoundedTextBox(txtSubject, colX, y + 25, width));
            y += spacing;

            // Row 3: Room
            this.Controls.Add(CreateLabel("Room Number", colX, y));
            this.Controls.Add(CreateRoundedTextBox(txtRoom, colX, y + 25, width));
            y += spacing;

            // Row 4: Year (Dropdown)
            this.Controls.Add(CreateLabel("Year", colX, y));

            cmbAcademicYear.Items.AddRange(new string[] { "Year 1", "Year 2", "Year 3", "Year 4" });
            cmbAcademicYear.SelectedIndex = 0; // Default to Year 1

            this.Controls.Add(CreateCleanComboBox(cmbAcademicYear, colX, y + 25, width));
            y += 100;

            // --- Footer Buttons ---
            Panel separator = new Panel { Size = new Size(this.Width, 1), BackColor = BorderColor, Location = new Point(0, y) };
            this.Controls.Add(separator);

            RoundedButton btnCancel = new RoundedButton
            {
                Text = "Cancel",
                BackColor = Color.White,
                ForeColor = TextLight,
                BorderColor = BorderColor,
                Size = new Size(100, 40),
                Location = new Point(this.Width - 270, y + 20),
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                BorderRadius = 8,
                Cursor = Cursors.Hand
            };
            btnCancel.Click += (s, e) => this.Close();

            RoundedButton btnSave = new RoundedButton
            {
                Text = "Save Class",
                BackColor = PrimaryBlue,
                ForeColor = Color.White,
                Size = new Size(120, 40),
                Location = new Point(this.Width - 160, y + 20),
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                BorderRadius = 8,
                Cursor = Cursors.Hand
            };
            btnSave.Click += BtnSave_Click;

            this.Controls.Add(btnCancel);
            this.Controls.Add(btnSave);
        }

        private Label CreateLabel(string text, int x, int y) { return new Label { Text = text, Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = TextLight, Location = new Point(x, y), AutoSize = true }; }

        private RoundedPanel CreateRoundedTextBox(TextBox txt, int x, int y, int width, int height = 40)
        {
            RoundedPanel wrapper = new RoundedPanel { Size = new Size(width, height), Location = new Point(x, y), BackColor = Color.White, BorderColor = BorderColor, BorderRadius = 8, Cursor = Cursors.IBeam };
            txt.BorderStyle = BorderStyle.None; txt.Font = new Font("Segoe UI", 11); txt.ForeColor = TextDark; txt.Width = width - 20; txt.Location = new Point(10, (height - txt.Height) / 2);
            wrapper.Controls.Add(txt);
            txt.Enter += (s, e) => { wrapper.BorderColor = PrimaryBlue; this.Invalidate(); };
            txt.Leave += (s, e) => { wrapper.BorderColor = BorderColor; this.Invalidate(); };
            wrapper.Click += (s, e) => txt.Focus();
            return wrapper;
        }

        private RoundedPanel CreateCleanComboBox(ComboBox cmb, int x, int y, int width)
        {
            RoundedPanel wrapper = new RoundedPanel { Size = new Size(width, 40), Location = new Point(x, y), BackColor = Color.White, BorderColor = BorderColor, BorderRadius = 8 };
            cmb.FlatStyle = FlatStyle.Flat;
            cmb.DropDownStyle = ComboBoxStyle.DropDownList;
            cmb.Font = new Font("Segoe UI", 11);
            cmb.Width = width - 10;
            cmb.Location = new Point(5, 7);
            wrapper.Controls.Add(cmb);
            return wrapper;
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtClassName.Text))
            {
                MessageBox.Show("Please enter a Class Name.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // --- DUPLICATE CLASS NAME CHECK ---
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string query = "SELECT COUNT(*) FROM Classes WHERE ClassName = @name AND Id != @id";

                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@name", txtClassName.Text.Trim());
                        cmd.Parameters.AddWithValue("@id", currentEditingId);

                        int count = Convert.ToInt32(cmd.ExecuteScalar());
                        if (count > 0)
                        {
                            MessageBox.Show($"A class named '{txtClassName.Text.Trim()}' already exists.\n\nPlease choose a unique name.", "Duplicate Name", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error checking database: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            // --- END DUPLICATE CHECK ---

            ClassData.ClassName = txtClassName.Text.Trim();
            ClassData.Subject = txtSubject.Text.Trim();
            ClassData.Room = txtRoom.Text.Trim();
            ClassData.AcademicYear = cmbAcademicYear.SelectedItem?.ToString() ?? "";

            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}