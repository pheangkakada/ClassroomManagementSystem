using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using MySql.Data.MySqlClient;
using ClassroomManagementSystem.Components;
using ClassroomManagementSystem.Helpers;

namespace ClassroomManagementSystem.Forms
{
    public class ImportSheetDialog : Form
    {
        private readonly Color PrimaryBlue = Color.FromArgb(30, 144, 255);
        private readonly Color EmeraldGreen = Color.FromArgb(16, 185, 129);
        private readonly Color TextDark = Color.FromArgb(30, 41, 59);
        private readonly Color BorderColor = Color.FromArgb(226, 232, 240);

        private TextBox txtUrl = new TextBox();
        private Label lblStatus = new Label();
        private RoundedButton btnImport = new RoundedButton();

        public ImportSheetDialog()
        {
            this.Size = new Size(500, 320);
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.White;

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
            Label lblTitle = new Label { Text = "Import from Google Sheets", Font = new Font("Segoe UI", 16, FontStyle.Bold), ForeColor = TextDark, Location = new Point(30, 30), AutoSize = true };
            this.Controls.Add(lblTitle);

            Label btnClose = new Label { Text = "✕", Font = new Font("Segoe UI", 14, FontStyle.Bold), ForeColor = Color.LightGray, Location = new Point(this.Width - 40, 30), Cursor = Cursors.Hand, AutoSize = true };
            btnClose.Click += (s, e) => this.Close();
            this.Controls.Add(btnClose);

            Label lblSubTitle = new Label { Text = "Paste your Google Sheet link below.\nMake sure Column G contains image URLs (optional).", Font = new Font("Segoe UI", 9), ForeColor = Color.Gray, Location = new Point(32, 65), AutoSize = true };
            this.Controls.Add(lblSubTitle);

            RoundedPanel urlWrapper = new RoundedPanel { Size = new Size(this.Width - 60, 45), Location = new Point(30, 115), BackColor = Color.White, BorderColor = BorderColor, BorderRadius = 8, Cursor = Cursors.IBeam };
            txtUrl.BorderStyle = BorderStyle.None; txtUrl.Font = new Font("Segoe UI", 11); txtUrl.Width = urlWrapper.Width - 20; txtUrl.Location = new Point(10, 12);
            urlWrapper.Controls.Add(txtUrl);
            this.Controls.Add(urlWrapper);

            lblStatus.Text = ""; lblStatus.Font = new Font("Segoe UI", 9, FontStyle.Italic); lblStatus.ForeColor = PrimaryBlue; lblStatus.Location = new Point(30, 170); lblStatus.AutoSize = true;
            this.Controls.Add(lblStatus);

            RoundedButton btnCancel = new RoundedButton { Text = "Cancel", BackColor = Color.White, ForeColor = Color.Gray, BorderColor = BorderColor, Size = new Size(100, 40), Location = new Point(this.Width - 300, 240), Font = new Font("Segoe UI", 10, FontStyle.Bold), BorderRadius = 8, Cursor = Cursors.Hand };
            btnCancel.Click += (s, e) => this.Close();
            this.Controls.Add(btnCancel);

            btnImport = new RoundedButton { Text = "Download & Import", BackColor = EmeraldGreen, ForeColor = Color.White, Size = new Size(170, 40), Location = new Point(this.Width - 200, 240), Font = new Font("Segoe UI", 10, FontStyle.Bold), BorderRadius = 8, Cursor = Cursors.Hand };
            btnImport.Click += async (s, e) => await PerformImportAsync();
            this.Controls.Add(btnImport);
        }

