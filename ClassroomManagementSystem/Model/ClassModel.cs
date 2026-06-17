namespace ClassroomManagementSystem.Models
{
    public class ClassModel
    {
        public int Id { get; set; } // <--- Added for Database
        public string ClassName { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public int Enrolled { get; set; }
        public string Year { get; set; } = string.Empty;
        public string Room { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }
}