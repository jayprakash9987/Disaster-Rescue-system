using System.Security.Cryptography;
using System.Text;
using System.Data;
using DisasterRescueSystem.Data;
using DisasterRescueSystem.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace DisasterRescueSystem.Services;

public enum EmailOtpVerificationResult
{
    Verified,
    Invalid,
    Expired,
    AttemptsExceeded
}

public sealed class OtpRequestTooSoonException : Exception
{
}

public sealed class EmailOtpService
{
    private static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan SendCooldown = TimeSpan.FromSeconds(60);
    private const int MaximumAttempts = 5;

    private readonly ApplicationDbContext _db;
    private readonly IDataProtector _protector;
    private readonly IEmailSender _emailSender;

    public EmailOtpService(
        ApplicationDbContext db,
        IDataProtectionProvider dataProtectionProvider,
        IEmailSender emailSender)
    {
        _db = db;
        _protector = dataProtectionProvider.CreateProtector("RESQNET.EmailOtp.v1");
        _emailSender = emailSender;
    }

    public async Task<EmailOtpChallenge> IssueAndSendAsync(ApplicationUser user)
    {
        if (string.IsNullOrWhiteSpace(user.Email))
            throw new EmailDeliveryException("The account does not have a valid email address.");

        var now = DateTime.UtcNow;
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var lastSentAt = await _db.EmailOtpChallenges
            .Where(challenge => challenge.UserId == user.Id)
            .OrderByDescending(challenge => challenge.CreatedAtUtc)
            .Select(challenge => (DateTime?)challenge.CreatedAtUtc)
            .FirstOrDefaultAsync();

        if (lastSentAt is DateTime sentAt && sentAt > now.Subtract(SendCooldown))
            throw new OtpRequestTooSoonException();

        await _db.EmailOtpChallenges
            .Where(challenge => challenge.ExpiresAtUtc < now.AddDays(-1))
            .ExecuteDeleteAsync();

        await _db.EmailOtpChallenges
            .Where(challenge => challenge.UserId == user.Id && challenge.ConsumedAtUtc == null)
            .ExecuteUpdateAsync(update => update
                .SetProperty(challenge => challenge.ConsumedAtUtc, now));

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var challenge = new EmailOtpChallenge
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            ProtectedCode = _protector.Protect(code),
            CreatedAtUtc = now,
            ExpiresAtUtc = now.Add(CodeLifetime)
        };

        _db.EmailOtpChallenges.Add(challenge);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        try
        {
            await _emailSender.SendSignInCodeAsync(user.Email, code, CodeLifetime);
        }
        catch (EmailDeliveryException)
        {
            challenge.ConsumedAtUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            throw;
        }

        return challenge;
    }

    public async Task<EmailOtpVerificationResult> VerifyAsync(
        Guid challengeId,
        string userId,
        string submittedCode)
    {
        var challenge = await _db.EmailOtpChallenges.SingleOrDefaultAsync(item =>
            item.Id == challengeId && item.UserId == userId);

        if (challenge is null || challenge.ConsumedAtUtc is not null || challenge.ExpiresAtUtc <= DateTime.UtcNow)
            return EmailOtpVerificationResult.Expired;

        if (challenge.FailedAttempts >= MaximumAttempts)
            return EmailOtpVerificationResult.AttemptsExceeded;

        bool matches;
        try
        {
            var expectedCode = _protector.Unprotect(challenge.ProtectedCode);
            matches = CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expectedCode),
                Encoding.UTF8.GetBytes(submittedCode));
        }
        catch (CryptographicException)
        {
            return EmailOtpVerificationResult.Expired;
        }

        try
        {
            if (matches)
            {
                challenge.ConsumedAtUtc = DateTime.UtcNow;
                await _db.SaveChangesAsync();
                return EmailOtpVerificationResult.Verified;
            }

            challenge.FailedAttempts++;
            if (challenge.FailedAttempts >= MaximumAttempts)
            {
                challenge.ConsumedAtUtc = DateTime.UtcNow;
                await _db.SaveChangesAsync();
                return EmailOtpVerificationResult.AttemptsExceeded;
            }

            await _db.SaveChangesAsync();
            return EmailOtpVerificationResult.Invalid;
        }
        catch (DbUpdateConcurrencyException)
        {
            return EmailOtpVerificationResult.Expired;
        }
    }
}
