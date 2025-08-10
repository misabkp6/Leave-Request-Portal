using System.ComponentModel.DataAnnotations;

namespace LeaveRequestPortal.Models
{
    public enum LeaveType
    {
        Annual = 1,
        Sick = 2,
        Personal = 3,
        Maternity = 4,
        Paternity = 5,
        Emergency = 6,
        Study = 7,
        Unpaid = 8
    }

    public enum LeaveStatus
    {
        Pending = 1,
        Approved = 2,
        Rejected = 3,
        Cancelled = 4,
        InProgress = 5,
        Completed = 6
    }

    public class LeaveRequest
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        public LeaveType LeaveType { get; set; }

        [Required]
        [Display(Name = "Start Date")]
        [DataType(DataType.Date)]
        public DateTime FromDate { get; set; }

        [Required]
        [Display(Name = "End Date")]
        [DataType(DataType.Date)]
        public DateTime ToDate { get; set; }

        [Display(Name = "Half Day")]
        public bool IsHalfDay { get; set; }

        [Display(Name = "Half Day Period")]
        public string HalfDayPeriod { get; set; } = string.Empty; // Morning/Afternoon

        [Required]
        [StringLength(500)]
        [Display(Name = "Reason")]
        public string Reason { get; set; } = string.Empty;

        public LeaveStatus Status { get; set; } = LeaveStatus.Pending;

        [Display(Name = "Manager Comments")]
        [StringLength(500)]
        public string? ManagerComments { get; set; }

        [Display(Name = "HR Comments")]
        [StringLength(500)]
        public string? HRComments { get; set; }

        public string? ApprovedById { get; set; }

        [Display(Name = "Applied Date")]
        public DateTime AppliedDate { get; set; } = new DateTime(2025, 1, 1);

        [Display(Name = "Approved/Rejected Date")]
        public DateTime? ProcessedDate { get; set; }

        public decimal TotalDays { get; set; }

        [Display(Name = "Emergency Contact")]
        [StringLength(100)]
        public string? EmergencyContact { get; set; }

        [Display(Name = "Contact Number")]
        [Phone]
        public string? ContactNumber { get; set; }

        public string? AttachmentPath { get; set; }

        public DateTime CreatedAt { get; set; } = new DateTime(2025, 1, 1);

        public DateTime UpdatedAt { get; set; } = new DateTime(2025, 1, 1);

        // Legacy properties for backward compatibility
        [Obsolete("Use User navigation property instead")]
        public string EmployeeName { get; set; } = string.Empty;

        // Navigation properties
        public virtual User User { get; set; } = null!;
        public virtual User? ApprovedBy { get; set; }

        // Computed properties
        public int WorkingDaysRequested
        {
            get
            {
                if (IsHalfDay)
                    return 1;

                var days = 0;
                for (var date = FromDate; date <= ToDate; date = date.AddDays(1))
                {
                    if (date.DayOfWeek != DayOfWeek.Saturday && date.DayOfWeek != DayOfWeek.Sunday)
                        days++;
                }
                return days;
            }
        }

        public string StatusBadgeClass
        {
            get
            {
                return Status switch
                {
                    LeaveStatus.Pending => "badge bg-warning text-dark",
                    LeaveStatus.Approved => "badge bg-success",
                    LeaveStatus.Rejected => "badge bg-danger",
                    LeaveStatus.Cancelled => "badge bg-secondary",
                    LeaveStatus.InProgress => "badge bg-info",
                    LeaveStatus.Completed => "badge bg-primary",
                    _ => "badge bg-secondary"
                };
            }
        }

        public string LeaveTypeDisplay
        {
            get
            {
                return LeaveType switch
                {
                    LeaveType.Annual => "Annual Leave",
                    LeaveType.Sick => "Sick Leave",
                    LeaveType.Personal => "Personal Leave",
                    LeaveType.Maternity => "Maternity Leave",
                    LeaveType.Paternity => "Paternity Leave",
                    LeaveType.Emergency => "Emergency Leave",
                    LeaveType.Study => "Study Leave",
                    LeaveType.Unpaid => "Unpaid Leave",
                    _ => "Unknown"
                };
            }
        }
    }
}
