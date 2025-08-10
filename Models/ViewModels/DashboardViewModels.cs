namespace LeaveRequestPortal.Models.ViewModels
{
    public class DashboardViewModel
    {
        public int TotalEmployees { get; set; }
        public int PendingRequests { get; set; }
        public int ApprovedRequests { get; set; }
        public int RejectedRequests { get; set; }
        public decimal AvailableLeaveBalance { get; set; }
        public decimal UsedLeaveBalance { get; set; }
        public List<LeaveRequest> RecentRequests { get; set; } = new();
        public List<LeaveRequest> UpcomingLeaves { get; set; } = new();
        public Dictionary<string, int> LeaveTypeStatistics { get; set; } = new();
        public Dictionary<string, int> MonthlyLeaveStatistics { get; set; } = new();
    }

    public class EmployeeDashboardViewModel
    {
        public User CurrentUser { get; set; } = null!;
        public decimal AnnualLeaveBalance { get; set; }
        public decimal SickLeaveBalance { get; set; }
        public decimal PersonalLeaveBalance { get; set; }
        public int PendingRequests { get; set; }
        public int ApprovedRequests { get; set; }
        public List<LeaveRequest> RecentRequests { get; set; } = new();
        public List<LeaveRequest> UpcomingLeaves { get; set; } = new();
    }

    public class ManagerDashboardViewModel
    {
        public User CurrentUser { get; set; } = null!;
        public int TeamSize { get; set; }
        public int PendingApprovals { get; set; }
        public List<LeaveRequest> PendingRequests { get; set; } = new();
        public List<LeaveRequest> TeamUpcomingLeaves { get; set; } = new();
        public List<User> TeamMembers { get; set; } = new();
    }

    public class LeaveRequestCreateViewModel
    {
        public LeaveRequest LeaveRequest { get; set; } = new();
        public decimal AnnualLeaveBalance { get; set; }
        public decimal SickLeaveBalance { get; set; }
        public decimal PersonalLeaveBalance { get; set; }
    }

    public class LeaveRequestListViewModel
    {
        public List<LeaveRequest> LeaveRequests { get; set; } = new();
        public string CurrentFilter { get; set; } = string.Empty;
        public string CurrentSort { get; set; } = string.Empty;
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }
}
