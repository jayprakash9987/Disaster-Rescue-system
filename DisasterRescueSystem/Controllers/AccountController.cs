using System.Security.Claims;
using DisasterRescueSystem.Models;
using DisasterRescueSystem.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace DisasterRescueSystem.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AccountController> _logger;
    private readonly EmailOtpService _emailOtp;

    public AccountController(
        SignInManager<ApplicationUser> signIn,
        UserManager<ApplicationUser> users,
        IConfiguration configuration,
        ILogger<AccountController> logger,
        EmailOtpService emailOtp)
    {
        _signIn = signIn;
        _users = users;
        _configuration = configuration;
        _logger = logger;
        _emailOtp = emailOtp;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null, string? error = null)
    {
        SetAuthViewData(returnUrl);
        if (error == "google") ModelState.AddModelError("", "Google sign-in was cancelled or could not be completed.");
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password, string? returnUrl = null)
    {
        var user = await _users.FindByEmailAsync(email);
        if (user is not null)
        {
            var result = await _signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
            if (result.Succeeded) return await StartEmailOtpAsync(user, returnUrl);
        }

        SetAuthViewData(returnUrl);
        ModelState.AddModelError("", "Invalid email or password.");
        return View();
    }

    [HttpGet]
    public IActionResult Register(string? returnUrl = null)
    {
        SetAuthViewData(returnUrl);
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model, string? returnUrl = null)
    {
        SetAuthViewData(returnUrl);
        if (!ModelState.IsValid) return View(model);

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName
        };
        var createResult = await _users.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            AddIdentityErrors(createResult);
            return View(model);
        }

        var roleResult = await _users.AddToRoleAsync(user, "RescueTeam");
        if (!roleResult.Succeeded)
        {
            AddIdentityErrors(roleResult);
            var deleteResult = await _users.DeleteAsync(user);
            if (!deleteResult.Succeeded)
                _logger.LogError("Could not remove newly registered user {UserId} after role assignment failed.", user.Id);
            return View(model);
        }

        return await StartEmailOtpAsync(user, returnUrl);
    }

    [HttpGet]
    public IActionResult GoogleLogin(string? returnUrl = null, bool isRegister = false)
    {
        if (!IsGoogleConfigured())
        {
            TempData["AuthError"] = "Google sign-in is not configured yet.";
            return RedirectToAction(isRegister ? nameof(Register) : nameof(Login), new { returnUrl });
        }

        var callbackUrl = Url.Action(nameof(GoogleCallback), "Account", new { returnUrl });
        var properties = _signIn.ConfigureExternalAuthenticationProperties("Google", callbackUrl!);
        return Challenge(properties, "Google");
    }

    [HttpGet]
    public async Task<IActionResult> GoogleCallback(string? returnUrl = null)
    {
        var info = await _signIn.GetExternalLoginInfoAsync();
        if (info is null)
        {
            TempData["AuthError"] = "Google sign-in could not be completed. Please try again.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

        var user = await _users.FindByLoginAsync(info.LoginProvider, info.ProviderKey);
        var createdNewUser = false;
        if (user is null)
        {
            var email = info.Principal.FindFirstValue(ClaimTypes.Email);
            var emailVerified = bool.TryParse(info.Principal.FindFirstValue("email_verified"), out var verified) && verified;
            if (string.IsNullOrWhiteSpace(email) || !emailVerified)
            {
                TempData["AuthError"] = "Google must provide a verified email address to continue.";
                return RedirectToAction(nameof(Login), new { returnUrl });
            }

            user = await _users.FindByEmailAsync(email);
            if (user is null)
            {
                var fullName = info.Principal.FindFirstValue(ClaimTypes.Name);
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    FullName = string.IsNullOrWhiteSpace(fullName) ? email : fullName
                };

                var createResult = await _users.CreateAsync(user);
                if (!createResult.Succeeded)
                {
                    _logger.LogWarning("Google account creation failed: {Errors}", string.Join("; ", createResult.Errors.Select(error => error.Code)));
                    TempData["AuthError"] = "A RESQNET account could not be created for this Google account.";
                    return RedirectToAction(nameof(Login), new { returnUrl });
                }
                createdNewUser = true;

                var roleResult = await _users.AddToRoleAsync(user, "RescueTeam");
                if (!roleResult.Succeeded)
                {
                    _logger.LogError("Could not assign RescueTeam role to Google user {UserId}: {Errors}",
                        user.Id, string.Join("; ", roleResult.Errors.Select(error => error.Code)));
                    await DeleteUnlinkedUserAsync(user);
                    TempData["AuthError"] = "A RESQNET account could not be assigned the required role.";
                    return RedirectToAction(nameof(Login), new { returnUrl });
                }
            }
            else if (!user.EmailConfirmed)
            {
                user.EmailConfirmed = true;
                var updateResult = await _users.UpdateAsync(user);
                if (!updateResult.Succeeded)
                {
                    TempData["AuthError"] = "Your RESQNET account could not be verified.";
                    return RedirectToAction(nameof(Login), new { returnUrl });
                }
            }

            var loginResult = await _users.AddLoginAsync(user, info);
            if (!loginResult.Succeeded)
            {
                _logger.LogWarning("Could not link Google login to user {UserId}: {Errors}",
                    user.Id, string.Join("; ", loginResult.Errors.Select(error => error.Code)));
                if (createdNewUser) await DeleteUnlinkedUserAsync(user);
                TempData["AuthError"] = "This Google account could not be linked to your RESQNET account.";
                return RedirectToAction(nameof(Login), new { returnUrl });
            }
        }

        if (await _users.IsLockedOutAsync(user))
        {
            TempData["AuthError"] = "This account is locked. Please contact an administrator.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        return await StartEmailOtpAsync(user, returnUrl);
    }

    [HttpGet]
    public async Task<IActionResult> VerifyOtp()
    {
        var pendingOtp = await GetPendingOtpAsync();
        if (pendingOtp is null) return RedirectToAction(nameof(Login));

        SetOtpViewData(pendingOtp.User);
        ViewBag.OtpSentMessage = TempData["OtpSent"];
        return View(new VerifyEmailOtpViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyOtp(VerifyEmailOtpViewModel model)
    {
        var pendingOtp = await GetPendingOtpAsync();
        if (pendingOtp is null) return RedirectToAction(nameof(Login));

        SetOtpViewData(pendingOtp.User);
        if (!ModelState.IsValid) return View(model);

        var result = await _emailOtp.VerifyAsync(pendingOtp.ChallengeId, pendingOtp.User.Id, model.Code);
        if (result != EmailOtpVerificationResult.Verified)
        {
            if (result is EmailOtpVerificationResult.Expired or EmailOtpVerificationResult.AttemptsExceeded)
            {
                await HttpContext.SignOutAsync(EmailOtpDefaults.AuthenticationScheme);
                ModelState.AddModelError("", result == EmailOtpVerificationResult.Expired
                    ? "This verification code has expired. Sign in again to request a new code."
                    : "Too many incorrect codes. Sign in again to request a new code.");
            }
            else
            {
                ModelState.AddModelError("", "The verification code is incorrect.");
            }

            return View(model);
        }

        if (!pendingOtp.User.EmailConfirmed)
        {
            pendingOtp.User.EmailConfirmed = true;
            var updateResult = await _users.UpdateAsync(pendingOtp.User);
            if (!updateResult.Succeeded)
            {
                _logger.LogError("Could not confirm the email address for user {UserId}: {Errors}",
                    pendingOtp.User.Id, string.Join("; ", updateResult.Errors.Select(error => error.Code)));
                await HttpContext.SignOutAsync(EmailOtpDefaults.AuthenticationScheme);
                TempData["AuthError"] = "Your email could not be verified. Please sign in again.";
                return RedirectToAction(nameof(Login));
            }
        }

        var returnUrl = GetReturnUrl(pendingOtp.Properties);
        var rememberMe = pendingOtp.Properties.Items.TryGetValue(EmailOtpDefaults.RememberMeProperty, out var remember)
            && bool.TryParse(remember, out var shouldRemember)
            && shouldRemember;

        await HttpContext.SignOutAsync(EmailOtpDefaults.AuthenticationScheme);
        await _signIn.SignInAsync(pendingOtp.User, isPersistent: rememberMe);
        return RedirectToLocal(returnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendOtp()
    {
        var pendingOtp = await GetPendingOtpAsync();
        if (pendingOtp is null) return RedirectToAction(nameof(Login));

        var returnUrl = GetReturnUrl(pendingOtp.Properties);
        var rememberMe = pendingOtp.Properties.Items.TryGetValue(EmailOtpDefaults.RememberMeProperty, out var remember)
            && bool.TryParse(remember, out var shouldRemember)
            && shouldRemember;

        try
        {
            await SendEmailOtpAndCreatePendingSessionAsync(pendingOtp.User, returnUrl, rememberMe);
            TempData["OtpSent"] = $"A new verification code was sent to {MaskEmail(pendingOtp.User.Email!)}.";
            return RedirectToAction(nameof(VerifyOtp));
        }
        catch (OtpRequestTooSoonException)
        {
            SetOtpViewData(pendingOtp.User);
            ModelState.AddModelError("", "Please wait one minute between verification code requests.");
            return View(nameof(VerifyOtp), new VerifyEmailOtpViewModel());
        }
        catch (EmailDeliveryException ex)
        {
            _logger.LogError(ex, "Unable to resend the sign-in code for user {UserId}", pendingOtp.User.Id);
            await HttpContext.SignOutAsync(EmailOtpDefaults.AuthenticationScheme);
            TempData["AuthError"] = "The verification email could not be delivered. Please try again later or contact the administrator.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelOtp()
    {
        var pendingOtp = await GetPendingOtpAsync();
        var returnUrl = pendingOtp is null ? null : GetReturnUrl(pendingOtp.Properties);
        await HttpContext.SignOutAsync(EmailOtpDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login), new { returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    { await _signIn.SignOutAsync(); return RedirectToAction("Index", "Home"); }

    [HttpGet]
    public IActionResult AccessDenied() => View();

    private bool IsGoogleConfigured() =>
        !string.IsNullOrWhiteSpace(_configuration["Authentication:Google:ClientId"]) &&
        !string.IsNullOrWhiteSpace(_configuration["Authentication:Google:ClientSecret"]);

    private void SetAuthViewData(string? returnUrl)
    {
        ViewBag.ReturnUrl = returnUrl;
        ViewBag.GoogleConfigured = IsGoogleConfigured();
        if (TempData["AuthError"] is string error) ModelState.AddModelError("", error);
    }

    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError("", error.Description);
    }

    private async Task DeleteUnlinkedUserAsync(ApplicationUser user)
    {
        var result = await _users.DeleteAsync(user);
        if (!result.Succeeded)
            _logger.LogError("Could not remove unlinked Google user {UserId}.", user.Id);
    }

    private IActionResult RedirectToLocal(string? returnUrl) =>
        Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction("Index", "Home");

    private async Task<IActionResult> StartEmailOtpAsync(ApplicationUser user, string? returnUrl)
    {
        try
        {
            await _signIn.SignOutAsync();
            await SendEmailOtpAndCreatePendingSessionAsync(user, returnUrl, rememberMe: true);
            TempData["OtpSent"] = $"A verification code has been sent to {MaskEmail(user.Email!)}.";
            return RedirectToAction(nameof(VerifyOtp));
        }
        catch (OtpRequestTooSoonException)
        {
            TempData["AuthError"] = "A verification code was sent recently. Please wait one minute before trying again.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }
        catch (EmailDeliveryException ex)
        {
            _logger.LogError(ex, "Unable to send a sign-in code for user {UserId}", user.Id);
            TempData["AuthError"] = "The verification email could not be delivered. Please try again later or contact the administrator.";
            return RedirectToAction(nameof(Login), new { returnUrl });
        }
    }

    private async Task SendEmailOtpAndCreatePendingSessionAsync(
        ApplicationUser user,
        string? returnUrl,
        bool rememberMe)
    {
        var challenge = await _emailOtp.IssueAndSendAsync(user);
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(EmailOtpDefaults.ChallengeIdClaim, challenge.Id.ToString("N"))
        };
        var identity = new ClaimsIdentity(claims, EmailOtpDefaults.AuthenticationScheme);
        var properties = new AuthenticationProperties
        {
            IsPersistent = false,
            ExpiresUtc = challenge.ExpiresAtUtc
        };
        properties.Items[EmailOtpDefaults.ReturnUrlProperty] = Url.IsLocalUrl(returnUrl) ? returnUrl! : string.Empty;
        properties.Items[EmailOtpDefaults.RememberMeProperty] = rememberMe.ToString();

        await HttpContext.SignInAsync(
            EmailOtpDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            properties);
    }

    private async Task<PendingOtp?> GetPendingOtpAsync()
    {
        var result = await HttpContext.AuthenticateAsync(EmailOtpDefaults.AuthenticationScheme);
        var userId = result.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var challengeClaim = result.Principal?.FindFirstValue(EmailOtpDefaults.ChallengeIdClaim);
        if (!result.Succeeded || string.IsNullOrWhiteSpace(userId) ||
            !Guid.TryParse(challengeClaim, out var challengeId))
        {
            await HttpContext.SignOutAsync(EmailOtpDefaults.AuthenticationScheme);
            TempData["AuthError"] = "Your verification session expired. Please sign in again.";
            return null;
        }

        var user = await _users.FindByIdAsync(userId);
        if (user is null)
        {
            await HttpContext.SignOutAsync(EmailOtpDefaults.AuthenticationScheme);
            TempData["AuthError"] = "The account for this verification session could not be found.";
            return null;
        }

        return new PendingOtp(user, challengeId, result.Properties!);
    }

    private static string? GetReturnUrl(AuthenticationProperties properties) =>
        properties.Items.TryGetValue(EmailOtpDefaults.ReturnUrlProperty, out var returnUrl) &&
        !string.IsNullOrWhiteSpace(returnUrl)
            ? returnUrl
            : null;

    private void SetOtpViewData(ApplicationUser user) =>
        ViewBag.MaskedEmail = MaskEmail(user.Email ?? string.Empty);

    private static string MaskEmail(string email)
    {
        var atIndex = email.IndexOf('@');
        return atIndex <= 0 ? "your email address" : $"{email[0]}***{email[atIndex..]}";
    }

    private sealed record PendingOtp(
        ApplicationUser User,
        Guid ChallengeId,
        AuthenticationProperties Properties);
}
