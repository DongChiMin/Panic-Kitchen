using CloudinaryDotNet;
using GameBackend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.SignalR;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Security.Claims;
using System.Threading.RateLimiting;
using GameBackend.Infrastructure.Services;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddEnvironmentVariables();

builder.Services.AddSingleton<RecoveryEmailSender>();
builder.Services.AddSingleton<AccountRecoveryStore>();
builder.Services.AddHostedService(provider => provider.GetRequiredService<AccountRecoveryStore>());
builder.Services.AddSingleton<RecoveryEmailQueue>();
builder.Services.AddHostedService(provider => provider.GetRequiredService<RecoveryEmailQueue>());
builder.Services.AddScoped<AccountRecoveryService>();
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("account-recovery", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0,
            AutoReplenishment = true
        }));
    options.OnRejected = async (context, ct) =>
    {
        context.HttpContext.Response.StatusCode = 429;
        context.HttpContext.Response.Headers.RetryAfter = "60";
        await context.HttpContext.Response.WriteAsJsonAsync(new
        {
            message = "Too many requests. Please try again later.", retryAfterSeconds = 60
        }, ct);
    };
});

// Cloudinary
var cloudinaryAccount = new Account(
    builder.Configuration["CLOUDINARY_CLOUD_NAME"],
    builder.Configuration["CLOUDINARY_API_KEY"],
    builder.Configuration["CLOUDINARY_API_SECRET"]
);
builder.Services.AddSingleton(new Cloudinary(cloudinaryAccount));


builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = null;
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Thêm Cors cho phép tất cả truy cập
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.SetIsOriginAllowed(_ => true) 
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

builder.Services.AddScoped<GameBackend.Application.Interfaces.IAuthService, GameBackend.Infrastructure.Services.AuthService>();
builder.Services.AddScoped<GameBackend.Application.Interfaces.IJwtService, GameBackend.Infrastructure.Services.JwtService>();
builder.Services.AddScoped<GameBackend.Application.Interfaces.IFirebaseAuthService, GameBackend.Infrastructure.Services.FirebaseAuthService>();
builder.Services.AddScoped<GameBackend.Application.Interfaces.IRefreshTokenService, GameBackend.Infrastructure.Services.RefreshTokenService>();
builder.Services.AddSignalR(options => options.AddFilter(typeof(GameBackend.API.Hubs.CurrentLoginSessionFilter))).AddJsonProtocol(options =>
{
    options.PayloadSerializerOptions.PropertyNamingPolicy = null;
});
builder.Services.AddSingleton<GameBackend.Application.Interfaces.IPresenceTracker, GameBackend.Infrastructure.SignalR.PresenceTracker>();
builder.Services.AddScoped<GameBackend.Application.Interfaces.ILobbyService, GameBackend.Infrastructure.Services.LobbyService>();
builder.Services.AddScoped<GameBackend.Application.Interfaces.ILobbyInviteService, GameBackend.Infrastructure.Services.LobbyInviteService>();
builder.Services.AddScoped<GameBackend.Application.Interfaces.IJoinRequestService, GameBackend.Infrastructure.Services.JoinRequestService>();
builder.Services.AddHostedService<GameBackend.Infrastructure.Services.LobbyCleanupService>();
builder.Services.AddHostedService<GameBackend.Infrastructure.Services.AccountDeletionCleanupService>();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<GameDbContext>(options =>
    options.UseNpgsql(connectionString));

var jwtSecret = builder.Configuration["JWT_SECRET"] ?? builder.Configuration["Jwt:Secret"]
    ?? throw new InvalidOperationException("JWT secret is not configured");
var jwtIssuer = builder.Configuration["JWT_ISSUER"] ?? builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["JWT_AUDIENCE"] ?? builder.Configuration["Jwt:Audience"];

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var rawUserId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                var rawSessionId = context.Principal?.FindFirstValue("login_session");
                if (!Guid.TryParse(rawUserId, out var userId))
                {
                    context.Fail("Invalid user identity.");
                    return;
                }

                var db = context.HttpContext.RequestServices.GetRequiredService<GameDbContext>();
                if (!Guid.TryParse(rawSessionId, out var sessionId) ||
                    !await db.Users.AsNoTracking().AnyAsync(user => user.Id == userId && user.IsActive && user.CurrentLoginSessionId == sessionId))
                    context.Fail("Login session is no longer active.");
            },
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                // Nếu request gửi đến Hub và có token
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs/presence"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<GameDbContext>();
        db.Database.Migrate();
        Console.WriteLine("[Database] Migration applied successfully.");

        // Đồng bộ lại TotalStars = tổng sao tốt nhất mỗi stage (dữ liệu cũ từng cộng dồn theo lượt chơi
        // nên leaderboard lệch với số sao hiện trên danh sách level). Idempotent, chạy mỗi lần khởi động.
        var bestPerUser = db.UserProgresses
            .GroupBy(p => new { p.UserId, p.StageId })
            .Select(g => new { g.Key.UserId, Best = g.Max(p => p.StarCollected) })
            .AsEnumerable()
            .GroupBy(x => x.UserId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Best));
        int fixedUsers = 0;
        foreach (var user in db.Users)
        {
            int expected = bestPerUser.TryGetValue(user.Id, out var stars) ? stars : 0;
            if (user.TotalStars == expected) continue;
            user.TotalStars = expected;
            fixedUsers++;
        }
        if (fixedUsers > 0) db.SaveChanges();
        Console.WriteLine($"[Database] TotalStars recalculated, {fixedUsers} user(s) fixed.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[Database] Migration error: {ex.Message}");
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger(c => { c.SerializeAsV2 = true; });
    app.UseSwaggerUI();
}

app.UseCors("AllowAll");

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<GameBackend.API.Hubs.PresenceHub>("/hubs/presence");

app.Run();
