using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Nahda.Api.Models;
using Nahda.Domain.Enums;
using Nahda.Infrastructure.Identity;
using Nahda.Infrastructure.Persistence;
using Xunit;

namespace Nahda.Tests;

public sealed class AuthenticationApiIntegrationTests
{
    private static readonly JsonSerializerOptions ApiJsonOptions = CreateApiJsonOptions();

    [Fact]
    public async Task Registration_uses_the_same_response_for_new_and_existing_phone_numbers()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        await EnsureDatabaseCreatedAsync(factory);

        var payload = new
        {
            phoneNumber = "+218 91 123 4567",
            password = "StrongPassword1!",
            fullName = "مستخدم تجريبي",
            accountType = "YoungMan"
        };

        var first = await client.PostAsJsonAsync("/api/v1/auth/register", payload);
        var firstBody = await first.Content.ReadAsStringAsync();
        var duplicate = await client.PostAsJsonAsync("/api/v1/auth/register", payload);
        var duplicateBody = await duplicate.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Accepted, first.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, duplicate.StatusCode);
        Assert.Equal(firstBody, duplicateBody);

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<NahdaDbContext>();
        var user = await database.Users.SingleAsync();
        Assert.Equal("+218911234567", user.PhoneNumber);
        Assert.Equal("+218911234567", user.NormalizedPhoneNumber);
        Assert.False(user.PhoneNumberConfirmed);
        Assert.Equal(AccountType.YoungMan, user.AccountType);
    }

    [Fact]
    public async Task Login_me_refresh_rotation_and_logout_work_with_persisted_refresh_hashes()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        await EnsureDatabaseCreatedAsync(factory);

        var registration = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            phoneNumber = "0911234567",
            password = "StrongPassword1!",
            fullName = "مستخدم تجريبي",
            accountType = "Guardian"
        });
        Assert.Equal(HttpStatusCode.Accepted, registration.StatusCode);

        var anonymousMe = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousMe.StatusCode);

        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            phoneNumber = "+218911234567",
            password = "StrongPassword1!"
        });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var loginSession = await login.Content.ReadFromJsonAsync<AuthSessionResponse>(ApiJsonOptions);
        Assert.NotNull(loginSession);
        var setCookie = Assert.Single(login.Headers.GetValues("Set-Cookie"));
        Assert.True(setCookie.Contains("HttpOnly", StringComparison.OrdinalIgnoreCase));
        Assert.True(setCookie.Contains("Secure", StringComparison.OrdinalIgnoreCase));
        Assert.True(setCookie.Contains("SameSite=Strict", StringComparison.OrdinalIgnoreCase));
        Assert.True(setCookie.Contains("Path=/", StringComparison.OrdinalIgnoreCase));
        var originalCookie = GetRefreshCookie(login);
        var originalRawToken = originalCookie[(originalCookie.IndexOf('=') + 1)..];
        var loginBody = await login.Content.ReadAsStringAsync();
        Assert.DoesNotContain(originalRawToken, loginBody, StringComparison.Ordinal);

        var authenticatedMe = await GetMeAsync(client, loginSession.AccessToken);
        Assert.Equal(HttpStatusCode.OK, authenticatedMe.StatusCode);

        var refresh = await PostRefreshAsync(client, originalCookie);
        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
        var refreshedSession = await refresh.Content.ReadFromJsonAsync<AuthSessionResponse>(ApiJsonOptions);
        Assert.NotNull(refreshedSession);
        var rotatedCookie = GetRefreshCookie(refresh);
        Assert.NotEqual(originalCookie, rotatedCookie);

        var replay = await PostRefreshAsync(client, originalCookie);
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);

        using var logoutRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout");
        logoutRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", refreshedSession.AccessToken);
        logoutRequest.Headers.TryAddWithoutValidation("Cookie", rotatedCookie);
        var logout = await client.SendAsync(logoutRequest);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        var afterLogout = await PostRefreshAsync(client, rotatedCookie);
        Assert.Equal(HttpStatusCode.Unauthorized, afterLogout.StatusCode);

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<NahdaDbContext>();
        var tokens = await database.RefreshTokens.OrderBy(token => token.CreatedAt).ToListAsync();
        Assert.Equal(2, tokens.Count);
        Assert.All(tokens, token => Assert.NotNull(token.RevokedAt));
        Assert.All(tokens, token => Assert.Equal(64, token.TokenHash.Length));
        var originalToken = Assert.Single(tokens.Where(token => token.TokenHash == HashToken(originalRawToken)));
        var replacementToken = Assert.Single(tokens.Where(token => token.TokenHash == HashToken(rotatedCookie[(rotatedCookie.IndexOf('=') + 1)..])));
        Assert.Equal(replacementToken.Id, originalToken.ReplacedByTokenId);
    }

    private static JsonSerializerOptions CreateApiJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false));
        return options;
    }

    private static async Task EnsureDatabaseCreatedAsync(AuthApiFactory factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<NahdaDbContext>();
        await database.Database.EnsureCreatedAsync();
    }

    private static Task<HttpResponseMessage> GetMeAsync(HttpClient client, string accessToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client.SendAsync(request);
    }

    private static Task<HttpResponseMessage> PostRefreshAsync(HttpClient client, string cookie)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        request.Headers.TryAddWithoutValidation("Cookie", cookie);
        return client.SendAsync(request);
    }

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string GetRefreshCookie(HttpResponseMessage response)
    {
        Assert.True(response.Headers.TryGetValues("Set-Cookie", out var values));
        var cookie = Assert.Single(values!).Split(';', 2)[0];
        Assert.StartsWith("__Host-nahda-refresh=", cookie, StringComparison.Ordinal);
        return cookie;
    }

    private sealed class AuthApiFactory : WebApplicationFactory<Program>
    {
        private readonly SqliteConnection _connection = new("Data Source=:memory:");
        private readonly Dictionary<string, string?> _previousEnvironmentValues = new(StringComparer.Ordinal);

        public AuthApiFactory()
        {
            _connection.Open();

            var testSettings = new Dictionary<string, string>
            {
                ["Authentication__Jwt__SigningKey"] = "test-signing-key-that-is-at-least-32-bytes-long",
                ["Authentication__Jwt__Issuer"] = "Nahda.Api.Tests",
                ["Authentication__Jwt__Audience"] = "Nahda.Tests",
                ["Authentication__Jwt__AccessTokenMinutes"] = "15",
                ["Authentication__Jwt__RefreshTokenDays"] = "14"
            };

            foreach (var (key, value) in testSettings)
            {
                _previousEnvironmentValues[key] = Environment.GetEnvironmentVariable(key);
                Environment.SetEnvironmentVariable(key, value);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _connection.Dispose();
                foreach (var (key, value) in _previousEnvironmentValues)
                    Environment.SetEnvironmentVariable(key, value);
            }

            base.Dispose(disposing);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<NahdaDbContext>>();
                services.RemoveAll<DbContextOptions>();
                services.RemoveAll<NahdaDbContext>();
                services.AddSingleton(_connection);
                services.AddDbContext<NahdaDbContext>((_, options) => options.UseSqlite(_connection));
            });
        }
    }
}
