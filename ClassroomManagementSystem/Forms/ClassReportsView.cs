using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Linq;
using System.Windows.Forms;
using MySql.Data.MySqlClient;
using ClassroomManagementSystem.Components;
using ClassroomManagementSystem.Helpers;

namespace ClassroomManagementSystem.Forms
{
    public class ReportRecord
    {
        public string StudentName { get; set; } = string.Empty;
        public string Gender { get; set; } = string.Empty;
        public int TotalDays { get; set; }
        public int PresentDays { get; set; }
        public int AbsentDays { get; set; }
        public int PermissionDays { get; set; }
    }

    public class ClassReportsView : UserControl
    {
        private readonly Color PrimaryBlue = Color.FromArgb(30, 144, 255);
        private readonly Color TextColor = Color.FromArgb(30, 41, 59);
        private readonly Color SubTextColor = Color.FromArgb(100, 116, 139);
        private readonly Color BorderColor = Color.FromArgb(226, 232, 240);
        private readonly Color BgColor = Color.FromArgb(248, 250, 252);
        private readonly Color RowHoverColor = Color.FromArgb(241, 245, 249);

        private readonly Color EmeraldGreen = Color.FromArgb(16, 185, 129);
        private readonly Color DangerRed = Color.FromArgb(239, 68, 68);
        private readonly Color AmberOrange = Color.FromArgb(245, 158, 11);

        public string ClassName { get; private set; }
        public event EventHandler? BackRequested;

        private List<ReportRecord> reportData = new List<ReportRecord>();
        private FlowLayoutPanel rowsContainer = new FlowLayoutPanel();

        private Label lblTotalClassDays = new Label();

        private int totalClassDays = 0;

        public ClassReportsView(string className)
        {
            this.ClassName = className;
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.White;
            this.Size = new Size(1000, 800);

            LoadReportDataFromDatabase();
            InitializeLayout();
            RefreshStats();

            this.SizeChanged += (s, e) => {
                if (rowsContainer != null)
                {
                    foreach (Control row in rowsContainer.Controls) row.Width = rowsContainer.Width - 25;
                }
            };
        }

        private void LoadReportDataFromDatabase()
        {
            reportData.Clear();
            totalClassDays = 0;

            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();

                    string daysQuery = "SELECT COUNT(DISTINCT AttendanceDate) FROM AttendanceLogs WHERE ClassName = @className";
                    using (var cmdDays = new MySqlCommand(daysQuery, conn))
                    {
                        cmdDays.Parameters.AddWithValue("@className", this.ClassName);
                        totalClassDays = Convert.ToInt32(cmdDays.ExecuteScalar());
                    }

                    string query = @"
                        SELECT 
                            s.FullName, 
                            s.Gender,
                            COUNT(a.Id) as TotalDays,
                            SUM(CASE WHEN a.Status = 'Present' THEN 1 ELSE 0 END) as PresentDays,
                            SUM(CASE WHEN a.Status = 'Absent' THEN 1 ELSE 0 END) as AbsentDays,
                            SUM(CASE WHEN a.Status = 'Permission' THEN 1 ELSE 0 END) as PermissionDays
                        FROM Students s
                        LEFT JOIN AttendanceLogs a ON s.Id = a.StudentId AND a.ClassName = @className
                        WHERE s.AssignedClass = @className AND s.IsActive = 1
                        GROUP BY s.Id, s.FullName, s.Gender
                        ORDER BY s.FullName ASC";

                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@className", this.ClassName);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                reportData.Add(new ReportRecord
                                {
                                    StudentName = reader.GetString("FullName"),
                                    Gender = reader.GetString("Gender"),
                                    TotalDays = reader.IsDBNull(reader.GetOrdinal("TotalDays")) ? 0 : Convert.ToInt32(reader["TotalDays"]),
                                    PresentDays = reader.IsDBNull(reader.GetOrdinal("PresentDays")) ? 0 : Convert.ToInt32(reader["PresentDays"]),
                                    AbsentDays = reader.IsDBNull(reader.GetOrdinal("AbsentDays")) ? 0 : Convert.ToInt32(reader["AbsentDays"]),
                                    PermissionDays = reader.IsDBNull(reader.GetOrdinal("PermissionDays")) ? 0 : Convert.ToInt32(reader["PermissionDays"])
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading report: " + ex.Message);
            }
        }

