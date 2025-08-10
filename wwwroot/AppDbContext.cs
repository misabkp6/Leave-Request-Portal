using Microsoft.EntityFrameworkCore;
using LeaveRequestPortal.Models;

namespace LeaveRequestPortal
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) {}

        public DbSet<LeaveRequest> LeaveRequests { get; set; }
    }
}
