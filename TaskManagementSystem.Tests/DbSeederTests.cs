using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.API.Data;
using TaskManagementSystem.Data;
using Xunit;

namespace TaskManagementSystem.Tests;

public class DbSeederTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _context;

    public DbSeederTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        _context = new AppDbContext(options);
        _context.Database.EnsureCreated();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Seed_ShouldNotCreateAdmin_WhenPasswordIsMissing(
        string? password)
    {
        DbSeeder.Seed(_context, password);

        Assert.Empty(_context.Users);
    }

    [Fact]
    public void Seed_ShouldCreateAdmin_WhenDatabaseIsEmpty()
    {
        const string password = "TestOnlyPassword!2027";

        DbSeeder.Seed(_context, password);

        _context.ChangeTracker.Clear();

        var admin = Assert.Single(_context.Users);

        Assert.Equal("admin", admin.Username);
        Assert.Equal("Admin", admin.Role);
        Assert.NotEqual(password, admin.PasswordHash);

        Assert.True(
            BCrypt.Net.BCrypt.Verify(
                password,
                admin.PasswordHash
            )
        );
    }

    [Fact]
    public void Seed_ShouldNotModifyExistingAdmin()
    {
        const string originalPassword = "TestOnlyPassword!2027";

        DbSeeder.Seed(_context, originalPassword);

        var originalHash = _context.Users.Single().PasswordHash;

        DbSeeder.Seed(_context, "AnotherTestPassword!2027");

        _context.ChangeTracker.Clear();

        var admin = Assert.Single(_context.Users);

        Assert.Equal(originalHash, admin.PasswordHash);
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }
}
