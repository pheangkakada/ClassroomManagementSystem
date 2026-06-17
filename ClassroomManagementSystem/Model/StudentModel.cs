using System;

namespace ClassroomManagementSystem.Models
{
    public class StudentModel
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Gender { get; set; } = string.Empty;
        public DateTime DateOfBirth { get; set; } = DateTime.Now.AddYears(-15);
        public string Year { get; set; } = string.Empty;
        public string ClassName { get; set; } = string.Empty;
        public string Status { get; set; } = "Active";
        public bool IsActive { get; set; } = true;
        public string ContactNumber { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public byte[]? ProfilePicture { get; set; } = null;
    }
}