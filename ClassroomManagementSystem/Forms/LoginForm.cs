using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MySql.Data.MySqlClient; // Required for database connection
using ClassroomManagementSystem.Components;
using ClassroomManagementSystem.Helpers; // Required for DatabaseHelper

namespace ClassroomManagementSystem.Forms
{
    public class LoginForm : Form
    {
        private readonly Color PrimaryBlue = Color.FromArgb(30, 144, 255);
        private readonly Color PurpleViolet = Color.FromArgb(139, 92, 246);
        private readonly Color TextDark = Color.FromArgb(30, 41, 59);
        private readonly Color TextLight = Color.FromArgb(100, 116, 139);
        private readonly Color BorderColor = Color.FromArgb(226, 232, 240);

        // Container Panels for swapping
        private Panel pnlLogin = new Panel();
        private Panel pnlRegister = new Panel();

        // Login Inputs (Updated to use Email)
        private TextBox txtLoginEmail = new TextBox();
        private TextBox txtLoginPass = new TextBox();

        // Register Inputs (Updated to include Name & Email)
        private TextBox txtRegName = new TextBox();
        private TextBox txtRegEmail = new TextBox();
        private TextBox txtRegPass = new TextBox();
        private TextBox txtRegConfirm = new TextBox();

        public LoginForm()
        {
            // Increased height slightly to 600 to perfectly fit the 4 register inputs
            this.Size = new Size(500, 600);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.None;
            this.BackColor = Color.White;

            // Smooth Rounded Corners for the whole form
            this.Load += (s, e) => {
                GraphicsPath path = new GraphicsPath();
                int r = 25;
                path.AddArc(0, 0, r, r, 180, 90);
                path.AddArc(this.Width - r, 0, r, r, 270, 90);
                path.AddArc(this.Width - r, this.Height - r, r, r, 0, 90);
                path.AddArc(0, this.Height - r, r, r, 90, 90);
                path.CloseFigure();
                this.Region = new Region(path);
            };

            InitializeLayout();
        }

        private void InitializeLayout()
        {
            // CLOSE BUTTON (Stays on top)
            Label btnClose = new Label { Text = "✕", Font = new Font("Segoe UI", 14, FontStyle.Bold), ForeColor = Color.LightGray, Location = new Point(this.Width - 40, 20), Cursor = Cursors.Hand, AutoSize = true };
            btnClose.Click += (s, e) => Application.Exit();
            btnClose.MouseEnter += (s, e) => btnClose.ForeColor = Color.Red;
            btnClose.MouseLeave += (s, e) => btnClose.ForeColor = Color.LightGray;
            this.Controls.Add(btnClose);

            // SETUP RIGHT PANELS (Now taking up the whole form)
            pnlLogin.Size = new Size(this.Width, this.Height);
            pnlLogin.Location = new Point(0, 0);
            pnlLogin.BackColor = Color.White;

            pnlRegister.Size = new Size(this.Width, this.Height);
            pnlRegister.Location = new Point(0, 0);
            pnlRegister.BackColor = Color.White;
            pnlRegister.Visible = false; // Hidden by default

            BuildLoginPanel();
            BuildRegisterPanel();

            this.Controls.Add(pnlLogin);
            this.Controls.Add(pnlRegister);
            btnClose.BringToFront();
        }

