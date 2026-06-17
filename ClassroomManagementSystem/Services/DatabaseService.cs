using System;
using System.Collections.Generic;
using MySql.Data.MySqlClient;
using ClassroomManagementSystem.Forms;
using ClassroomManagementSystem.Helpers;

namespace ClassroomManagementSystem.Services
{
    // 1. Model placed outside so all Forms can access it
    public class AssignmentSubmission
    {
        public int Id { get; set; }
        public int AssignmentId { get; set; }
        public string GroupNumber { get; set; } = string.Empty;

        // NEW: Topic Property added to the model
        public string Topic { get; set; } = string.Empty;

        public string TeamMembers { get; set; } = string.Empty;
        public string SubmissionData { get; set; } = string.Empty;
        public string Status { get; set; } = "Submitted";
    }

    public class DatabaseService
    {
        // ==========================================
        // TEACHER DASHBOARD: ASSIGNMENT MANAGEMENT
        // ==========================================

        public List<AssignmentRecord> GetAssignmentsByClass(string className)
        {
            var list = new List<AssignmentRecord>();
            using (var conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                string query = "SELECT * FROM Assignments WHERE ClassName = @ClassName ORDER BY Id DESC";
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@ClassName", className);
                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new AssignmentRecord
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                ClassName = reader["ClassName"].ToString()!,
                                Title = reader["Title"].ToString()!,
                                Type = reader["Type"].ToString()!,
                                SubmitType = reader["SubmitType"].ToString()!,
                                SubmittedCount = Convert.ToInt32(reader["SubmittedCount"]),
                                TotalStudents = Convert.ToInt32(reader["TotalStudents"]),
                                Status = reader["Status"].ToString()!
                            });
                        }
                    }
                }
            }
            return list;
        }

        public void AddAssignment(AssignmentRecord assignment, string className)
        {
            using (var conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                string query = @"INSERT INTO Assignments (ClassName, Title, Type, SubmitType, SubmittedCount, TotalStudents, Status) 
                                 VALUES (@ClassName, @Title, @Type, @SubmitType, @SubmittedCount, @TotalStudents, @Status)";
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@ClassName", className);
                    cmd.Parameters.AddWithValue("@Title", assignment.Title);
                    cmd.Parameters.AddWithValue("@Type", assignment.Type);
                    cmd.Parameters.AddWithValue("@SubmitType", assignment.SubmitType);
                    cmd.Parameters.AddWithValue("@SubmittedCount", assignment.SubmittedCount);
                    cmd.Parameters.AddWithValue("@TotalStudents", assignment.TotalStudents);
                    cmd.Parameters.AddWithValue("@Status", assignment.Status);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void UpdateAssignment(AssignmentRecord assignment)
        {
            using (var conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                string query = @"UPDATE Assignments SET Title=@Title, Type=@Type, SubmitType=@SubmitType, 
                                 SubmittedCount=@SubmittedCount, TotalStudents=@TotalStudents, Status=@Status 
                                 WHERE Id=@Id";
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", assignment.Id);
                    cmd.Parameters.AddWithValue("@Title", assignment.Title);
                    cmd.Parameters.AddWithValue("@Type", assignment.Type);
                    cmd.Parameters.AddWithValue("@SubmitType", assignment.SubmitType);
                    cmd.Parameters.AddWithValue("@SubmittedCount", assignment.SubmittedCount);
                    cmd.Parameters.AddWithValue("@TotalStudents", assignment.TotalStudents);
                    cmd.Parameters.AddWithValue("@Status", assignment.Status);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void DeleteAssignment(int id)
        {
            using (var conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                string query = "DELETE FROM Assignments WHERE Id = @Id";
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void DeleteSubmission(int assignmentId, string groupNumber)
        {
            using (var conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                // Deletes the submission AND securely drops the submitted count by 1
                string query = @"
                    DELETE FROM AssignmentSubmissions WHERE AssignmentId = @AssignmentId AND GroupNumber = @GroupNumber;
                    UPDATE Assignments SET SubmittedCount = GREATEST(0, SubmittedCount - 1) WHERE Id = @AssignmentId;";

                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@AssignmentId", assignmentId);
                    cmd.Parameters.AddWithValue("@GroupNumber", groupNumber);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public int GetStudentCountByClass(string className)
        {
            int count = 0;
            using (var conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                // Count how many active students belong to this specific class
                string query = "SELECT COUNT(*) FROM Students WHERE AssignedClass = @ClassName AND IsActive = 1";
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@ClassName", className);
                    count = Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
            return count;
        }

        public string GetClassRoom(string className)
        {
            string room = "N/A";
            using (var conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                // Get the Room column from the Classes table
                string query = "SELECT Room FROM Classes WHERE ClassName = @ClassName LIMIT 1";
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@ClassName", className);
                    var result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        room = result.ToString()!;
                    }
                }
            }
            return room;
        }

        // ==========================================
        // TEACHER DASHBOARD: SUBMISSION TRACKING
        // ==========================================

        public List<AssignmentSubmission> GetSubmissionsByAssignment(int assignmentId)
        {
            var list = new List<AssignmentSubmission>();
            using (var conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                string query = "SELECT * FROM AssignmentSubmissions WHERE AssignmentId = @AssignmentId ORDER BY GroupNumber ASC";
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@AssignmentId", assignmentId);
                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new AssignmentSubmission
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                AssignmentId = Convert.ToInt32(reader["AssignmentId"]),
                                GroupNumber = reader["GroupNumber"].ToString()!,
                                // NEW: Extract Topic from database (handles null safety)
                                Topic = reader["Topic"]?.ToString() ?? "",
                                TeamMembers = reader["TeamMembers"].ToString()!,
                                SubmissionData = reader["SubmissionData"].ToString()!,
                                Status = reader["Status"].ToString()!
                            });
                        }
                    }
                }
            }
            return list;
        }

        // ==========================================
        // STUDENT PORTAL: FETCHING DATA & SUBMITTING
        // ==========================================

        public List<string> GetActiveClasses()
        {
            var list = new List<string>();
            using (var conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                string query = "SELECT ClassName FROM Classes WHERE IsActive = 1 ORDER BY ClassName ASC";
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read()) { list.Add(reader.GetString("ClassName")); }
                }
            }
            return list;
        }

        public List<AssignmentRecord> GetActiveAssignmentsByClass(string className)
        {
            var list = new List<AssignmentRecord>();
            using (var conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                string query = "SELECT * FROM Assignments WHERE ClassName = @ClassName AND Status = 'Active' ORDER BY Id DESC";
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@ClassName", className);
                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new AssignmentRecord
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                ClassName = reader["ClassName"].ToString()!,
                                Title = reader["Title"].ToString()!,
                                Type = reader["Type"].ToString()!,
                                SubmitType = reader["SubmitType"].ToString()!,
                                TotalStudents = Convert.ToInt32(reader["TotalStudents"])
                            });
                        }
                    }
                }
            }
            return list;
        }

        public List<string> GetStudentsByClass(string className)
        {
            var list = new List<string>();
            using (var conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                string query = "SELECT FullName FROM Students WHERE AssignedClass = @ClassName AND IsActive = 1 ORDER BY FullName ASC";
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@ClassName", className);
                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read()) { list.Add(reader.GetString("FullName")); }
                    }
                }
            }
            return list;
        }

        public void AddSubmission(AssignmentSubmission submission)
        {
            using (var conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                // NEW: Updated the query to insert the Topic into the table
                string query = @"INSERT INTO AssignmentSubmissions (AssignmentId, GroupNumber, Topic, TeamMembers, SubmissionData, Status) 
                                 VALUES (@AssignmentId, @GroupNumber, @Topic, @TeamMembers, @SubmissionData, @Status);
                                 UPDATE Assignments SET SubmittedCount = SubmittedCount + 1 WHERE Id = @AssignmentId;";
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@AssignmentId", submission.AssignmentId);
                    cmd.Parameters.AddWithValue("@GroupNumber", submission.GroupNumber);

                    // NEW: Bind the Topic parameter
                    cmd.Parameters.AddWithValue("@Topic", submission.Topic);

                    cmd.Parameters.AddWithValue("@TeamMembers", submission.TeamMembers);
                    cmd.Parameters.AddWithValue("@SubmissionData", submission.SubmissionData);
                    cmd.Parameters.AddWithValue("@Status", submission.Status);
                    cmd.ExecuteNonQuery();
                }
            }
        }
    }
}