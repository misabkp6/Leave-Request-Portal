using LeaveRequestPortal;
using LeaveRequestPortal.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

// ✅ Add services to the container:
builder.Services.AddControllersWithViews();

// ✅ Register your SQLite DB and AppDbContext here:
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=leave.db"));

// ✅ Add Identity services
builder.Services.AddIdentity<User, IdentityRole>(options =>
{
    // Password settings
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = true;
    options.Password.RequiredLength = 6;

    // Lockout settings
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;

    // User settings
    options.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";
    options.User.RequireUniqueEmail = true;

    // Sign in settings
    options.SignIn.RequireConfirmedEmail = false;
    options.SignIn.RequireConfirmedPhoneNumber = false;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

// ✅ Configure cookies
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(12);
    options.SlidingExpiration = true;
});

var app = builder.Build();

// ✅ Seed default admin user
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var userManager = services.GetRequiredService<UserManager<User>>();
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    
    await SeedDefaultAdmin(userManager, roleManager);
}

// ✅ Configure the HTTP request pipeline:
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles(); // Don't forget this to enable CSS, JS, images

app.UseRouting();

// ✅ Add Authentication and Authorization middleware
app.UseAuthentication();
app.UseAuthorization();

// ✅ Define default routing
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

// ✅ Method to seed default admin user
static async Task SeedDefaultAdmin(UserManager<User> userManager, RoleManager<IdentityRole> roleManager)
{
    // Ensure Admin role exists
    if (!await roleManager.RoleExistsAsync("Admin"))
    {
        await roleManager.CreateAsync(new IdentityRole("Admin"));
    }

    // Check if admin user already exists
    var adminUser = await userManager.FindByEmailAsync("admin@company.com");
    if (adminUser == null)
    {
        // Create default admin user
        adminUser = new User
        {
            UserName = "admin@company.com",
            Email = "admin@company.com",
            FirstName = "System",
            LastName = "Administrator",
            Position = "System Admin",
            Department = "Administration",
            EmailConfirmed = true,
            AnnualLeaveBalance = 25,
            SickLeaveBalance = 10,
            PersonalLeaveBalance = 5
        };

        // Create user with default password
        var result = await userManager.CreateAsync(adminUser, "Admin123!");
        
        if (result.Succeeded)
        {
            // Assign Admin role
            await userManager.AddToRoleAsync(adminUser, "Admin");
            Console.WriteLine("✅ Default admin user created successfully!");
            Console.WriteLine("📧 Email: admin@company.com");
            Console.WriteLine("🔑 Password: Admin123!");
        }
        else
        {
            Console.WriteLine("❌ Failed to create admin user:");
            foreach (var error in result.Errors)
            {
                Console.WriteLine($"   - {error.Description}");
            }
        }
    }
    else
    {
        Console.WriteLine("✅ Admin user already exists");
    }
}
