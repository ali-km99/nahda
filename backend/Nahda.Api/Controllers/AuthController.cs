using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Nahda.Api.Models;
using Nahda.Application.Authentication;

namespace Nahda.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(IAuthenticationService authentication) : ControllerBase
{
    private const string RefreshCookieName = "__Host-nahda-refresh";

    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-register")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var accepted = await authentication.RegisterAsync(new RegisterAccountCommand(
            request.PhoneNumber,
            request.Password,
            request.FullName,
            request.AccountType,
            GetClientInfo()));

        if (!accepted)
            return ApiProblem(StatusCodes.Status400BadRequest, "VALIDATION_ERROR", "بيانات التسجيل غير صالحة.");

        // Deliberately identical for new and already-registered phone numbers (OQ-02).
        return Accepted(new
        {
            message = "إذا كانت بيانات التسجيل صالحة، يمكنك محاولة تسجيل الدخول."
        });
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-login")]
    [ProducesResponseType(typeof(AuthSessionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var result = await authentication.LoginAsync(new LoginCommand(
            request.PhoneNumber,
            request.Password,
            GetClientInfo()));

        if (result.Outcome != AuthenticationOutcome.Success || result.Session is null)
            return AuthenticationProblem(result.Outcome);

        SetRefreshCookie(result.Session);
        return Ok(ToResponse(result.Session));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthSessionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh()
    {
        Request.Cookies.TryGetValue(RefreshCookieName, out var refreshToken);
        var result = await authentication.RefreshAsync(refreshToken, GetClientInfo());
        if (result.Outcome != AuthenticationOutcome.Success || result.Session is null)
        {
            DeleteRefreshCookie();
            return AuthenticationProblem(result.Outcome);
        }

        SetRefreshCookie(result.Session);
        return Ok(ToResponse(result.Session));
    }

    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout()
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
            return Unauthorized();

        Request.Cookies.TryGetValue(RefreshCookieName, out var refreshToken);
        await authentication.RevokeRefreshTokenAsync(userId, refreshToken);
        DeleteRefreshCookie();
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(AuthenticatedUser), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me()
    {
        if (!Guid.TryParse(User.FindFirstValue("sub"), out var userId))
            return Unauthorized();

        var user = await authentication.GetUserAsync(userId);
        return user is null ? NotFound() : Ok(user);
    }

    private AuthClientInfo GetClientInfo() => new(
        HttpContext.Connection.RemoteIpAddress?.ToString(),
        Request.Headers["User-Agent"].ToString());

    private void SetRefreshCookie(AuthSession session)
    {
        Response.Headers["Cache-Control"] = "no-store";
        Response.Headers["Pragma"] = "no-cache";
        Response.Cookies.Append(RefreshCookieName, session.RefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/",
            Expires = session.RefreshTokenExpiresAt,
            IsEssential = true
        });
    }

    private void DeleteRefreshCookie() => Response.Cookies.Delete(RefreshCookieName, new CookieOptions
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/",
        IsEssential = true
    });

    private static AuthSessionResponse ToResponse(AuthSession session) => new(
        session.User.UserId,
        session.User.PhoneNumber,
        session.User.FullName,
        session.User.AccountType,
        session.User.AccountStatus,
        session.AccessToken,
        session.AccessTokenExpiresAt);

    private IActionResult AuthenticationProblem(AuthenticationOutcome outcome) => outcome switch
    {
        AuthenticationOutcome.LockedOut => TooManyAttempts(),
        AuthenticationOutcome.AccountUnavailable => ApiProblem(
            StatusCodes.Status403Forbidden,
            "ACCOUNT_UNAVAILABLE",
            "تعذر تسجيل الدخول إلى هذا الحساب."),
        AuthenticationOutcome.InvalidRefreshToken => ApiProblem(
            StatusCodes.Status401Unauthorized,
            "INVALID_REFRESH_TOKEN",
            "انتهت الجلسة أو لم تعد صالحة. سجّل الدخول مجدداً."),
        _ => ApiProblem(
            StatusCodes.Status401Unauthorized,
            "INVALID_CREDENTIALS",
            "بيانات تسجيل الدخول غير صحيحة.")
    };

    private IActionResult TooManyAttempts()
    {
        Response.Headers["Retry-After"] = "900";
        return ApiProblem(
            StatusCodes.Status429TooManyRequests,
            "TOO_MANY_ATTEMPTS",
            "تجاوزت عدد محاولات الدخول المسموح بها. حاول لاحقاً.");
    }

    private ObjectResult ApiProblem(int status, string code, string detail)
    {
        var problem = new ProblemDetails
        {
            Status = status,
            Title = status switch
            {
                StatusCodes.Status401Unauthorized => "تعذر المصادقة",
                StatusCodes.Status403Forbidden => "الحساب غير متاح",
                StatusCodes.Status429TooManyRequests => "محاولات كثيرة",
                _ => "خطأ في البيانات"
            },
            Detail = detail
        };
        problem.Extensions["code"] = code;
        problem.Extensions["traceId"] = HttpContext.TraceIdentifier;
        return StatusCode(status, problem);
    }
}
