namespace DisasterRescueSystem.Services;

public static class EmailOtpDefaults
{
    public const string AuthenticationScheme = "EmailOtp";
    public const string ChallengeIdClaim = "resqnet_otp_challenge_id";
    public const string ReturnUrlProperty = "resqnet_return_url";
    public const string RememberMeProperty = "resqnet_remember_me";
}
