using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using LeaveRequestPortal.Models;

namespace LeaveRequestPortal
{
    public class AppDbContext : IdentityDbContext<User>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<LeaveRequest> LeaveRequests { get; set; } = null!;
        public DbSet<Department> Departments { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Configure User relationships
            builder.Entity<User>()
                .HasOne(u => u.Manager)
                .WithMany(u => u.Subordinates)
                .HasForeignKey(u => u.ManagerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure LeaveRequest relationships
            builder.Entity<LeaveRequest>()
                .HasOne(lr => lr.User)
                .WithMany(u => u.LeaveRequests)
                .HasForeignKey(lr => lr.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<LeaveRequest>()
                .HasOne(lr => lr.ApprovedBy)
                .WithMany(u => u.ApprovedRequests)
                .HasForeignKey(lr => lr.ApprovedById)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure Department relationships
            builder.Entity<Department>()
                .HasOne(d => d.Manager)
                .WithMany()
                .HasForeignKey(d => d.ManagerId)
                .OnDelete(DeleteBehavior.SetNull);

            // Configure decimal precision
            builder.Entity<User>()
                .Property(u => u.AnnualLeaveBalance)
                .HasPrecision(5, 2);

            builder.Entity<User>()
                .Property(u => u.SickLeaveBalance)
                .HasPrecision(5, 2);

            builder.Entity<User>()
                .Property(u => u.PersonalLeaveBalance)
                .HasPrecision(5, 2);

            builder.Entity<LeaveRequest>()
                .Property(lr => lr.TotalDays)
                .HasPrecision(5, 2);

            // Seed default roles
            builder.Entity<Microsoft.AspNetCore.Identity.IdentityRole>().HasData(
                new Microsoft.AspNetCore.Identity.IdentityRole
                {
                    Id = "1",
                    Name = "Employee",
                    NormalizedName = "EMPLOYEE"
                },
                new Microsoft.AspNetCore.Identity.IdentityRole
                {
                    Id = "2",
                    Name = "Manager",
                    NormalizedName = "MANAGER"
                },
                new Microsoft.AspNetCore.Identity.IdentityRole
                {
                    Id = "3",
                    Name = "HR",
                    NormalizedName = "HR"
                },
                new Microsoft.AspNetCore.Identity.IdentityRole
                {
                    Id = "4",
                    Name = "Admin",
                    NormalizedName = "ADMIN"
                }
            );

            // Seed default departments
            builder.Entity<Department>().HasData(
                new Department
                {
                    Id = 1,
                    Name = "Human Resources",
                    Description = "Human Resources Department"
                },
                new Department
                {
                    Id = 2,
                    Name = "Information Technology",
                    Description = "IT Department"
                },
                new Department
                {
                    Id = 3,
                    Name = "Finance",
                    Description = "Finance Department"
                },
                new Department
                {
                    Id = 4,
                    Name = "Marketing",
                    Description = "Marketing Department"
                }
            );
        }
    }
}
