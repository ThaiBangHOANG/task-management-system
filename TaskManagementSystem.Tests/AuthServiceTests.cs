using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using TaskManagementSystem.API.DTOs.Auth;
using TaskManagementSystem.API.Models;
using TaskManagementSystem.API.Services;
using TaskManagementSystem.Data;
using Xunit;

namespace TaskManagementSystem.Tests;

public class AuthServiceTests : IDisposable
{
    private const string Username = "test-user";
    private const string CorrectPassword = "TestOnlyPassword!2027";
    private const string WrongPassword = "WrongTestPassword!2027";

    private const string JwtKey =
        "TestOnlyJwtKey-NotForProduction-2027-123456789";

    private const string Issuer = "TestIssuer";
    private const string Audience = "TestAudience";

    private readonly SqliteConnection _connection;
    private readonly AppDbContext _context;
    private readonly RecordingLogger _logger;
    private readonly AuthService _service;
    private readonly User _user;

    public AuthServiceTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new AppDbContext(options);
        _context.Database.EnsureCreated();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["JwtSettings:Key"] = JwtKey,
                    ["JwtSettings:Issuer"] = Issuer,
                    ["JwtSettings:Audience"] = Audience,
                    ["JwtSettings:ExpireMinutes"] = "60"
                })
            .Build();

        _logger = new RecordingLogger();

        _service = new AuthService(
            _context,
            new JwtService(configuration),
            _logger
        );

        _user = new User
        {
            Username = Username,
            Email = "test@example.com",
            PasswordHash =
                BCrypt.Net.BCrypt.HashPassword(CorrectPassword)
        };

        _context.Users.Add(_user);
        _context.SaveChanges();
    }

    [Fact]
    public async Task Login_ShouldReturnNull_WhenUserDoesNotExist()
    {
        var request = new LoginRequest
        {
            Username = "unknown-user",
            Password = CorrectPassword
        };

        var result = await _service.Login(request);

        Assert.Null(result);
    }

    [Fact]
    public async Task Login_ShouldReturnNull_WhenPasswordIsIncorrect()
    {
        var request = new LoginRequest
        {
            Username = Username,
            Password = WrongPassword
        };

        var result = await _service.Login(request);

        Assert.Null(result);
    }

    [Fact]
    public async Task Login_ShouldReturnValidJwt_WhenCredentialsAreCorrect()
    {
        var request = new LoginRequest
        {
            Username = Username,
            Password = CorrectPassword
        };

        var token = await _service.Login(request);

        Assert.False(string.IsNullOrWhiteSpace(token));

        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = Issuer,
            ValidAudience = Audience,

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(JwtKey)
            ),

            ValidAlgorithms = new[]
            {
                SecurityAlgorithms.HmacSha256
            },

            ClockSkew = TimeSpan.Zero
        };

        var principal = new JwtSecurityTokenHandler()
            .ValidateToken(token!, validationParameters, out _);

        Assert.Equal(
            _user.Id.ToString(),
            principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
        );

        Assert.Equal(
            _user.Email,
            principal.FindFirst(ClaimTypes.Email)?.Value
        );
    }

    [Theory]
    [InlineData(Username, CorrectPassword)]
    [InlineData(Username, WrongPassword)]
    [InlineData("unknown-user", CorrectPassword)]
    public async Task Login_ShouldNeverLogPassword(
        string username,
        string password)
    {
        var request = new LoginRequest
        {
            Username = username,
            Password = password
        };

        await _service.Login(request);

        Assert.DoesNotContain(
            _logger.Messages,
            message => message.Contains(
                password,
                StringComparison.Ordinal
            )
        );
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }

    private sealed class RecordingLogger : ILogger<AuthService>
    {
        public List<string> Messages { get; } = new();

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Messages.Add(formatter(state, exception));

            if (state is IEnumerable<KeyValuePair<string, object?>> properties)
            {
                foreach (var property in properties)
                {
                    Messages.Add(
                        property.Value?.ToString() ?? string.Empty
                    );
                }
            }
        }
    }
}
