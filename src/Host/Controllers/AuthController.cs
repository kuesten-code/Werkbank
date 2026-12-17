using System.Security.Claims;
using System.Text.Json;
using Kuestencode.Werkbank.Host.Data;
using Kuestencode.Werkbank.Host.Models;
using Kuestencode.Werkbank.Host.Services;
using Kuestencode.Werkbank.Host.Services.Localization;
using Kuestencode.Werkbank.Host.Auth;
using Kuestencode.Shared.UI.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Kuestencode.Werkbank.Host.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IPasswordResetService _passwordResetService;
    private readonly IAuthService _authService;
    private readonly ITotpService _totpService;
    private readonly IPasswordService _passwordService;
    private readonly HostDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IUiLanguageService _uiLanguages;

    public AuthController(
        IPasswordResetService passwordResetService,
        IAuthService authService,
        ITotpService totpService,
        IPasswordService passwordService,
        HostDbContext context,
        IConfiguration configuration,
        IJwtTokenService jwtTokenService,
        IUiLanguageService uiLanguages)
    {
        _passwordResetService = passwordResetService;
        _authService = authService;
        _totpService = totpService;
        _passwordService = passwordService;
        _context = context;
        _configuration = configuration;
        _jwtTokenService = jwtTokenService;
        _uiLanguages = uiLanguages;
    }

    [HttpPost("login")]
    [EnableRateLimiting(AuthRateLimit.PolicyName)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var result = await _authService.LoginAsync(request.Email, request.Password);

        if (!result.Success)
        {
            return Unauthorized(new
            {
                error = result.Error,
                remainingAttempts = result.RemainingAttempts,
                lockedForMinutes = result.LockedForMinutes
            });
        }

        if (result.RequiresMfa)
            return Ok(new { requiresMfa = true, mfaToken = result.MfaToken });

        await SignInAsync(result.User!, result.Token!, request.RememberMe);

        return Ok(new
        {
            token = result.Token,
            user = new
            {
                id = result.User!.Id,
                displayName = result.User.DisplayName,
                role = (int)result.User.Role
            }
        });
    }

    [HttpPost("login/mfa")]
    [EnableRateLimiting(AuthRateLimit.PolicyName)]
    public async Task<IActionResult> LoginMfa([FromBody] MfaLoginRequest request)
    {
        var principal = _jwtTokenService.ValidateMfaToken(request.MfaToken);
        if (principal == null)
            return Unauthorized(new { error = "Ungültiger oder abgelaufener MFA-Token." });

        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userId, out var id))
            return Unauthorized(new { error = "Ungültiger Token." });

        var member = await _context.TeamMembers.FirstOrDefaultAsync(m => m.Id == id && m.IsActive);
        if (member == null || !member.MfaEnabled || member.IsLockedByAdmin)
            return Unauthorized(new { error = "Ungültiger Token." });

        if (member.LockoutUntil > DateTime.UtcNow)
            return Unauthorized(new { error = "Account vorübergehend gesperrt. Bitte warten." });

        var code = request.Code.Trim();
        bool valid;

        if (request.IsRecoveryCode)
        {
            valid = _totpService.VerifyAndConsumeRecoveryCode(member, code);
            if (valid)
                await _context.SaveChangesAsync();
        }
        else
        {
            valid = string.IsNullOrEmpty(member.TotpSecret)
                ? false
                : _totpService.VerifyCode(member.TotpSecret, code);
        }

        if (!valid)
        {
            var failure = await _authService.RecordFailedSecondFactorAsync(member);
            return Unauthorized(new { error = failure.LockedForMinutes.HasValue ? failure.Error : "Ungültiger Code." });
        }

        member.FailedLoginAttempts = 0;
        await _context.SaveChangesAsync();

        var token = _jwtTokenService.GenerateToken(member);
        await SignInAsync(member, token, false);

        return Ok(new
        {
            token,
            user = new
            {
                id = member.Id,
                displayName = member.DisplayName,
                role = (int)member.Role
            }
        });
    }

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        AuthCookie.Delete(Response);
        return Ok(new { message = "Logged out successfully" });
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetCurrentUser()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (userId == Guid.Empty.ToString())
        {
            return Ok(new
            {
                id = Guid.Empty,
                displayName = "Admin",
                role = (int)UserRole.Admin,
                authEnabled = false
            });
        }

        var member = await _authService.GetCurrentUserAsync(userId);
        if (member == null)
            return Unauthorized();

        return Ok(new
        {
            id = member.Id,
            displayName = member.DisplayName,
            role = (int)member.Role,
            authEnabled = true
        });
    }

    [HttpGet("totp/setup")]
    public IActionResult TotpSetup()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var email = User.FindFirstValue(ClaimTypes.Email) ?? userId ?? "user";

        var secret = _totpService.GenerateSecret();
        var issuer = _configuration["Jwt:Issuer"] ?? "KuestencodeWerkbank";
        var qrSvg = _totpService.GetQrCodeSvg(secret, email, issuer);

        return Ok(new { secret, qrSvg });
    }

    [HttpPost("totp/enable")]
    public async Task<IActionResult> TotpEnable([FromBody] TotpEnableRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userId, out var id))
            return Unauthorized();

        var member = await _context.TeamMembers.FirstOrDefaultAsync(m => m.Id == id && m.IsActive);
        if (member == null)
            return Unauthorized();

        if (!_totpService.VerifyCode(request.Secret, request.Code))
            return BadRequest(new { error = "Ungültiger Code. Bitte erneut versuchen." });

        var recoveryCodes = _totpService.GenerateRecoveryCodes();
        var hashedCodes = recoveryCodes
            .Select(c => _totpService.HashRecoveryCode(c))
            .ToList();

        member.TotpSecret = request.Secret;
        member.MfaEnabled = true;
        member.MfaRecoveryCodes = JsonSerializer.Serialize(hashedCodes);
        await _context.SaveChangesAsync();

        return Ok(new { recoveryCodes });
    }

    [HttpPost("totp/disable")]
    public async Task<IActionResult> TotpDisable([FromBody] TotpDisableRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userId, out var id))
            return Unauthorized();

        var member = await _context.TeamMembers.FirstOrDefaultAsync(m => m.Id == id && m.IsActive);
        if (member == null)
            return Unauthorized();

        if (string.IsNullOrEmpty(member.PasswordHash) ||
            !_passwordService.VerifyPassword(member.PasswordHash, request.Password))
            return BadRequest(new { error = "Falsches Passwort." });

        member.TotpSecret = null;
        member.MfaEnabled = false;
        member.MfaRecoveryCodes = null;
        await _context.SaveChangesAsync();

        return Ok(new { message = "MFA deaktiviert." });
    }

    [HttpPost("forgot-password")]
    [EnableRateLimiting(AuthRateLimit.PolicyName)]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
    {
        await _passwordResetService.RequestResetAsync(request.Email);
        return Ok(new { message = "Falls ein Account mit dieser E-Mail existiert, wurde ein Reset-Link gesendet." });
    }

    [HttpPost("reset-password")]
    [EnableRateLimiting(AuthRateLimit.PolicyName)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
    {
        try
        {
            await _passwordResetService.ResetPasswordAsync(request.Token, request.Password);
            return Ok(new { message = "Passwort wurde zurückgesetzt." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("reset/{token}/valid")]
    public async Task<IActionResult> ValidateResetToken(string token)
    {
        var member = await _passwordResetService.ValidateResetTokenAsync(token);
        if (member == null)
            return Ok(new { valid = false });

        return Ok(new { valid = true, displayName = member.DisplayName });
    }

    private async Task SignInAsync(TeamMember member, string token, bool rememberMe)
    {
        AuthCookie.Append(Response, token, TimeSpan.FromDays(rememberMe ? 30 : 7));

        // Jeder Login setzt das Sprach-Cookie neu und verlängert es: Ein veraltetes oder fremdes Cookie im Browser
        // darf einen englischsprachigen Benutzer nicht in der deutschen Oberfläche landen lassen
        if (await _uiLanguages.ResolveAsync(member) is { } culture)
        {
            CultureSwitch.AppendCookie(HttpContext, culture);
        }
    }
}

public class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public bool RememberMe { get; set; }
}

public class MfaLoginRequest
{
    public string MfaToken { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public bool IsRecoveryCode { get; set; }
}

public class TotpEnableRequest
{
    public string Secret { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
}

public class TotpDisableRequest
{
    public string Password { get; set; } = string.Empty;
}

public class ForgotPasswordRequest
{
    public string Email { get; set; } = string.Empty;
}

public class ResetPasswordRequest
{
    public string Token { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
