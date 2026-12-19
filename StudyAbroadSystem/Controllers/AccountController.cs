using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using StudyAbroadSystem.Data;
using StudyAbroadSystem.Models;
using StudyAbroadSystem.Services;
using StudyAbroadSystem.ViewModels;
namespace StudyAbroadSystem.Controllers;

[EnableRateLimiting("account")]
public class AccountController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn,
    RoleManager<IdentityRole> roles, ApplicationDbContext db, IEmailSender email,
    IConfiguration configuration, ILogger<AccountController> logger) : Controller
{
    private const int CooldownSeconds = 60;
    private const int MaximumAttempts = 5;
    private Uri? PublicOrigin => Uri.TryCreate(configuration["App:PublicOrigin"], UriKind.Absolute, out var origin)
        && origin.Scheme == Uri.UriSchemeHttps && origin.AbsolutePath == "/" && string.IsNullOrEmpty(origin.Query)
        && string.IsNullOrEmpty(origin.Fragment) && string.IsNullOrEmpty(origin.UserInfo) ? origin : null;
    private bool EmailAvailable => email.IsConfigured && PublicOrigin is not null;
    private static string Encode(string value) => WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(value));
    private static string Decode(string value) => Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(value));
    private string BuildLink(string action, string userId, string token, int version)
    {
        var path = Url.Action(action, "Account", new { userId, token, version }) ?? throw new InvalidOperationException("Unable to generate an account link.");
        return new Uri(PublicOrigin ?? throw new InvalidOperationException("Public origin is not configured."), path).AbsoluteUri;
    }
    private async Task SendQuietly(string recipient, string subject, string link)
    {
        try { await email.SendAsync(recipient, subject, $"Open this link to continue: {link}"); }
        catch (Exception ex) { logger.LogWarning("Account email delivery failed: {ErrorType}", ex.GetType().Name); }
    }
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        Response.Headers["Cache-Control"] = "no-store";
        Response.Headers["Referrer-Policy"] = "no-referrer";
        base.OnActionExecuting(context);
    }
    [HttpGet] public IActionResult Register() => View(new RegisterModel());
    [HttpPost] public async Task<IActionResult> Register(RegisterModel model)
    {
        if (!ModelState.IsValid) return View(model);
        if (!EmailAvailable || !await roles.RoleExistsAsync(AppRoles.Student))
        {
            ModelState.AddModelError("", "Registration is unavailable because account services are not configured.");
            return View(model);
        }
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var user = new ApplicationUser { UserName = model.Email, Email = model.Email, VerificationLastSentUnix = now, VerificationVersion = 1 };
        await using (var transaction = await db.Database.BeginTransactionAsync())
        {
            var result = await users.CreateAsync(user, model.Password);
            if (!result.Succeeded)
            {
                if (result.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName")) return RedirectToAction(nameof(CheckEmail));
                foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
                return View(model);
            }
            var roleResult = await users.AddToRoleAsync(user, AppRoles.Student);
            if (!roleResult.Succeeded) { ModelState.AddModelError("", "Registration is temporarily unavailable."); return View(model); }
            await transaction.CommitAsync();
        }
        var token = Encode(await users.GenerateEmailConfirmationTokenAsync(user));
        await SendQuietly(model.Email, "Confirm your StudyAbroad account", BuildLink(nameof(ConfirmEmail), user.Id, token, user.VerificationVersion));
        return RedirectToAction(nameof(CheckEmail));
    }
    [HttpGet] public IActionResult CheckEmail() => View();
    [HttpGet] public IActionResult ResendConfirmation() => View(new EmailRequestModel());
    [HttpPost] public async Task<IActionResult> ResendConfirmation(EmailRequestModel model)
    {
        if (!ModelState.IsValid) return View(model);
        if (EmailAvailable)
        {
            var user = await users.FindByEmailAsync(model.Email);
            if (user is not null)
            {
                var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                int? version = null;
                await using (var transaction = await db.Database.BeginTransactionAsync())
                {
                    var changed = await db.Users.Where(x => x.Id == user.Id && !x.EmailConfirmed && x.VerificationLastSentUnix <= now - CooldownSeconds && x.VerificationVersion < int.MaxValue)
                        .ExecuteUpdateAsync(s => s.SetProperty(x => x.VerificationLastSentUnix, now).SetProperty(x => x.VerificationVersion, x => x.VerificationVersion + 1).SetProperty(x => x.VerificationAttempts, 0));
                    if (changed == 1)
                        version = await db.Users.AsNoTracking().Where(x => x.Id == user.Id).Select(x => x.VerificationVersion).SingleAsync();
                    await transaction.CommitAsync();
                }
                if (version.HasValue)
                {
                    var token = Encode(await users.GenerateEmailConfirmationTokenAsync(user));
                    await SendQuietly(model.Email, "Confirm your StudyAbroad account", BuildLink(nameof(ConfirmEmail), user.Id, token, version.Value));
                }
            }
        }
        return RedirectToAction(nameof(CheckEmail));
    }
    [HttpGet] public IActionResult ConfirmEmail(string? userId, string? token, int version)
    {
        if (string.IsNullOrEmpty(userId) || userId.Length > 450 || string.IsNullOrEmpty(token) || token.Length > 4096 || version < 1) return View("ConfirmationFailed");
        return View(new TokenLinkModel { UserId = userId, Token = token, Version = version });
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> ConfirmEmail(TokenLinkModel model)
    {
        if (!ModelState.IsValid) return View("ConfirmationFailed");
        await using var transaction = await db.Database.BeginTransactionAsync();
        var changed = await db.Users.Where(x => x.Id == model.UserId && !x.EmailConfirmed && x.VerificationVersion == model.Version && x.VerificationAttempts < MaximumAttempts)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.VerificationAttempts, x => x.VerificationAttempts + 1));
        if (changed != 1) return View("ConfirmationFailed");
        var user = await users.FindByIdAsync(model.UserId);
        IdentityResult result;
        try { result = user is null ? IdentityResult.Failed() : await users.ConfirmEmailAsync(user, Decode(model.Token)); }
        catch (FormatException) { result = IdentityResult.Failed(); }
        await transaction.CommitAsync();
        return View(result.Succeeded ? "Confirmed" : "ConfirmationFailed");
    }
    [HttpGet] public IActionResult ForgotPassword() => View(new EmailRequestModel());
    [HttpPost] public async Task<IActionResult> ForgotPassword(EmailRequestModel model)
    {
        if (!ModelState.IsValid) return View(model);
        if (EmailAvailable)
        {
            var user = await users.FindByEmailAsync(model.Email);
            if (user is not null)
            {
                var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                int? version = null;
                await using (var transaction = await db.Database.BeginTransactionAsync())
                {
                    var changed = await db.Users.Where(x => x.Id == user.Id && x.EmailConfirmed && x.ResetLastSentUnix <= now - CooldownSeconds && x.ResetVersion < int.MaxValue)
                        .ExecuteUpdateAsync(s => s.SetProperty(x => x.ResetLastSentUnix, now).SetProperty(x => x.ResetVersion, x => x.ResetVersion + 1).SetProperty(x => x.ResetAttempts, 0));
                    if (changed == 1)
                        version = await db.Users.AsNoTracking().Where(x => x.Id == user.Id).Select(x => x.ResetVersion).SingleAsync();
                    await transaction.CommitAsync();
                }
                if (version.HasValue)
                {
                    var token = Encode(await users.GeneratePasswordResetTokenAsync(user));
                    await SendQuietly(model.Email, "Reset your StudyAbroad password", BuildLink(nameof(ResetPassword), user.Id, token, version.Value));
                }
            }
        }
        return RedirectToAction(nameof(RecoveryRequested));
    }
    [HttpGet] public IActionResult RecoveryRequested() => View();
    [HttpGet] public IActionResult ResetPassword(string? userId, string? token, int version)
    {
        if (string.IsNullOrEmpty(userId) || userId.Length > 450 || string.IsNullOrEmpty(token) || token.Length > 4096 || version < 1) return View("ResetFailed");
        return View(new ResetPasswordModel { UserId = userId, Token = token, Version = version });
    }
    [HttpPost, ValidateAntiForgeryToken] public async Task<IActionResult> ResetPassword(ResetPasswordModel model)
    {
        if (!ModelState.IsValid) return View(model);
        await using var transaction = await db.Database.BeginTransactionAsync();
        var changed = await db.Users.Where(x => x.Id == model.UserId && x.EmailConfirmed && x.ResetVersion == model.Version && x.ResetAttempts < MaximumAttempts)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.ResetAttempts, x => x.ResetAttempts + 1));
        if (changed != 1) return View("ResetFailed");
        var user = await users.FindByIdAsync(model.UserId);
        IdentityResult result;
        try { result = user is null ? IdentityResult.Failed() : await users.ResetPasswordAsync(user, Decode(model.Token), model.Password); }
        catch (FormatException) { result = IdentityResult.Failed(); }
        await transaction.CommitAsync();
        return View(result.Succeeded ? "ResetComplete" : "ResetFailed");
    }
    [HttpGet] public IActionResult Login(string? returnUrl = null) => View(new LoginModel { ReturnUrl = returnUrl });
    [HttpPost] public async Task<IActionResult> Login(LoginModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var result = await signIn.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded) return LocalRedirect(Url.IsLocalUrl(model.ReturnUrl) ? model.ReturnUrl! : Url.Action("Index", "Home")!);
        ModelState.AddModelError("", "Unable to sign in. Check your details and email confirmation, or try again later.");
        return View(model);
    }
    [HttpPost] public async Task<IActionResult> Logout() { await signIn.SignOutAsync(); return RedirectToAction("Index", "Home"); }
}
