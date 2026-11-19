using CloudinaryDotNet;
using GameBackend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddEnvironmentVariables();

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
builder.Services.AddSignalR().AddJsonProtocol(options =>
{
    options.PayloadSerializerOptions.PropertyNamingPolicy = null;
});
builder.Services.AddSingleton<GameBackend.Application.Interfaces.IPresenceTracker, GameBackend.Infrastructure.SignalR.PresenceTracker>();
builder.Services.AddScoped<GameBackend.Application.Interfaces.ILobbyService, GameBackend.Infrastructure.Services.LobbyService>();
builder.Services.AddScoped<GameBackend.Application.Interfaces.ILobbyInviteService, GameBackend.Infrastructure.Services.LobbyInviteService>();
builder.Services.AddScoped<GameBackend.Application.Interfaces.IJoinRequestService, GameBackend.Infrastructure.Services.JoinRequestService>();
builder.Services.AddHostedService<GameBackend.Infrastructure.Services.LobbyCleanupService>();
builder.Services.AddSingleton<GameBackend.API.Services.PasswordResetService>();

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
                if (!Guid.TryParse(rawUserId, out var userId))
                {
                    context.Fail("Invalid user identity.");
                    return;
                }

                var db = context.HttpContext.RequestServices.GetRequiredService<GameDbContext>();
                if (!await db.Users.AsNoTracking().AnyAsync(user => user.Id == userId && user.IsActive))
                    context.Fail("Account is deactivated.");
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

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<GameBackend.API.Hubs.PresenceHub>("/hubs/presence");

app.Run();
