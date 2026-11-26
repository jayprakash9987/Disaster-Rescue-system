using System.ComponentModel.DataAnnotations;

namespace DisasterRescueSystem.Models;

public class DisasterAlert
{
    public int Id { get; set; }
    [Required] public string Title { get; set; } = string.Empty;
    [Required] public string DisasterType { get; set; } = string.Empty;
    [Required] public string Description { get; set; } = string.Empty;
    [Required] public string State { get; set; } = string.Empty;
    [Required] public string District { get; set; } = string.Empty;
    [Required] public string Location { get; set; } = string.Empty;
    [Range(typeof(double), "-90", "90")] public double Latitude { get; set; }
    [Range(typeof(double), "-180", "180")] public double Longitude { get; set; }
    public AlertSeverity Severity { get; set; }
    public DateTime DateTime { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;
}

public enum AlertSeverity { Low, Medium, High, Critical }
