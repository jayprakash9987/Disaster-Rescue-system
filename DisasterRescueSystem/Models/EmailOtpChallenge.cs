using System.ComponentModel.DataAnnotations;

namespace DisasterRescueSystem.Models;

public sealed class EmailOtpChallenge
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string ProtectedCode { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? ConsumedAtUtc { get; set; }
    public int FailedAttempts { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = [];
}
