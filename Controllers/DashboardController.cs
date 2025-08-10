using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using LeaveRequestPortal.Models;
using LeaveRequestPortal.Models.ViewModels;

namespace LeaveRequestPortal.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<User> _userManager;

        public DashboardController(AppDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var userRoles = await _userManager.GetRolesAsync(currentUser);

            if (userRoles.Contains("Manager") || userRoles.Contains("HR") || userRoles.Contains("Admin"))
            {
                return await ManagerDashboard(currentUser);
            }
            else
            {
                return await EmployeeDashboard(currentUser);
            }
        }

        private async Task<IActionResult> EmployeeDashboard(User user)
        {
            var recentRequests = await _context.LeaveRequests
                .Where(lr => lr.UserId == user.Id)
                .OrderByDescending(lr => lr.AppliedDate)
                .Take(5)
                .ToListAsync();

            var upcomingLeaves = await _context.LeaveRequests
                .Where(lr => lr.UserId == user.Id && lr.Status == LeaveStatus.Approved && lr.FromDate > DateTime.Now)
                .OrderBy(lr => lr.FromDate)
                .Take(5)
                .ToListAsync();

            var pendingRequests = await _context.LeaveRequests
                .CountAsync(lr => lr.UserId == user.Id && lr.Status == LeaveStatus.Pending);

            var approvedRequests = await _context.LeaveRequests
                .CountAsync(lr => lr.UserId == user.Id && lr.Status == LeaveStatus.Approved);

            var viewModel = new EmployeeDashboardViewModel
            {
                CurrentUser = user,
                AnnualLeaveBalance = user.AnnualLeaveBalance,
                SickLeaveBalance = user.SickLeaveBalance,
                PersonalLeaveBalance = user.PersonalLeaveBalance,
                PendingRequests = pendingRequests,
                ApprovedRequests = approvedRequests,
                RecentRequests = recentRequests,
                UpcomingLeaves = upcomingLeaves
            };

            return View("EmployeeDashboard", viewModel);
        }

        private async Task<IActionResult> ManagerDashboard(User user)
        {
            // Get team members (subordinates)
            var teamMembers = await _context.Users
                .Where(u => u.ManagerId == user.Id)
                .ToListAsync();

            var teamMemberIds = teamMembers.Select(tm => tm.Id).ToList();

            var pendingRequests = await _context.LeaveRequests
                .Include(lr => lr.User)
                .Where(lr => teamMemberIds.Contains(lr.UserId) && lr.Status == LeaveStatus.Pending)
                .OrderByDescending(lr => lr.AppliedDate)
                .ToListAsync();

            var teamUpcomingLeaves = await _context.LeaveRequests
                .Include(lr => lr.User)
                .Where(lr => teamMemberIds.Contains(lr.UserId) && lr.Status == LeaveStatus.Approved && lr.FromDate > DateTime.Now)
                .OrderBy(lr => lr.FromDate)
                .Take(10)
                .ToListAsync();

            var viewModel = new ManagerDashboardViewModel
            {
                CurrentUser = user,
                TeamSize = teamMembers.Count,
                PendingApprovals = pendingRequests.Count,
                PendingRequests = pendingRequests,
                TeamUpcomingLeaves = teamUpcomingLeaves,
                TeamMembers = teamMembers
            };

            return View("ManagerDashboard", viewModel);
        }

        [Authorize(Roles = "HR,Admin")]
        public async Task<IActionResult> HRDashboard()
        {
            var totalEmployees = await _context.Users.CountAsync();
            var pendingRequests = await _context.LeaveRequests.CountAsync(lr => lr.Status == LeaveStatus.Pending);
            var approvedRequests = await _context.LeaveRequests.CountAsync(lr => lr.Status == LeaveStatus.Approved);
            var rejectedRequests = await _context.LeaveRequests.CountAsync(lr => lr.Status == LeaveStatus.Rejected);

            var recentRequests = await _context.LeaveRequests
                .Include(lr => lr.User)
                .OrderByDescending(lr => lr.AppliedDate)
                .Take(10)
                .ToListAsync();

            var upcomingLeaves = await _context.LeaveRequests
                .Include(lr => lr.User)
                .Where(lr => lr.Status == LeaveStatus.Approved && lr.FromDate > DateTime.Now)
                .OrderBy(lr => lr.FromDate)
                .Take(10)
                .ToListAsync();

            // Leave type statistics
            var leaveTypeStats = await _context.LeaveRequests
                .Where(lr => lr.Status == LeaveStatus.Approved)
                .GroupBy(lr => lr.LeaveType)
                .Select(g => new { LeaveType = g.Key.ToString(), Count = g.Count() })
                .ToDictionaryAsync(x => x.LeaveType, x => x.Count);

            // Monthly leave statistics for the current year
            var monthlyStats = await _context.LeaveRequests
                .Where(lr => lr.Status == LeaveStatus.Approved && lr.FromDate.Year == DateTime.Now.Year)
                .GroupBy(lr => lr.FromDate.Month)
                .Select(g => new { Month = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => new DateTime(DateTime.Now.Year, x.Month, 1).ToString("MMM"), x => x.Count);

            var viewModel = new DashboardViewModel
            {
                TotalEmployees = totalEmployees,
                PendingRequests = pendingRequests,
                ApprovedRequests = approvedRequests,
                RejectedRequests = rejectedRequests,
                RecentRequests = recentRequests,
                UpcomingLeaves = upcomingLeaves,
                LeaveTypeStatistics = leaveTypeStats,
                MonthlyLeaveStatistics = monthlyStats
            };

            return View("HRDashboard", viewModel);
        }
    }
}
