using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ReLoop.Api.Data;

namespace ReLoop.Api.Tests;

internal static class TestDbHelper
{
    public static (ReLoopDbContext Db, SqliteConnection Connection) CreateSqliteDb()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<ReLoopDbContext>()
            .UseSqlite(connection)
            .Options;

        var db = new ReLoopDbContext(options);
        db.Database.EnsureCreated();
        return (db, connection);
    }

    public static async Task<IdentityUser> SeedUserAsync(ReLoopDbContext db, string id, string email)
    {
        var user = new IdentityUser
        {
            Id = id,
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant()
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }
}
