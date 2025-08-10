using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using LeaveRequestPortal.Models;
using LeaveRequestPortal.Models.ViewModels;

namespace LeaveRequestPortal.Controllers
{
    [Authorize]
    public class LeaveRequestController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<User> _userManager;

        public LeaveRequestController(AppDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Show all leave requests based on user role
        public async Task<IActionResult> Index(string? filter, string? sort, int page = 1)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var userRoles = await _userManager.GetRolesAsync(currentUser!);

            IQueryable<LeaveRequest> query = _context.LeaveRequests.Include(lr => lr.User);

            // Filter based on user role
            if (!userRoles.Contains("HR") && !userRoles.Contains("Admin"))
            {
                if (userRoles.Contains("Manager"))
                {
                    // Manager sees their own requests and their team's requests
                    var teamMemberIds = await _context.Users
                        .Where(u => u.ManagerId == currentUser!.Id)
                        .Select(u => u.Id)
                        .ToListAsync();
                    
                    teamMemberIds.Add(currentUser!.Id);
                    query = query.Where(lr => teamMemberIds.Contains(lr.UserId));
                }
                else
                {
                    // Employee sees only their own requests
                    query = query.Where(lr => lr.UserId == currentUser!.Id);
                }
            }

            // Apply filters
            if (!string.IsNullOrEmpty(filter))
            {
                if (Enum.TryParse<LeaveStatus>(filter, out var status))
                {
                    query = query.Where(lr => lr.Status == status);
                }
            }

            // Apply sorting
            query = sort switch
            {
                "date_desc" => query.OrderByDescending(lr => lr.AppliedDate),
                "date_asc" => query.OrderBy(lr => lr.AppliedDate),
                "status" => query.OrderBy(lr => lr.Status),
                "employee" => query.OrderBy(lr => lr.User.FirstName),
                _ => query.OrderByDescending(lr => lr.AppliedDate)
            };

            const int pageSize = 10;
            var totalItems = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);

            var leaveRequests = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var viewModel = new LeaveRequestListViewModel
            {
                LeaveRequests = leaveRequests,
                CurrentFilter = filter ?? string.Empty,
                CurrentSort = sort ?? string.Empty,
                CurrentPage = page,
                TotalPages = totalPages,
                PageSize = pageSize
            };

