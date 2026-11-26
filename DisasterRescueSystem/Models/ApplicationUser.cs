using Microsoft.AspNetCore.Identity;

namespace DisasterRescueSystem.Models;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
}
