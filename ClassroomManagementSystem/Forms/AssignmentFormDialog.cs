using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ClassroomManagementSystem.Components;

namespace ClassroomManagementSystem.Forms
{
    public class AssignmentFormDialog : Form
    {
        private readonly Color PurpleViolet = Color.FromArgb(139, 92, 246);
        private readonly Color TextDark = Color.FromArgb(30, 41, 59);
        private readonly Color TextLight = Color.FromArgb(100, 116, 139);
        private readonly Color BorderColor = Color.FromArgb(226, 232, 240);
        private readonly Color BgColor = Color.White;

        public AssignmentRecord NewAssignment { get; private set; } = new AssignmentRecord();

        // NEW: Store the existing assignment if we are editing
        private AssignmentRecord? ExistingAssignment;

        private TextBox txtTitle = new TextBox();
        private ComboBox cmbType = new ComboBox();
        private ComboBox cmbSubmitType = new ComboBox();
        private TextBox txtTotalStudents = new TextBox();

        // UPDATED CONSTRUCTOR: Now accepts an assignment (defaults to null for creating new ones)
        public AssignmentFormDialog(AssignmentRecord? assignmentToEdit = null)
        {
            ExistingAssignment = assignmentToEdit;

            this.Size = new Size(500, 600);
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

            // NEW: If editing, fill the textboxes with the existing data
            PopulateEditData();
        }

        private void PopulateEditData()
        {
            if (ExistingAssignment != null)
            {
                txtTitle.Text = ExistingAssignment.Title;
                cmbType.SelectedItem = ExistingAssignment.Type;
                cmbSubmitType.SelectedItem = ExistingAssignment.SubmitType;
                txtTotalStudents.Text = ExistingAssignment.TotalStudents.ToString();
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
                int r = 20; Rectangle rect = new Rectangle(1, 1, this.Width - 3, this.Height - 3);
                path.AddArc(rect.X, rect.Y, r, r, 180, 90); path.AddArc(rect.Right - r, rect.Y, r, r, 270, 90);
                path.AddArc(rect.Right - r, rect.Bottom - r, r, r, 0, 90); path.AddArc(rect.X, rect.Bottom - r, r, r, 90, 90);
                path.CloseFigure();
                using (Pen pen = new Pen(BorderColor, 2)) { e.Graphics.DrawPath(pen, path); }
            }
        }

        private void InitializeLayout()
        {
            Label btnClose = new Label { Text = "✕", Font = new Font("Segoe UI", 14, FontStyle.Bold), ForeColor = Color.LightGray, Location = new Point(this.Width - 40, 30), Cursor = Cursors.Hand, AutoSize = true };
            btnClose.Click += (s, e) => this.Close();
            btnClose.MouseEnter += (s, e) => btnClose.ForeColor = Color.Red;
            btnClose.MouseLeave += (s, e) => btnClose.ForeColor = Color.LightGray;
            this.Controls.Add(btnClose);

            // Dynamically change the title based on Create vs Edit
            string formTitle = ExistingAssignment == null ? "Create Assignment" : "Edit Assignment";
            Label lblTitle = new Label { Text = formTitle, Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = TextDark, Location = new Point(40, 30), AutoSize = true };
            this.Controls.Add(lblTitle);

            Label lblSubTitle = new Label { Text = "Add or update task details.", Font = new Font("Segoe UI", 10), ForeColor = TextLight, Location = new Point(42, 65), AutoSize = true };
            this.Controls.Add(lblSubTitle);

            int y = 110;
            int colX = 40;
            int width = 420;
            int spacing = 80;

            this.Controls.Add(CreateLabel("Assignment Title", colX, y));
            this.Controls.Add(CreateRoundedTextBox(txtTitle, colX, y + 25, width));
            y += spacing;

            this.Controls.Add(CreateLabel("Category", colX, y));
            cmbType.Items.AddRange(new string[] { "Homework", "Quiz", "Exam", "Project" });
            cmbType.SelectedIndex = 0;
            this.Controls.Add(CreateCleanComboBox(cmbType, colX, y + 25, width));
            y += spacing;

            this.Controls.Add(CreateLabel("Submission Format", colX, y));
            cmbSubmitType.Items.AddRange(new string[] { "Submit by File", "Submit by Link" });
            cmbSubmitType.SelectedIndex = 0;
            this.Controls.Add(CreateCleanComboBox(cmbSubmitType, colX, y + 25, width));
            y += spacing;

            this.Controls.Add(CreateLabel("Expected Submissions", colX, y));
            txtTotalStudents.Text = "35";
            this.Controls.Add(CreateRoundedTextBox(txtTotalStudents, colX, y + 25, width));
            y += 90;

            Panel separator = new Panel { Size = new Size(this.Width, 1), BackColor = BorderColor, Location = new Point(0, y) };
            this.Controls.Add(separator);

            string btnText = ExistingAssignment == null ? "Create" : "Update";
            RoundedButton btnSave = new RoundedButton { Text = btnText, BackColor = PurpleViolet, ForeColor = Color.White, Size = new Size(120, 40), Location = new Point(this.Width - 160, y + 15), Font = new Font("Segoe UI", 10, FontStyle.Bold), BorderRadius = 8, Cursor = Cursors.Hand };
            btnSave.Click += BtnSave_Click;
            this.Controls.Add(btnSave);
        }

        private Label CreateLabel(string text, int x, int y) => new Label { Text = text, Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = TextLight, Location = new Point(x, y), AutoSize = true };

        private RoundedPanel CreateRoundedTextBox(TextBox txt, int x, int y, int width)
        {
            RoundedPanel wrapper = new RoundedPanel { Size = new Size(width, 40), Location = new Point(x, y), BackColor = Color.White, BorderColor = BorderColor, BorderRadius = 8 };
            txt.BorderStyle = BorderStyle.None; txt.Font = new Font("Segoe UI", 11); txt.Width = width - 20; txt.Location = new Point(10, 10);
            wrapper.Controls.Add(txt); return wrapper;
        }

        private RoundedPanel CreateCleanComboBox(ComboBox cmb, int x, int y, int width)
        {
            RoundedPanel wrapper = new RoundedPanel { Size = new Size(width, 40), Location = new Point(x, y), BackColor = Color.White, BorderColor = BorderColor, BorderRadius = 8 };
            cmb.FlatStyle = FlatStyle.Flat; cmb.DropDownStyle = ComboBoxStyle.DropDownList; cmb.Font = new Font("Segoe UI", 11); cmb.Width = width - 10; cmb.Location = new Point(5, 7);
            wrapper.Controls.Add(cmb); return wrapper;
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtTitle.Text)) return;

            // UPDATED: Save data to the correct object depending on Create vs Edit
            var target = ExistingAssignment ?? NewAssignment;

            target.Title = txtTitle.Text.Trim();
            target.Type = cmbType.SelectedItem?.ToString() ?? "Homework";
            target.SubmitType = cmbSubmitType.SelectedItem?.ToString() ?? "Submit by File";

            int.TryParse(txtTotalStudents.Text, out int total);
            target.TotalStudents = total;

            if (ExistingAssignment == null) target.Status = "Active";

            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}