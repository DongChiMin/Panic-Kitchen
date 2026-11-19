using System.Reflection;
using System.Security.Claims;
using GameBackend.API.Controllers;
using GameBackend.Application.DTOs.Auth;
using GameBackend.Application.Interfaces;
using GameBackend.Application.Exceptions;
using GameBackend.Domain.Entities;
using GameBackend.Infrastructure.Persistence;
using GameBackend.Infrastructure.Services;
using GameBackend.Infrastructure.SignalR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

var connection = Environment.GetEnvironmentVariable("DELETION_TEST_CONNECTION") ?? throw new Exception("DELETION_TEST_CONNECTION is required; use a disposable database.");
var services = new ServiceCollection().AddDbContext<GameDbContext>(o => o.UseNpgsql(connection))
    .AddSingleton<IFirebaseAuthService, FakeFirebase>().BuildServiceProvider();
await using var scope = services.CreateAsyncScope();
var db = scope.ServiceProvider.GetRequiredService<GameDbContext>();
await db.Database.MigrateAsync();
var active = new User { Email = "deletion@example.test", PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123"), CurrentLoginSessionId = Guid.NewGuid() };
var other = new User { Email = "other@example.test", PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123") };
var google = new User { Email = "google@example.test", GoogleUid = "google-uid", IsActive = false, DeletionScheduledAt = DateTime.UtcNow.AddDays(7) };
var expired = new User { Email = "expired@example.test", PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123"), IsActive = false, DeletionScheduledAt = DateTime.UtcNow.AddSeconds(-1) };
var legacy = new User { Email = "legacy@example.test", IsActive = false };
db.Users.AddRange(active, other, google, expired, legacy);
db.FriendRequests.Add(new FriendRequest { SenderId = other.Id, ReceiverId = expired.Id });
var lobby = new Lobby { Id = "123456", HostUserId = active.Id, RelayJoinCode = "relay" };
db.Lobbies.Add(lobby);
db.LobbyMembers.Add(new LobbyMember { LobbyId = lobby.Id, UserId = active.Id, SessionId = lobby.SessionId });
db.RefreshTokens.Add(new RefreshToken { UserId = active.Id, LoginSessionId = active.CurrentLoginSessionId, TokenHash = "test-hash", ExpDate = DateTime.UtcNow.AddDays(1) });
await db.SaveChangesAsync();
void Check(bool condition, string label) { if (!condition) throw new Exception("FAILED: " + label); Console.WriteLine("PASS: " + label); }
var account = new AccountController(db, new RefreshTokenService(db, new ConfigurationBuilder().Build()), new LobbyService(db), new PresenceTracker())
{
    ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, active.Id.ToString()) }, "test")) } }
};
Check(await account.DeleteAccount() is OkObjectResult, "deletion request succeeds");
db.ChangeTracker.Clear();
var scheduled = await db.Users.AsNoTracking().SingleAsync(u => u.Id == active.Id);
Check(!scheduled.IsActive && scheduled.DeletionScheduledAt > DateTime.UtcNow.AddDays(6.99) && scheduled.DeletionScheduledAt <= DateTime.UtcNow.AddDays(7), "seven-day deadline persisted");
Check(!await db.LobbyMembers.AnyAsync(m => m.UserId == active.Id) && (await db.Lobbies.SingleAsync(l => l.Id == lobby.Id)).Status == GameBackend.Domain.Enums.LobbyStatus.Inactive, "host lobby closed when deletion requested");
Check(await db.RefreshTokens.AnyAsync(t => t.UserId == active.Id && t.IsRevoked), "refresh token revoked when deletion requested");
var auth = new AuthService(db, new JwtService(new ConfigurationBuilder().Build()), new RefreshTokenService(db, new ConfigurationBuilder().Build()), new FakeFirebase());
try { await auth.LoginAsync(new LoginRequest { Email = active.Email, Password = "Password123" }); throw new Exception("Expected pending deletion"); }
catch (AccountPendingDeletionException) { Console.WriteLine("PASS: correct password identifies restorable account"); }
try { await auth.LoginAsync(new LoginRequest { Email = active.Email, Password = "wrong" }); throw new Exception("Expected invalid credentials"); }
catch (Exception ex) when (ex.Message == "Invalid credentials") { Console.WriteLine("PASS: wrong password does not reveal account status"); }
try { await auth.GoogleLoginAsync(new GoogleLoginRequest { IdToken = "valid-google" }); throw new Exception("Expected pending deletion"); }
catch (AccountPendingDeletionException) { Console.WriteLine("PASS: matching Google identity identifies restorable account"); }
var restore = new AccountRestoreController(db, scope.ServiceProvider);
Check(await restore.Restore(new RestoreAccountRequest { Email = active.Email, Password = "wrong" }, default) is BadRequestObjectResult, "wrong password rejected");
Check(await restore.Restore(new RestoreAccountRequest { Email = active.Email, Password = "Password123" }, default) is OkObjectResult, "password restore succeeds");
Check((await db.Users.AsNoTracking().SingleAsync(u => u.Id == active.Id)).CurrentLoginSessionId != active.CurrentLoginSessionId, "restoration rotates the login session");
Check(await restore.Restore(new RestoreAccountRequest { GoogleIdToken = "valid-google" }, default) is OkObjectResult, "Google restore succeeds");
Check(await restore.Restore(new RestoreAccountRequest { Email = expired.Email, Password = "Password123" }, default) is BadRequestObjectResult, "expired account cannot be restored");
Check(await restore.Restore(new RestoreAccountRequest { Email = legacy.Email, Password = "Password123" }, default) is BadRequestObjectResult, "legacy inactive account cannot be restored");
var worker = new AccountDeletionCleanupService(services.GetRequiredService<IServiceScopeFactory>(), NullLogger<AccountDeletionCleanupService>.Instance);
var method = typeof(AccountDeletionCleanupService).GetMethod("DeleteExpiredAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
await (Task)method.Invoke(worker, new object[] { CancellationToken.None })!;
db.ChangeTracker.Clear();
Check(!await db.Users.AnyAsync(u => u.Id == expired.Id), "expired account removed despite restricted incoming friend request");
Check(!await db.FriendRequests.AnyAsync(r => r.ReceiverId == expired.Id), "related friend request removed");
Check(await db.Users.AnyAsync(u => u.Id == active.Id && u.IsActive && u.DeletionScheduledAt == null), "restored account preserved");
Check(await db.Users.AnyAsync(u => u.Id == legacy.Id && !u.IsActive), "legacy inactive account preserved");
db.Users.Add(new User { Email = expired.Email });
await db.SaveChangesAsync();
Check(true, "email reusable after deletion");

sealed class FakeFirebase : IFirebaseAuthService
{
    public Task<FirebaseUserDto> VerifyIdTokenAsync(string token) => token == "valid-google"
        ? Task.FromResult(new FirebaseUserDto { Uid = "google-uid", Email = "google@example.test" }) : throw new Exception("Invalid token");
}
