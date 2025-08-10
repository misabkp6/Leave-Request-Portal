using System.ComponentModel.DataAnnotations;

namespace LeaveRequestPortal.Models
{
    public class Department
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        public string? ManagerId { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = new DateTime(2025, 1, 1);

        // Navigation properties
        public virtual User? Manager { get; set; }
        public virtual ICollection<User> Employees { get; set; } = new List<User>();
    }
}