            return View(viewModel);
        }

        // Show form to create new request
        public async Task<IActionResult> Create()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            
            var viewModel = new LeaveRequestCreateViewModel
            {
                LeaveRequest = new LeaveRequest
                {
                    UserId = currentUser!.Id,
                    FromDate = DateTime.Today.AddDays(1),
                    ToDate = DateTime.Today.AddDays(1)
                },
                AnnualLeaveBalance = currentUser.AnnualLeaveBalance,
                SickLeaveBalance = currentUser.SickLeaveBalance,
                PersonalLeaveBalance = currentUser.PersonalLeaveBalance
            };

            return View(viewModel);
        }

        // Submit leave request
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(LeaveRequestCreateViewModel model)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            
            // Remove navigation property from validation since it's not bound from the form
            ModelState.Remove("LeaveRequest.User");
            ModelState.Remove("LeaveRequest.ApprovedBy");
            
            // Custom validation for HalfDayPeriod
            if (model.LeaveRequest.IsHalfDay && string.IsNullOrEmpty(model.LeaveRequest.HalfDayPeriod))
            {
                ModelState.AddModelError("LeaveRequest.HalfDayPeriod", "The Half Day Period field is required when selecting half day leave.");
            }
            
            // Clear HalfDayPeriod if not half day
            if (!model.LeaveRequest.IsHalfDay)
            {
                model.LeaveRequest.HalfDayPeriod = string.Empty;
                ModelState.Remove("LeaveRequest.HalfDayPeriod");
            }
            
            if (ModelState.IsValid)
            {
                // Calculate working days
                model.LeaveRequest.TotalDays = model.LeaveRequest.WorkingDaysRequested;
                model.LeaveRequest.UserId = currentUser!.Id;
                model.LeaveRequest.AppliedDate = DateTime.UtcNow;
                model.LeaveRequest.CreatedAt = DateTime.UtcNow;
                model.LeaveRequest.UpdatedAt = DateTime.UtcNow;

                // Validate leave balance
                var requiredBalance = GetRequiredBalance(model.LeaveRequest.LeaveType, currentUser);
                if (model.LeaveRequest.TotalDays > requiredBalance)
                {
                    ModelState.AddModelError("LeaveRequest.LeaveType", $"Insufficient {model.LeaveRequest.LeaveTypeDisplay} balance. Available: {requiredBalance} days");
                    
                    // Reload balance data for view
                    model.AnnualLeaveBalance = currentUser.AnnualLeaveBalance;
                    model.SickLeaveBalance = currentUser.SickLeaveBalance;
                    model.PersonalLeaveBalance = currentUser.PersonalLeaveBalance;
                    
                    return View(model);
                }

                _context.LeaveRequests.Add(model.LeaveRequest);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Leave request submitted successfully!";
                return RedirectToAction(nameof(Index));
            }

            // Reload balance data for view
            model.AnnualLeaveBalance = currentUser!.AnnualLeaveBalance;
            model.SickLeaveBalance = currentUser.SickLeaveBalance;
            model.PersonalLeaveBalance = currentUser.PersonalLeaveBalance;

            return View(model);
        }

        // View leave request details
        public async Task<IActionResult> Details(int id)
        {
            var leaveRequest = await _context.LeaveRequests
                .Include(lr => lr.User)
                .Include(lr => lr.ApprovedBy)
                .FirstOrDefaultAsync(lr => lr.Id == id);

            if (leaveRequest == null)
            {
                return NotFound();
            }

            var currentUser = await _userManager.GetUserAsync(User);
            var userRoles = await _userManager.GetRolesAsync(currentUser!);

            // Check authorization
            if (!userRoles.Contains("HR") && !userRoles.Contains("Admin") && 
                leaveRequest.UserId != currentUser!.Id)
            {
                if (!userRoles.Contains("Manager") || 
                    !await _context.Users.AnyAsync(u => u.Id == leaveRequest.UserId && u.ManagerId == currentUser.Id))
                {
                    return Forbid();
                }
            }

            return View(leaveRequest);
        }

        // Approve request (Manager/HR/Admin only)
        [HttpPost]
        [Authorize(Roles = "Manager,HR,Admin")]
        public async Task<IActionResult> Approve(int id, string? comments)
        {
            var request = await _context.LeaveRequests
                .Include(lr => lr.User)
                .FirstOrDefaultAsync(lr => lr.Id == id);

            if (request == null)
            {
                return NotFound();
            }

            var currentUser = await _userManager.GetUserAsync(User);
            var userRoles = await _userManager.GetRolesAsync(currentUser!);

            // Check if manager can approve this request
            if (userRoles.Contains("Manager") && !userRoles.Contains("HR") && !userRoles.Contains("Admin"))
            {
                var isTeamMember = await _context.Users
                    .AnyAsync(u => u.Id == request.UserId && u.ManagerId == currentUser!.Id);
                
                if (!isTeamMember)
                {
                    return Forbid();
                }
            }

            request.Status = LeaveStatus.Approved;
            request.ApprovedById = currentUser!.Id;
            request.ProcessedDate = DateTime.UtcNow;
            request.ManagerComments = comments;
            request.UpdatedAt = DateTime.UtcNow;

            // Deduct from user's leave balance
            await DeductLeaveBalance(request);

            await _context.SaveChangesAsync();

            // Enhanced success message with employee notification
            TempData["SuccessMessage"] = $"✅ Leave request for {request.User?.FullName ?? "Employee"} has been APPROVED! The employee will see this update on their dashboard.";
            return RedirectToAction(nameof(Index));
        }

        // Reject request (Manager/HR/Admin only)
        [HttpPost]
        [Authorize(Roles = "Manager,HR,Admin")]
        public async Task<IActionResult> Reject(int id, string? comments)
        {
            var request = await _context.LeaveRequests
                .Include(lr => lr.User)
                .FirstOrDefaultAsync(lr => lr.Id == id);

            if (request == null)
            {
                return NotFound();
            }

            var currentUser = await _userManager.GetUserAsync(User);
            var userRoles = await _userManager.GetRolesAsync(currentUser!);

            // Check if manager can reject this request
            if (userRoles.Contains("Manager") && !userRoles.Contains("HR") && !userRoles.Contains("Admin"))
            {
                var isTeamMember = await _context.Users
                    .AnyAsync(u => u.Id == request.UserId && u.ManagerId == currentUser!.Id);
                
                if (!isTeamMember)
                {
                    return Forbid();
                }
            }

            request.Status = LeaveStatus.Rejected;
            request.ApprovedById = currentUser!.Id;
            request.ProcessedDate = DateTime.UtcNow;
            request.ManagerComments = comments;
            request.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            TempData["ErrorMessage"] = $"❌ Leave request for {request.User?.FullName ?? "Employee"} has been REJECTED. The employee will be notified on their dashboard.";
            return RedirectToAction(nameof(Index));
        }

        // Cancel request (Employee only, for their own requests)
        [HttpPost]
        public async Task<IActionResult> Cancel(int id)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var request = await _context.LeaveRequests
                .FirstOrDefaultAsync(lr => lr.Id == id && lr.UserId == currentUser!.Id);

            if (request == null)
            {
                return NotFound();
            }

            if (request.Status != LeaveStatus.Pending)
            {
                TempData["ErrorMessage"] = "Only pending requests can be cancelled.";
                return RedirectToAction(nameof(Index));
            }

            request.Status = LeaveStatus.Cancelled;
            request.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Leave request cancelled.";
            return RedirectToAction(nameof(Index));
        }

        private decimal GetRequiredBalance(LeaveType leaveType, User user)
        {
            return leaveType switch
            {
                LeaveType.Annual => user.AnnualLeaveBalance,
                LeaveType.Sick => user.SickLeaveBalance,
                LeaveType.Personal => user.PersonalLeaveBalance,
                _ => 999 // Unlimited for other types
            };
        }

        private Task DeductLeaveBalance(LeaveRequest request)
        {
            var user = request.User;
            
            switch (request.LeaveType)
            {
                case LeaveType.Annual:
                    user.AnnualLeaveBalance -= request.TotalDays;
                    break;
                case LeaveType.Sick:
                    user.SickLeaveBalance -= request.TotalDays;
                    break;
                case LeaveType.Personal:
                    user.PersonalLeaveBalance -= request.TotalDays;
                    break;
            }

            user.UpdatedAt = DateTime.UtcNow;
            _context.Users.Update(user);
            
            return Task.CompletedTask;
        }
    }
}
