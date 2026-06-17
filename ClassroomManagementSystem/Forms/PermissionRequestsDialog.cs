using System;
using System.Drawing;
using System.Windows.Forms;
using MySql.Data.MySqlClient;
using ClassroomManagementSystem.Helpers;

namespace ClassroomManagementSystem.Forms
{
    public class PermissionRequestsDialog : Form
    {
        private string className;
        private DateTime requestDate;
        private FlowLayoutPanel rowsContainer = new FlowLayoutPanel();

        public PermissionRequestsDialog(string className, DateTime date)
        {
            this.className = className;
            this.requestDate = date;

            this.Size = new Size(650, 500); // Made slightly wider to fit the Proof button
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.White;
            this.Text = $"Permission Requests for {date.ToString("MMM dd")}";

            InitializeLayout();
            LoadPendingRequests();
        }

        private void InitializeLayout()
        {
            this.Controls.Add(new Label { Text = "Pending Requests", Font = new Font("Segoe UI", 16, FontStyle.Bold), Location = new Point(20, 20), AutoSize = true });

            Panel header = new Panel { Location = new Point(20, 60), Size = new Size(590, 30), BackColor = Color.FromArgb(248, 250, 252) };
            header.Controls.Add(new Label { Text = "NO.", Font = new Font("Segoe UI", 8, FontStyle.Bold), ForeColor = Color.Gray, Location = new Point(10, 8), AutoSize = true });
            header.Controls.Add(new Label { Text = "STUDENT NAME", Font = new Font("Segoe UI", 8, FontStyle.Bold), ForeColor = Color.Gray, Location = new Point(60, 8), AutoSize = true });
            header.Controls.Add(new Label { Text = "REASON", Font = new Font("Segoe UI", 8, FontStyle.Bold), ForeColor = Color.Gray, Location = new Point(200, 8), AutoSize = true });
            header.Controls.Add(new Label { Text = "ACTIONS", Font = new Font("Segoe UI", 8, FontStyle.Bold), ForeColor = Color.Gray, Location = new Point(440, 8), AutoSize = true });
            this.Controls.Add(header);

            rowsContainer.Location = new Point(20, 95);
            rowsContainer.Size = new Size(600, 350);
            rowsContainer.AutoScroll = true;
            this.Controls.Add(rowsContainer);
        }

        private void LoadPendingRequests()
        {
            rowsContainer.Controls.Clear();
            int index = 1;

            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    // NEW: Fetching ProofImage
                    string query = @"SELECT p.Id, p.StudentId, s.FullName, p.Reason, p.ProofImage 
                                     FROM PermissionRequests p
                                     JOIN Students s ON p.StudentId = s.Id
                                     WHERE p.ClassName = @class AND p.RequestDate = @date AND p.Status = 'Pending'";

                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@class", className);
                        cmd.Parameters.AddWithValue("@date", requestDate.ToString("yyyy-MM-dd"));

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                int reqId = reader.GetInt32("Id");
                                int stuId = reader.GetInt32("StudentId");
                                string name = reader.GetString("FullName");
                                string reason = reader.GetString("Reason");

                                byte[]? imageBytes = null;
                                if (!reader.IsDBNull(reader.GetOrdinal("ProofImage")))
                                {
                                    imageBytes = (byte[])reader["ProofImage"];
                                }

                                rowsContainer.Controls.Add(CreateRow(index, reqId, stuId, name, reason, imageBytes));
                                index++;
                            }
                        }
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Error loading requests: " + ex.Message); }

            if (index == 1)
            {
                rowsContainer.Controls.Add(new Label { Text = "No pending requests for this date.", ForeColor = Color.Gray, AutoSize = true, Margin = new Padding(10) });
            }
        }

        private Panel CreateRow(int index, int reqId, int studentId, string name, string reason, byte[]? imageBytes)
        {
            Panel row = new Panel { Size = new Size(570, 50), BorderStyle = BorderStyle.FixedSingle };

            row.Controls.Add(new Label { Text = index.ToString("D2"), Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = Color.Gray, Location = new Point(10, 15), AutoSize = true });

            Label lblName = new Label { Text = name, Font = new Font("Segoe UI", 10, FontStyle.Bold), Location = new Point(60, 15), AutoSize = true };
            if (lblName.Width > 130) lblName.Text = lblName.Text.Substring(0, 12) + "..."; // prevent overlap
            row.Controls.Add(lblName);

            Label lblReason = new Label { Text = reason.Length > 15 ? reason.Substring(0, 15) + "..." : reason, Font = new Font("Segoe UI", 9), ForeColor = Color.Gray, Location = new Point(200, 15), AutoSize = true };
            new ToolTip().SetToolTip(lblReason, reason);
            row.Controls.Add(lblReason);

            // --- NEW: DRAW THE PROOF BUTTON IF IMAGE EXISTS ---
            if (imageBytes != null && imageBytes.Length > 0)
            {
                Button btnProof = new Button { Text = "📷 Proof", BackColor = Color.FromArgb(239, 246, 255), ForeColor = Color.FromArgb(30, 144, 255), Size = new Size(70, 30), Location = new Point(315, 10), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Font = new Font("Segoe UI", 8, FontStyle.Bold) };
                btnProof.FlatAppearance.BorderColor = Color.FromArgb(219, 234, 254);
                btnProof.Click += (s, e) => ShowImageDialog(imageBytes, name);
                row.Controls.Add(btnProof);
            }

            Button btnApprove = new Button { Text = "✔", BackColor = Color.FromArgb(34, 197, 94), ForeColor = Color.White, Size = new Size(40, 30), Location = new Point(410, 10), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            btnApprove.FlatAppearance.BorderSize = 0;
            new ToolTip().SetToolTip(btnApprove, "Approve");
            btnApprove.Click += (s, e) => HandleRequest(reqId, studentId, "Approved");

            Button btnReject = new Button { Text = "✖", BackColor = Color.FromArgb(239, 68, 68), ForeColor = Color.White, Size = new Size(40, 30), Location = new Point(460, 10), FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            btnReject.FlatAppearance.BorderSize = 0;
            new ToolTip().SetToolTip(btnReject, "Reject");
            btnReject.Click += (s, e) => HandleRequest(reqId, studentId, "Rejected");

            row.Controls.Add(btnApprove);
            row.Controls.Add(btnReject);

            return row;
        }

        // --- NEW: POPUP VIEWER FOR THE IMAGE ---
        private void ShowImageDialog(byte[] imgBytes, string studentName)
        {
            Form viewer = new Form
            {
                Size = new Size(600, 700),
                StartPosition = FormStartPosition.CenterParent,
                Text = $"Proof Document - {studentName}",
                BackColor = Color.White,
                ShowIcon = false
            };

            PictureBox pb = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(248, 250, 252)
            };

            using (var ms = new System.IO.MemoryStream(imgBytes))
            {
                pb.Image = Image.FromStream(ms);
            }

            viewer.Controls.Add(pb);
            viewer.ShowDialog();
        }

        private void HandleRequest(int reqId, int studentId, string status)
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    using (var cmdReq = new MySqlCommand("UPDATE PermissionRequests SET Status = @status WHERE Id = @id", conn))
                    {
                        cmdReq.Parameters.AddWithValue("@status", status);
                        cmdReq.Parameters.AddWithValue("@id", reqId);
                        cmdReq.ExecuteNonQuery();
                    }
                }
                this.DialogResult = DialogResult.OK;
                LoadPendingRequests();
            }
            catch (Exception ex) { MessageBox.Show("Error updating request: " + ex.Message); }
        }
    }
}