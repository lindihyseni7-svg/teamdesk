using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TeamDesk.Application.Auth;
using TeamDesk.Application.Common.Exceptions;
using TeamDesk.Application.Common.Interfaces;
using TeamDesk.Domain.Enums;
using TeamDesk.Infrastructure.Identity;
using TeamDesk.Infrastructure.Persistence;
using FluentValidation;

namespace TeamDesk.UnitTests.Auth;

public class AuthServiceTests
{
    private const string Password = "Secret123";

    private readonly AppDbContext _db;
    private readonly FakeClock _clock = new() { UtcNow = new DateTime(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc) };
    private readonly FakeCurrentUser _currentUser = new();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new AppDbContext(options);

        var jwt = Options.Create(new JwtOptions
        {
            Issuer = "test",
            Audience = "test",
            SigningKey = "test-signing-key-that-is-long-enough-123",
            AccessTokenMinutes = 15,
            RefreshTokenDays = 7
        });

        _sut = new AuthService(
            _db,
            new PasswordHasher(),
            new TokenService(jwt, _clock),
            _currentUser,
            _clock,
            new RegisterRequestValidator(),
            new LoginRequestValidator(),
            new UpdateProfileRequestValidator(),
            new ChangePasswordRequestValidator());
    }

    [Fact]
    public async Task Register_CreatesCustomerWithHashedPassword()
    {
        var result = await _sut.RegisterAsync(new RegisterRequest("Ana Krasniqi", "Ana@Example.com", Password), default);

        var user = await _db.Users.SingleAsync();
        Assert.Equal("ana@example.com", user.Email);
        Assert.Equal(UserRole.Customer, user.Role);
        Assert.NotEqual(Password, user.PasswordHash);
        Assert.False(string.IsNullOrEmpty(result.Response.AccessToken));
    }

    [Fact]
    public async Task Register_WithExistingEmail_ThrowsConflict()
    {
        await _sut.RegisterAsync(new RegisterRequest("Ana", "ana@example.com", Password), default);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.RegisterAsync(new RegisterRequest("Ana 2", "ANA@example.com", Password), default));
    }

    [Fact]
    public async Task Register_WithWeakPassword_ThrowsValidation()
    {
        await Assert.ThrowsAsync<ValidationException>(() =>
            _sut.RegisterAsync(new RegisterRequest("Ana", "ana@example.com", "weak"), default));
    }

    [Fact]
    public async Task Login_WithWrongPassword_ThrowsUnauthorized()
    {
        await _sut.RegisterAsync(new RegisterRequest("Ana", "ana@example.com", Password), default);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            _sut.LoginAsync(new LoginRequest("ana@example.com", "Wrong123"), default));
    }

    [Fact]
    public async Task Login_WithDeactivatedAccount_ThrowsForbidden()
    {
        await _sut.RegisterAsync(new RegisterRequest("Ana", "ana@example.com", Password), default);
        (await _db.Users.SingleAsync()).IsActive = false;
        await _db.SaveChangesAsync();

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _sut.LoginAsync(new LoginRequest("ana@example.com", Password), default));
    }

    [Fact]
    public async Task Refresh_RotatesToken_AndOldTokenCannotBeReused()
    {
        var registered = await _sut.RegisterAsync(new RegisterRequest("Ana", "ana@example.com", Password), default);

        var refreshed = await _sut.RefreshAsync(registered.RefreshToken, default);

        Assert.NotEqual(registered.RefreshToken, refreshed.RefreshToken);
        await Assert.ThrowsAsync<UnauthorizedException>(() => _sut.RefreshAsync(registered.RefreshToken, default));
    }

    [Fact]
    public async Task Refresh_WhenOldTokenIsReused_RevokesAllSessions()
    {
        var registered = await _sut.RegisterAsync(new RegisterRequest("Ana", "ana@example.com", Password), default);
        var refreshed = await _sut.RefreshAsync(registered.RefreshToken, default);

        await Assert.ThrowsAsync<UnauthorizedException>(() => _sut.RefreshAsync(registered.RefreshToken, default));

        await Assert.ThrowsAsync<UnauthorizedException>(() => _sut.RefreshAsync(refreshed.RefreshToken, default));
    }

    [Fact]
    public async Task Refresh_AfterExpiry_ThrowsUnauthorized()
    {
        var registered = await _sut.RegisterAsync(new RegisterRequest("Ana", "ana@example.com", Password), default);

        _clock.UtcNow = _clock.UtcNow.AddDays(8);

        await Assert.ThrowsAsync<UnauthorizedException>(() => _sut.RefreshAsync(registered.RefreshToken, default));
    }

    [Fact]
    public async Task ChangePassword_WithCorrectPassword_AllowsLoginWithNewPassword()
    {
        var registered = await _sut.RegisterAsync(new RegisterRequest("Ana", "ana@example.com", Password), default);
        _currentUser.Id = registered.Response.User.Id;

        await _sut.ChangePasswordAsync(new ChangePasswordRequest(Password, "NewSecret456"), default);

        await _sut.LoginAsync(new LoginRequest("ana@example.com", "NewSecret456"), default);
        await Assert.ThrowsAsync<UnauthorizedException>(() => _sut.RefreshAsync(registered.RefreshToken, default));
    }

    private class FakeClock : IClock
    {
        public DateTime UtcNow { get; set; }
    }

    private class FakeCurrentUser : ICurrentUser
    {
        public Guid Id { get; set; }
        public UserRole Role { get; set; } = UserRole.Customer;
        public bool IsAuthenticated => Id != Guid.Empty;
    }
}
