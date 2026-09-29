using System.Security.Cryptography;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin()));
var app = builder.Build();
app.UseCors();

var sessions = new List<Session>
{
    new("ses-1", "user-1", Hash("refresh-demo"), "Chrome on Windows", "127.0.0.1", null, DateTimeOffset.UtcNow.AddDays(30))
};
var events = new List<SecurityEvent>();

app.MapPost("/api/login", (LoginRequest input, HttpRequest request) =>
{
    var refreshToken = $"rt_{Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant()}";
    var session = new Session($"ses-{sessions.Count + 1}", "user-1", Hash(refreshToken), request.Headers.UserAgent.ToString(), request.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown", null, DateTimeOffset.UtcNow.AddDays(30));
    sessions.Add(session);
    events.Add(new("evt-login", "user-1", "login.succeeded", new { input.Email }, DateTimeOffset.UtcNow));
    return Results.Ok(new { accessToken = "demo-short-lived-jwt", refreshToken, session });
});

app.MapPost("/api/refresh", (RefreshRequest input) =>
{
    var session = sessions.FirstOrDefault(item => item.RefreshTokenHash == Hash(input.RefreshToken) && item.RevokedAt is null && item.ExpiresAt > DateTimeOffset.UtcNow);
    return session is null ? Results.Unauthorized() : Results.Ok(new { accessToken = "rotated-demo-short-lived-jwt" });
});

app.MapPost("/api/logout/{sessionId}", (string sessionId) =>
{
    var session = sessions.FirstOrDefault(item => item.Id == sessionId);
    if (session is null) return Results.NotFound();
    session.RevokedAt = DateTimeOffset.UtcNow;
    return Results.NoContent();
});

app.MapGet("/api/sessions", () => Results.Ok(sessions));
app.MapGet("/api/security-events", () => Results.Ok(events));
app.Run();

static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

class Session(string id, string userId, string refreshTokenHash, string userAgent, string ipAddress, DateTimeOffset? revokedAt, DateTimeOffset expiresAt)
{
    public string Id { get; } = id;
    public string UserId { get; } = userId;
    public string RefreshTokenHash { get; } = refreshTokenHash;
    public string UserAgent { get; } = userAgent;
    public string IpAddress { get; } = ipAddress;
    public DateTimeOffset? RevokedAt { get; set; } = revokedAt;
    public DateTimeOffset ExpiresAt { get; } = expiresAt;
}
record SecurityEvent(string Id, string UserId, string Type, object Metadata, DateTimeOffset CreatedAt);
record LoginRequest(string Email, string Password);
record RefreshRequest(string RefreshToken);
