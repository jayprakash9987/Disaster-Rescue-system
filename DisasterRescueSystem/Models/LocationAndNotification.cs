using System.ComponentModel.DataAnnotations;

namespace DisasterRescueSystem.Models;

public class AgencyLocation
{
    public int Id { get; set; }
    public int AgencyId { get; set; }
    public Agency? Agency { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class Notification
{
    public int Id { get; set; }
    [Required] public string Title { get; set; } = string.Empty;
    [Required] public string Message { get; set; } = string.Empty;
    public string? UserId { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class MissionReport
{
    public int Id { get; set; }
    public int RescueMissionId { get; set; }
    public RescueMission? RescueMission { get; set; }
    [Required] public string Summary { get; set; } = string.Empty;
    public int RescuedPeople { get; set; }
    public string ResourcesUsed { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
}
