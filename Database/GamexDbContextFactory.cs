using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace GamexBusinessPage.Database;

/// <summary>
/// Used by "dotnet ef" only. It keeps the tool from starting the whole site, which
/// would migrate and seed a database just to generate a migration.
/// </summary>
public sealed class GamexDbContextFactory : IDesignTimeDbContextFactory<GamexDbContext>
{
    public GamexDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Gamex")
            ?? @"Server=(localdb)\MSSQLLocalDB;Database=Gamex;Trusted_Connection=True";

        return new GamexDbContext(new DbContextOptionsBuilder<GamexDbContext>().UseSqlServer(connectionString).Options);
    }
}