        private void BuildLoginPanel()
        {
            int startX = 75;
            int currentY = 110; // Pushed down slightly to center in the taller window

            pnlLogin.Controls.Add(new Label { Text = "Welcome Back 👋", Font = new Font("Segoe UI", 22, FontStyle.Bold), ForeColor = TextDark, Location = new Point(startX, currentY), AutoSize = true });
            currentY += 45;
            pnlLogin.Controls.Add(new Label { Text = "Please enter your credentials to access your account.", Font = new Font("Segoe UI", 10), ForeColor = TextLight, Location = new Point(startX + 4, currentY), AutoSize = true });
            currentY += 60;

            currentY = CreateInputField(pnlLogin, "Email Address", txtLoginEmail, startX, currentY, false);
            currentY = CreateInputField(pnlLogin, "Password", txtLoginPass, startX, currentY, true);
            currentY += 10;

            RoundedButton btnLogin = new RoundedButton { Text = "Sign In", BackColor = PrimaryBlue, ForeColor = Color.White, Font = new Font("Segoe UI", 12, FontStyle.Bold), Size = new Size(350, 50), Location = new Point(startX, currentY), BorderRadius = 12, Cursor = Cursors.Hand };
            btnLogin.Click += BtnLogin_Click;
            pnlLogin.Controls.Add(btnLogin);
            currentY += 70;

            // Toggle to Register
            Label lblSwitch = new Label { Text = "Don't have an account? Register here", Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = PrimaryBlue, Location = new Point(startX + 50, currentY), AutoSize = true, Cursor = Cursors.Hand };
            lblSwitch.Click += (s, e) => { pnlLogin.Visible = false; pnlRegister.Visible = true; };
            pnlLogin.Controls.Add(lblSwitch);
        }

        private void BuildRegisterPanel()
        {
            int startX = 75; // Perfectly centered
            int currentY = 40; // Starts a bit higher to fit 4 fields

            pnlRegister.Controls.Add(new Label { Text = "Create Account 🚀", Font = new Font("Segoe UI", 22, FontStyle.Bold), ForeColor = TextDark, Location = new Point(startX, currentY), AutoSize = true });
            currentY += 45;
            pnlRegister.Controls.Add(new Label { Text = "Set up your profile to manage your classroom.", Font = new Font("Segoe UI", 10), ForeColor = TextLight, Location = new Point(startX + 4, currentY), AutoSize = true });
            currentY += 45;

            // 4 Inputs 
            currentY = CreateInputField(pnlRegister, "Full Name", txtRegName, startX, currentY, false);
            currentY = CreateInputField(pnlRegister, "Email Address", txtRegEmail, startX, currentY, false);
            currentY = CreateInputField(pnlRegister, "Create Password", txtRegPass, startX, currentY, true);
            currentY = CreateInputField(pnlRegister, "Confirm Password", txtRegConfirm, startX, currentY, true);
            currentY += 5;

            RoundedButton btnRegister = new RoundedButton { Text = "Sign Up", BackColor = PurpleViolet, ForeColor = Color.White, Font = new Font("Segoe UI", 12, FontStyle.Bold), Size = new Size(350, 50), Location = new Point(startX, currentY), BorderRadius = 12, Cursor = Cursors.Hand };
            btnRegister.Click += BtnRegister_Click;
            pnlRegister.Controls.Add(btnRegister);
            currentY += 65;

            // Toggle to Login
            Label lblSwitch = new Label { Text = "Already have an account? Sign In", Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = PurpleViolet, Location = new Point(startX + 65, currentY), AutoSize = true, Cursor = Cursors.Hand };
            lblSwitch.Click += (s, e) => { pnlRegister.Visible = false; pnlLogin.Visible = true; };
            pnlRegister.Controls.Add(lblSwitch);
        }