        private void InitializeLayout()
        {
            Label lblBack = new Label { Text = "← Back to Class Details", Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = SubTextColor, Location = new Point(40, 25), Cursor = Cursors.Hand, AutoSize = true };
            lblBack.Click += (s, e) => BackRequested?.Invoke(this, EventArgs.Empty);
            lblBack.MouseEnter += (s, e) => lblBack.ForeColor = AmberOrange;
            lblBack.MouseLeave += (s, e) => lblBack.ForeColor = SubTextColor;
            this.Controls.Add(lblBack);

            this.Controls.Add(new Label { Text = "Class Report: " + ClassName, Font = new Font("Segoe UI", 24, FontStyle.Bold), ForeColor = TextColor, Location = new Point(36, 60), AutoSize = true });

            RoundedButton btnExport = new RoundedButton
            {
                Text = "🖨 Print / Export PDF",
                BackColor = TextColor,
                ForeColor = Color.White,
                Size = new Size(180, 45),
                Location = new Point(this.Width - 220, 65),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                BorderRadius = 12,
                Cursor = Cursors.Hand
            };
            btnExport.Click += BtnExport_Click;
            this.Controls.Add(btnExport);

            lblTotalClassDays = AddStatCard("Total Class Days", 40, 125, EmeraldGreen);

            Panel header = new Panel { Location = new Point(40, 215), Size = new Size(this.Width - 80, 40), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, BackColor = BgColor };

            // ADDED PERMISSION and adjusted column widths to fit beautifully
            string[] cols = { "STUDENT NAME", "GENDER", "TOTAL DAYS", "PRESENT", "ABSENT", "PERMISSION" };
            int[] widths = { 260, 120, 120, 120, 120, 120 };
            int x = 20;

            for (int i = 0; i < cols.Length; i++)
            {
                header.Controls.Add(new Label { Text = cols[i], Font = new Font("Segoe UI", 8, FontStyle.Bold), ForeColor = SubTextColor, Location = new Point(x, 12), AutoSize = true });
                x += widths[i];
            }
            this.Controls.Add(header);

            rowsContainer.Location = new Point(40, 260);
            rowsContainer.Size = new Size(this.Width - 80, this.Height - 290);
            rowsContainer.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            rowsContainer.AutoScroll = true;
            rowsContainer.FlowDirection = FlowDirection.TopDown;
            rowsContainer.WrapContents = false;
            this.Controls.Add(rowsContainer);

            if (reportData.Count == 0)
            {
                rowsContainer.Controls.Add(new Label { Text = "No data available for this class yet.", Font = new Font("Segoe UI", 11), ForeColor = Color.Gray, AutoSize = true, Margin = new Padding(20) });
            }
            else
            {
                foreach (var record in reportData)
                {
                    rowsContainer.Controls.Add(CreateRow(record));
                }
            }
        }

        private RoundedPanel CreateRow(ReportRecord record)
        {
            RoundedPanel row = new RoundedPanel
            {
                Size = new Size(rowsContainer.Width - 25, 60),
                BackColor = Color.White,
                BorderColor = BorderColor,
                BorderRadius = 10,
                Margin = new Padding(0, 0, 0, 10)
            };

            int x = 20;

            row.Controls.Add(new Label { Text = record.StudentName, Font = new Font("Segoe UI", 11, FontStyle.Bold), ForeColor = TextColor, Location = new Point(x, 18), AutoSize = true });
            x += 260;

            row.Controls.Add(new Label { Text = record.Gender, Font = new Font("Segoe UI", 10), ForeColor = SubTextColor, Location = new Point(x, 20), AutoSize = true });
            x += 120;

            row.Controls.Add(new Label { Text = record.TotalDays.ToString(), Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = TextColor, Location = new Point(x, 20), AutoSize = true });
            x += 120;

            row.Controls.Add(new Label { Text = record.PresentDays.ToString(), Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = EmeraldGreen, Location = new Point(x, 20), AutoSize = true });
            x += 120;

            row.Controls.Add(new Label { Text = record.AbsentDays.ToString(), Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = DangerRed, Location = new Point(x, 20), AutoSize = true });
            x += 120;

            // ADDED PERMISSION LABEL
            row.Controls.Add(new Label { Text = record.PermissionDays.ToString(), Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = AmberOrange, Location = new Point(x, 20), AutoSize = true });

            row.MouseEnter += (s, e) => row.BackColor = RowHoverColor;
            row.MouseLeave += (s, e) => row.BackColor = Color.White;
            foreach (Control c in row.Controls) { c.MouseEnter += (s, e) => row.BackColor = RowHoverColor; c.MouseLeave += (s, e) => row.BackColor = Color.White; }

            return row;
        }

        private Label AddStatCard(string title, int x, int y, Color accentColor)
        {
            RoundedPanel card = new RoundedPanel { Size = new Size(150, 70), Location = new Point(x, y), BorderColor = BorderColor, BorderRadius = 12 };
            card.Controls.Add(new Label { Text = title, Font = new Font("Segoe UI", 8, FontStyle.Bold), ForeColor = accentColor, Location = new Point(15, 12), AutoSize = true });
            Label valLabel = new Label { Text = "0", Font = new Font("Segoe UI", 16, FontStyle.Bold), ForeColor = TextColor, Location = new Point(15, 32), AutoSize = true };
            card.Controls.Add(valLabel);
            this.Controls.Add(card);
            return valLabel;
        }

        private void RefreshStats()
        {
            lblTotalClassDays.Text = totalClassDays.ToString();
        }

        private void BtnExport_Click(object? sender, EventArgs e)
        {
            PrintDialog printDialog = new PrintDialog();
            PrintDocument printDocument = new PrintDocument();

            printDocument.PrintPage += (s, ev) =>
            {
                int yPos = 50;
                ev.Graphics.DrawString($"Class Report: {ClassName}", new Font("Segoe UI", 20, FontStyle.Bold), Brushes.Black, 50, yPos);
                yPos += 50;

                ev.Graphics.DrawString($"Total Class Days: {lblTotalClassDays.Text}", new Font("Segoe UI", 12), Brushes.Gray, 50, yPos);
                yPos += 50;

                // ADDED PERMISSION TO PRINT HEADER
                ev.Graphics.DrawString("Name\t\tTotal\tPresent\tAbsent\tPermission", new Font("Segoe UI", 12, FontStyle.Bold), Brushes.Black, 50, yPos);
                yPos += 30;

                foreach (var record in reportData)
                {
                    // ADDED PERMISSION DATA TO PRINT ROW
                    ev.Graphics.DrawString($"{record.StudentName}\t\t{record.TotalDays}\t{record.PresentDays}\t{record.AbsentDays}\t{record.PermissionDays}",
                        new Font("Segoe UI", 10), Brushes.Black, 50, yPos);
                    yPos += 25;
                }
            };

            printDialog.Document = printDocument;
            if (printDialog.ShowDialog() == DialogResult.OK)
            {
                printDocument.Print();
            }
        }
    }
}