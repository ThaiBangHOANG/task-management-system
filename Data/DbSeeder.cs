using TaskManagementSystem.Data;
using TaskManagementSystem.API.Models;

namespace TaskManagementSystem.API.Data
{
    public static class DbSeeder
    {
        public static void Seed(
            AppDbContext context,
            string? adminPassword
        )
        {
            if (string.IsNullOrWhiteSpace(adminPassword))
            {
                return;
            }

            if (!context.Users.Any())
            {
                var admin = new User
                {
                    Username = "admin",
                    Email = "admin@taskmanagement.local",
                    PasswordHash =
                        BCrypt.Net.BCrypt.HashPassword(adminPassword),
                    Role = "Admin"
                };

                context.Users.Add(admin);
                context.SaveChanges();
            }
        }
    }
}
