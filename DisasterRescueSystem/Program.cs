using DisasterRescueSystem.Data;
using DisasterRescueSystem.Models;
using DisasterRescueSystem.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SameSiteMode = Microsoft.AspNetCore.Http.SameSiteMode;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 8;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

var authentication = builder.Services.AddAuthentication()
    .AddCookie(EmailOtpDefaults.AuthenticationScheme, options =>
    {
        options.Cookie.Name = ".Resqnet.EmailOtp";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromMinutes(5);
        options.SlidingExpiration = false;
    });

var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
{
    authentication.AddGoogle(options =>
    {
        options.ClientId = googleClientId;
        options.ClientSecret = googleClientSecret;
        options.SignInScheme = IdentityConstants.ExternalScheme;
        options.ClaimActions.MapJsonKey("email_verified", "verified_email");
        options.Events.OnRemoteFailure = context =>
        {
            context.Response.Redirect("/Account/Login?error=google");
            context.HandleResponse();
            return Task.CompletedTask;
        };
    });
}

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

builder.Services.AddScoped<INearbyAgencyService, NearbyAgencyService>();
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
builder.Services.AddScoped<EmailOtpService>();
builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapHub<DisasterRescueSystem.Hubs.RescueHub>("/hubs/rescue");
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

try
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    foreach (var role in new[] { "SuperAdmin", "RescueAgency", "EmergencyAuthority", "RescueTeam" })
        if (!await roleManager.RoleExistsAsync(role)) await roleManager.CreateAsync(new IdentityRole(role));

    var initialAdminEmail = app.Configuration["InitialAdmin:Email"];
    var initialAdminPassword = app.Configuration["InitialAdmin:Password"];
    if (!string.IsNullOrWhiteSpace(initialAdminEmail) && !string.IsNullOrWhiteSpace(initialAdminPassword))
    {
        if (await userManager.FindByEmailAsync(initialAdminEmail) is null)
        {
            var admin = new ApplicationUser
            {
                UserName = initialAdminEmail,
                Email = initialAdminEmail,
                FullName = app.Configuration["InitialAdmin:FullName"] ?? "System Administrator",
                EmailConfirmed = true
            };
            var createResult = await userManager.CreateAsync(admin, initialAdminPassword);
            if (!createResult.Succeeded)
            {
                app.Logger.LogError("Could not provision the configured initial administrator: {Errors}",
                    string.Join("; ", createResult.Errors.Select(error => error.Code)));
            }
            else
            {
                var roleResult = await userManager.AddToRoleAsync(admin, "SuperAdmin");
                if (!roleResult.Succeeded)
                {
                    app.Logger.LogError("Could not assign SuperAdmin to the configured initial administrator: {Errors}",
                        string.Join("; ", roleResult.Errors.Select(error => error.Code)));
                    var deleteResult = await userManager.DeleteAsync(admin);
                    if (!deleteResult.Succeeded)
                        app.Logger.LogError("Could not remove the unassigned initial administrator {UserId}.", admin.Id);
                }
            }
        }
    }
    else if (!string.IsNullOrWhiteSpace(initialAdminEmail) || !string.IsNullOrWhiteSpace(initialAdminPassword))
    {
        app.Logger.LogWarning("InitialAdmin:Email and InitialAdmin:Password must both be configured to provision an administrator.");
    }

    if (!await db.ResourceCategories.AnyAsync())
    {
        db.ResourceCategories.AddRange(
            new ResourceCategory { Name = "Ambulances" },
            new ResourceCategory { Name = "Rescue Vehicles" },
            new ResourceCategory { Name = "Boats" },
            new ResourceCategory { Name = "Medical Kits" },
            new ResourceCategory { Name = "Food Supplies" },
            new ResourceCategory { Name = "Drinking Water" },
            new ResourceCategory { Name = "Rescue Equipment" },
            new ResourceCategory { Name = "Medical Personnel" },
            new ResourceCategory { Name = "Volunteers" });
    }
    await db.SaveChangesAsync();
}
catch (Exception ex)
{
    app.Logger.LogWarning(ex, "SQL Server is not available. Configure DefaultConnection before database operations.");
}

app.Run();
