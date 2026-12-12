using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Nahda.Api.Controllers;
using Nahda.Api.Models;
using Nahda.Application.Authentication;
using Nahda.Domain.Enums;
using Xunit;

namespace Nahda.Tests;

public sealed class AuthControllerTests
{
    [Fact]
    public async Task Register_returns_generic_accepted_response_without_tokens()
    {
        var controller = CreateController(new FakeAuthenticationService());

        var result = await controller.Register(new RegisterRequest
        {
            PhoneNumber = "+218911234567",
            Password = "StrongPassword1!",
            FullName = "مستخدم تجريبي",
            AccountType = AccountType.YoungMan
        });

        var accepted = Assert.IsType<AcceptedResult>(result);
        Assert.Equal(StatusCodes.Status202Accepted, accepted.StatusCode);
        Assert.NotNull(accepted.Value);
        var body = JsonSerializer.Serialize(accepted.Value);
        Assert.DoesNotContain("accessToken", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("refreshToken", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Login_returns_access_token_and_sets_secure_http_only_refresh_cookie()
    {
        var now = DateTimeOffset.UtcNow;
        var session = new AuthSession(
            new AuthenticatedUser(Guid.NewGuid(), "+218911234567", "مستخدم تجريبي", AccountType.YoungMan, AccountStatus.Active),
            "access-token-placeholder",
            now.AddMinutes(15),
            "refresh-token-placeholder",
            now.AddDays(14));
        var controller = CreateController(new FakeAuthenticationService
        {
            LoginResult = new AuthenticationResult(AuthenticationOutcome.Success, session)
        });

        var result = await controller.Login(new LoginRequest
        {
            PhoneNumber = "+218911234567",
            Password = "StrongPassword1!"
        });

        var response = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<AuthSessionResponse>(response.Value);
        Assert.Equal(session.AccessToken, body.AccessToken);
        Assert.DoesNotContain("refresh-token-placeholder", body.ToString(), StringComparison.Ordinal);

        var headers = controller.HttpContext.Response.Headers;
        var cookie = headers["Set-Cookie"].ToString();
        Assert.Equal("no-store", headers["Cache-Control"].ToString());
        Assert.Contains("__Host-nahda-refresh=refresh-token-placeholder", cookie, StringComparison.Ordinal);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Failed_login_uses_a_uniform_credentials_error()
    {
        var controller = CreateController(new FakeAuthenticationService
        {
            LoginResult = new AuthenticationResult(AuthenticationOutcome.InvalidCredentials)
        });

        var result = await controller.Login(new LoginRequest
        {
            PhoneNumber = "+218911234567",
            Password = "WrongPassword1!"
        });

        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, objectResult.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(objectResult.Value);
        Assert.Equal("INVALID_CREDENTIALS", problem.Extensions["code"]);
        Assert.Equal("بيانات تسجيل الدخول غير صحيحة.", problem.Detail);
    }

    private static AuthController CreateController(IAuthenticationService authentication)
    {
        var controller = new AuthController(authentication)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        return controller;
    }

    private sealed class FakeAuthenticationService : IAuthenticationService
    {
        public bool RegistrationAccepted { get; init; } = true;
        public AuthenticationResult LoginResult { get; init; } = new(AuthenticationOutcome.InvalidCredentials);
        public AuthenticationResult RefreshResult { get; init; } = new(AuthenticationOutcome.InvalidRefreshToken);

        public Task<bool> RegisterAsync(RegisterAccountCommand command) => Task.FromResult(RegistrationAccepted);
        public Task<AuthenticationResult> LoginAsync(LoginCommand command) => Task.FromResult(LoginResult);
        public Task<AuthenticationResult> RefreshAsync(string? refreshToken, AuthClientInfo clientInfo) => Task.FromResult(RefreshResult);
        public Task RevokeRefreshTokenAsync(Guid userId, string? refreshToken) => Task.CompletedTask;
        public Task<AuthenticatedUser?> GetUserAsync(Guid userId) => Task.FromResult<AuthenticatedUser?>(null);
    }
}