        private async Task PerformImportAsync()
        {
            string url = txtUrl.Text.Trim();
            if (string.IsNullOrEmpty(url)) return;

            Match match = Regex.Match(url, @"/d/([a-zA-Z0-9-_]+)");
            if (!match.Success)
            {
                MessageBox.Show("Invalid Google Sheets URL.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string sheetId = match.Groups[1].Value;
            string exportUrl = $"https://docs.google.com/spreadsheets/d/{sheetId}/export?format=csv";

            try
            {
                btnImport.Enabled = false;
                lblStatus.Text = "Downloading sheet data...";

                using (HttpClient client = new HttpClient())
                {
                    string csvData = await client.GetStringAsync(exportUrl);

                    // We moved this to an Async method so it doesn't freeze the app while downloading images
                    int importedCount = await ProcessAndSaveCSVAsync(csvData, client);

                    MessageBox.Show($"Successfully imported {importedCount} students!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to import. Error: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                lblStatus.Text = "Import failed.";
                btnImport.Enabled = true;
            }
        }

        // UPGRADED: Now an Async Task that downloads images on the fly!
        private async Task<int> ProcessAndSaveCSVAsync(string csvData, HttpClient webClient)
        {
            var lines = csvData.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            int count = 0;

            using (var conn = DatabaseHelper.GetConnection())
            {
                await conn.OpenAsync();
                using (var transaction = await conn.BeginTransactionAsync())
                {
                    // Added ProfilePicture to the INSERT query
                    string query = @"INSERT INTO Students (FullName, Gender, DateOfBirth, AssignedClass, ContactNumber, Address, ProfilePicture, IsActive) 
                                     VALUES (@name, @gender, @dob, @class, @contact, @address, @profilePic, 1)";

                    using (var cmd = new MySqlCommand(query, conn, (MySqlTransaction)transaction))
                    {
                        cmd.Parameters.Add("@name", MySqlDbType.VarChar);
                        cmd.Parameters.Add("@gender", MySqlDbType.VarChar);
                        cmd.Parameters.Add("@dob", MySqlDbType.Date);
                        cmd.Parameters.Add("@class", MySqlDbType.VarChar);
                        cmd.Parameters.Add("@contact", MySqlDbType.VarChar);
                        cmd.Parameters.Add("@address", MySqlDbType.Text);
                        cmd.Parameters.Add("@profilePic", MySqlDbType.LongBlob);

                        for (int i = 1; i < lines.Length; i++) // Skip Header
                        {
                            var cols = lines[i].Split(',');
                            if (cols.Length >= 6)
                            {
                                lblStatus.Text = $"Saving Student {i} of {lines.Length - 1}...";

                                cmd.Parameters["@name"].Value = cols[0].Trim();
                                cmd.Parameters["@gender"].Value = cols[1].Trim();

                                if (DateTime.TryParse(cols[2].Trim(), out DateTime dob))
                                    cmd.Parameters["@dob"].Value = dob;
                                else
                                    cmd.Parameters["@dob"].Value = new DateTime(2000, 1, 1);

                                cmd.Parameters["@class"].Value = cols[3].Trim();
                                cmd.Parameters["@contact"].Value = cols[4].Trim();
                                cmd.Parameters["@address"].Value = cols[5].Trim();

                                // --- NEW: ATTEMPT TO DOWNLOAD IMAGE ---
                                byte[]? imageBytes = null;
                                if (cols.Length >= 7 && !string.IsNullOrWhiteSpace(cols[6]))
                                {
                                    string imageUrl = cols[6].Trim();
                                    try
                                    {
                                        lblStatus.Text = $"Downloading photo for {cols[0].Trim()}...";
                                        imageBytes = await webClient.GetByteArrayAsync(imageUrl);
                                    }
                                    catch
                                    {
                                        // If the image link is broken, ignore it and save without a photo
                                    }
                                }

                                if (imageBytes != null)
                                    cmd.Parameters["@profilePic"].Value = imageBytes;
                                else
                                    cmd.Parameters["@profilePic"].Value = DBNull.Value;

                                await cmd.ExecuteNonQueryAsync();
                                count++;
                            }
                        }
                    }
                    await transaction.CommitAsync();
                }
            }
            return count;
        }
    }
}