        // --- HELPER METHOD TO BUILD SLEEK INPUTS QUICKLY ---
        // (KEPT EXACTLY AS YOU REQUESTED WITH THE LABEL TOGGLE)
        private int CreateInputField(Panel parent, string labelText, TextBox txt, int x, int y, bool isPassword)
        {
            parent.Controls.Add(new Label { Text = labelText, Font = new Font("Segoe UI", 9, FontStyle.Bold), ForeColor = TextLight, Location = new Point(x, y), AutoSize = true });
            y += 25;
            RoundedPanel pnlWrapper = new RoundedPanel { Size = new Size(350, 45), Location = new Point(x, y), BackColor = Color.White, BorderColor = BorderColor, BorderRadius = 10 };

            txt.BorderStyle = BorderStyle.None;
            txt.Font = new Font("Segoe UI", 12);
            txt.Width = isPassword ? 280 : 320;
            txt.Location = new Point(15, 12);
            txt.ForeColor = TextDark;
            txt.UseSystemPasswordChar = isPassword;

            pnlWrapper.Controls.Add(txt);

            // SHOW/HIDE PASSWORD TOGGLE
            if (isPassword)
            {
                Label lblToggle = new Label
                {
                    Text = "Show",
                    Font = new Font("Segoe UI", 9, FontStyle.Bold),
                    ForeColor = PrimaryBlue,
                    Location = new Point(300, 14),
                    AutoSize = true,
                    Cursor = Cursors.Hand
                };

                lblToggle.Click += (s, e) =>
                {
                    if (txt.UseSystemPasswordChar)
                    {
                        txt.UseSystemPasswordChar = false;
                        lblToggle.Text = "Hide";
                        lblToggle.ForeColor = TextLight; // Dim the color when exposed
                    }
                    else
                    {
                        txt.UseSystemPasswordChar = true;
                        lblToggle.Text = "Show";
                        lblToggle.ForeColor = PrimaryBlue; // Highlight blue when hidden
                    }
                };

                pnlWrapper.Controls.Add(lblToggle);
                lblToggle.BringToFront();
            }

            parent.Controls.Add(pnlWrapper);

            // Clean hover effects
            txt.Enter += (s, e) => pnlWrapper.BorderColor = PrimaryBlue;
            txt.Leave += (s, e) => pnlWrapper.BorderColor = BorderColor;

            return y + 65; // Return the next Y position
        }

        // ==========================================
        // DATABASE AUTHENTICATION
        // ==========================================

        private void BtnLogin_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtLoginEmail.Text) || string.IsNullOrWhiteSpace(txtLoginPass.Text))
            {
                MessageBox.Show("Please enter both email and password.", "Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    // Grab FullName so we can pass it to the MainForm
                    string query = "SELECT FullName, Role FROM Users WHERE Email = @email AND Password = @password";
                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@email", txtLoginEmail.Text.Trim());
                        cmd.Parameters.AddWithValue("@password", txtLoginPass.Text);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string fullName = reader.GetString("FullName");
                                string role = reader.IsDBNull(reader.GetOrdinal("Role")) ? "Administrator" : reader.GetString("Role");

                                this.Hide();
                                // PASS THE FULL NAME TO MAINFORM HERE
                                MainForm mainForm = new MainForm(fullName, role);
                                mainForm.Closed += (s, args) => this.Close();
                                mainForm.Show();
                            }
                            else
                            {
                                MessageBox.Show("Invalid email or password.", "Login Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Database Error: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnRegister_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtRegName.Text) || string.IsNullOrWhiteSpace(txtRegEmail.Text) || string.IsNullOrWhiteSpace(txtRegPass.Text))
            {
                MessageBox.Show("Please fill out all fields.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (txtRegPass.Text != txtRegConfirm.Text)
            {
                MessageBox.Show("Passwords do not match!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();

                    // 1. Check if email already exists
                    string checkQuery = "SELECT COUNT(*) FROM Users WHERE Email = @email";
                    using (var checkCmd = new MySqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@email", txtRegEmail.Text.Trim());
                        int count = Convert.ToInt32(checkCmd.ExecuteScalar());

                        if (count > 0)
                        {
                            MessageBox.Show("That email is already registered. Please sign in.", "Email Taken", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                    }

                    // 2. Insert new user into the database
                    string insertQuery = "INSERT INTO Users (FullName, Email, Password) VALUES (@name, @email, @password)";
                    using (var insertCmd = new MySqlCommand(insertQuery, conn))
                    {
                        insertCmd.Parameters.AddWithValue("@name", txtRegName.Text.Trim());
                        insertCmd.Parameters.AddWithValue("@email", txtRegEmail.Text.Trim());
                        insertCmd.Parameters.AddWithValue("@password", txtRegPass.Text);
                        insertCmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Account created successfully! You can now log in.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                // Clear inputs and auto-swap back to login screen
                txtLoginEmail.Text = txtRegEmail.Text; // Pre-fill email for convenience
                txtRegName.Clear(); txtRegEmail.Clear(); txtRegPass.Clear(); txtRegConfirm.Clear();

                pnlRegister.Visible = false;
                pnlLogin.Visible = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Database Error: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}