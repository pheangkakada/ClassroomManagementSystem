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
    public class StudentFormData
    {
        public string FullName { get; set; } = string.Empty;
        public string Gender { get; set; } = "Male";
        public DateTime DateOfBirth { get; set; } = DateTime.Now.AddYears(-15);
        public string AssignedClass { get; set; } = string.Empty;
        public string ContactNumber { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public byte[]? ProfilePicture { get; set; } = null; // Added for Photo
    }

    public class StudentFormDialog : Form
    {
        private readonly Color PrimaryBlue = Color.FromArgb(30, 144, 255);
        private readonly Color TextDark = Color.FromArgb(30, 41, 59);
        private readonly Color TextLight = Color.FromArgb(100, 116, 139);
        private readonly Color BorderColor = Color.FromArgb(226, 232, 240);
        private readonly Color BgColor = Color.White;

        public StudentFormData StudentData { get; private set; } = new StudentFormData();

        // Form Controls
        private TextBox txtFullName = new TextBox();
        private DateTimePicker dtpDOB = new DateTimePicker();
        private ComboBox cmbAssignedClass = new ComboBox();
        private TextBox txtContact = new TextBox();
        private TextBox txtAddress = new TextBox();
        private PictureBox pbProfile = new PictureBox(); // Added for Photo

        // Gender Toggle State
        private Button btnMale = new Button();
        private Button btnFemale = new Button();

        public StudentFormDialog(StudentModel? existingStudent = null)
        {
            this.Size = new Size(600, 600);
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = BgColor;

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

            // IF EDITING: Pre-fill the data
            if (existingStudent != null)
            {
                txtFullName.Text = existingStudent.FullName;

                if (existingStudent.DateOfBirth >= dtpDOB.MinDate && existingStudent.DateOfBirth <= dtpDOB.MaxDate)
                    dtpDOB.Value = existingStudent.DateOfBirth;

                if (!cmbAssignedClass.Items.Contains(existingStudent.ClassName))
                    cmbAssignedClass.Items.Add(existingStudent.ClassName);
                cmbAssignedClass.SelectedItem = existingStudent.ClassName;

                txtContact.Text = existingStudent.ContactNumber;
                txtAddress.Text = existingStudent.Address;

                if (existingStudent.Gender == "Female") btnFemale.PerformClick();
                else btnMale.PerformClick();

                // LOAD SAVED PHOTO
                if (existingStudent.ProfilePicture != null && existingStudent.ProfilePicture.Length > 0)
                {
                    using (var ms = new System.IO.MemoryStream(existingStudent.ProfilePicture))
                    {
                        pbProfile.Image = Image.FromStream(ms);
                        StudentData.ProfilePicture = existingStudent.ProfilePicture;
                    }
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
            Label lblTitle = new Label { Text = "Add New Student", Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = TextDark, Location = new Point(40, 30), AutoSize = true };
            this.Controls.Add(lblTitle);

            Label lblSubTitle = new Label { Text = "Enter the student's personal and academic details.", Font = new Font("Segoe UI", 10), ForeColor = TextLight, Location = new Point(42, 65), AutoSize = true };
            this.Controls.Add(lblSubTitle);

            Label btnClose = new Label { Text = "✕", Font = new Font("Segoe UI", 14, FontStyle.Bold), ForeColor = Color.LightGray, Location = new Point(this.Width - 40, 30), Cursor = Cursors.Hand, AutoSize = true };
            btnClose.Click += (s, e) => this.Close();
            btnClose.MouseEnter += (s, e) => btnClose.ForeColor = Color.Red;
            btnClose.MouseLeave += (s, e) => btnClose.ForeColor = Color.LightGray;
            this.Controls.Add(btnClose);

            // --- NEW: PROFILE PICTURE BOX ---
            RoundedPanel picContainer = new RoundedPanel { Size = new Size(90, 90), Location = new Point(this.Width - 140, 65), BackColor = Color.FromArgb(241, 245, 249), BorderColor = BorderColor, BorderRadius = 45 };
            pbProfile.Size = new Size(90, 90);
            pbProfile.Location = new Point(0, 0);
            pbProfile.SizeMode = PictureBoxSizeMode.Zoom;
            picContainer.Controls.Add(pbProfile);
            this.Controls.Add(picContainer);

            Label lblUpload = new Label { Text = "📷 Upload Photo", Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = PrimaryBlue, Location = new Point(this.Width - 145, 160), Cursor = Cursors.Hand, AutoSize = true };
            lblUpload.Click += (s, e) => {
                using (OpenFileDialog ofd = new OpenFileDialog())
                {
                    ofd.Filter = "Image Files|*.jpg;*.jpeg;*.png";
                    if (ofd.ShowDialog() == DialogResult.OK)
                    {
                        pbProfile.Image = Image.FromFile(ofd.FileName);
                        using (var ms = new System.IO.MemoryStream())
                        {
                            pbProfile.Image.Save(ms, pbProfile.Image.RawFormat);
                            StudentData.ProfilePicture = ms.ToArray();
                        }
                    }
                }
            };
            this.Controls.Add(lblUpload);

            // --- Form Grid Layout ---
            int y = 110;
            int leftCol = 40;
            int rightCol = 310;
            int colWidth = 250;
            int fullWidth = 380; // Shorter width to make room for the picture

            // Row 1: Full Name
            this.Controls.Add(CreateLabel("Full Name", leftCol, y));
            this.Controls.Add(CreateRoundedTextBox(txtFullName, leftCol, y + 25, fullWidth));
            y += 85;

            // Row 2: Gender | DOB
            this.Controls.Add(CreateLabel("Gender", leftCol, y));
            this.Controls.Add(CreateGenderToggle(leftCol, y + 25));

            this.Controls.Add(CreateLabel("Date of Birth", rightCol, y));
            this.Controls.Add(CreateCleanDatePicker(dtpDOB, rightCol, y + 25, colWidth));
            y += 85;

            // Row 3: Assigned Class | Contact Number
            LoadClassesFromDatabase();
            if (cmbAssignedClass.Items.Count > 0) cmbAssignedClass.SelectedIndex = 0;
            this.Controls.Add(CreateLabel("Assigned Class", leftCol, y));
            this.Controls.Add(CreateCleanComboBox(cmbAssignedClass, leftCol, y + 25, colWidth));

            this.Controls.Add(CreateLabel("Contact Number", rightCol, y));
            this.Controls.Add(CreateRoundedTextBox(txtContact, rightCol, y + 25, colWidth));
            y += 85;

            // Row 4: Address 
            this.Controls.Add(CreateLabel("Home Address", leftCol, y));
            txtAddress.Multiline = true;
            this.Controls.Add(CreateRoundedTextBox(txtAddress, leftCol, y + 25, 520, 80));
            y += 130;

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
                Location = new Point(this.Width - 350, y + 20),
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                BorderRadius = 8,
                Cursor = Cursors.Hand
            };
            btnCancel.FlatAppearance.MouseOverBackColor = Color.White;
            btnCancel.FlatAppearance.MouseDownBackColor = Color.White;
            btnCancel.Click += (s, e) => this.Close();

            RoundedButton btnSave = new RoundedButton
            {
                Text = "Save Student",
                BackColor = PrimaryBlue,
                ForeColor = Color.White,
                Size = new Size(140, 40),
                Location = new Point(this.Width - 180, y + 20),
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                BorderRadius = 8,
                Cursor = Cursors.Hand
            };
            btnSave.Click += BtnSave_Click;

            this.Controls.Add(btnCancel);
            this.Controls.Add(btnSave);
        }

        private void LoadClassesFromDatabase()
        {
            cmbAssignedClass.Items.Clear();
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
                            cmbAssignedClass.Items.Add(reader.GetString("ClassName"));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading classes: " + ex.Message);
            }

            if (cmbAssignedClass.Items.Count == 0)
                cmbAssignedClass.Items.Add("No Active Classes Found");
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

        private Panel CreateGenderToggle(int x, int y)
        {
            Panel container = new Panel { Size = new Size(250, 40), Location = new Point(x, y) };
            btnMale = new Button { Text = "Male", Size = new Size(120, 40), Location = new Point(0, 0), FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10, FontStyle.Bold), Cursor = Cursors.Hand, BackColor = PrimaryBlue, ForeColor = Color.White };
            btnMale.FlatAppearance.BorderColor = PrimaryBlue;
            btnFemale = new Button { Text = "Female", Size = new Size(120, 40), Location = new Point(130, 0), FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10, FontStyle.Bold), Cursor = Cursors.Hand, BackColor = Color.White, ForeColor = TextLight };
            btnFemale.FlatAppearance.BorderColor = BorderColor;

            Action<Button> selectGender = (selected) => {
                StudentData.Gender = selected.Text;
                btnMale.BackColor = Color.White; btnMale.ForeColor = TextLight; btnMale.FlatAppearance.BorderColor = BorderColor;
                btnFemale.BackColor = Color.White; btnFemale.ForeColor = TextLight; btnFemale.FlatAppearance.BorderColor = BorderColor;
                selected.BackColor = PrimaryBlue; selected.ForeColor = Color.White; selected.FlatAppearance.BorderColor = PrimaryBlue;
            };

            btnMale.Click += (s, e) => selectGender(btnMale);
            btnFemale.Click += (s, e) => selectGender(btnFemale);
            container.Controls.Add(btnMale); container.Controls.Add(btnFemale);
            return container;
        }

        private RoundedPanel CreateCleanDatePicker(DateTimePicker dtp, int x, int y, int width)
        {
            RoundedPanel wrapper = new RoundedPanel { Size = new Size(width, 40), Location = new Point(x, y), BackColor = Color.White, BorderColor = BorderColor, BorderRadius = 8 };
            Panel clip = new Panel { Size = new Size(width - 4, 30), Location = new Point(2, 5), BackColor = Color.White };
            dtp.Location = new Point(-3, -2); dtp.Width = width + 5; dtp.Font = new Font("Segoe UI", 11); dtp.Format = DateTimePickerFormat.Short; dtp.Cursor = Cursors.Hand;
            clip.Controls.Add(dtp); wrapper.Controls.Add(clip); return wrapper;
        }

        private RoundedPanel CreateCleanComboBox(ComboBox cmb, int x, int y, int width)
        {
            RoundedPanel wrapper = new RoundedPanel { Size = new Size(width, 40), Location = new Point(x, y), BackColor = Color.White, BorderColor = BorderColor, BorderRadius = 8 };
            cmb.FlatStyle = FlatStyle.Flat; cmb.DropDownStyle = ComboBoxStyle.DropDownList; cmb.Font = new Font("Segoe UI", 11); cmb.Width = width - 10; cmb.Location = new Point(5, 7);
            wrapper.Controls.Add(cmb); return wrapper;
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtFullName.Text))
            {
                MessageBox.Show("Please enter the student's full name.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            StudentData.FullName = txtFullName.Text;
            StudentData.DateOfBirth = dtpDOB.Value;
            StudentData.AssignedClass = cmbAssignedClass.SelectedItem?.ToString() ?? "";
            StudentData.ContactNumber = txtContact.Text;
            StudentData.Address = txtAddress.Text;

            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}