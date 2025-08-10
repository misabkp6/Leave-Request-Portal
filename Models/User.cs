using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace LeaveRequestPortal.Models
{
    public class User : IdentityUser
    {
        [Required]
        [StringLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string LastName { get; set; } = string.Empty;

        [StringLength(100)]
        public string Department { get; set; } = string.Empty;

        [StringLength(100)]
        public string Position { get; set; } = string.Empty;

        public DateTime HireDate { get; set; }

        public string? ManagerId { get; set; }

        public decimal AnnualLeaveBalance { get; set; } = 25; // Default 25 days

        public decimal SickLeaveBalance { get; set; } = 10; // Default 10 days

        public decimal PersonalLeaveBalance { get; set; } = 5; // Default 5 days

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = new DateTime(2025, 1, 1);

        public DateTime UpdatedAt { get; set; } = new DateTime(2025, 1, 1);

        // Navigation properties
        public virtual User? Manager { get; set; }
        public virtual ICollection<User> Subordinates { get; set; } = new List<User>();
        public virtual ICollection<LeaveRequest> LeaveRequests { get; set; } = new List<LeaveRequest>();
        public virtual ICollection<LeaveRequest> ApprovedRequests { get; set; } = new List<LeaveRequest>();

        public string FullName => $"{FirstName} {LastName}";
    }
}
