using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace GameBackend.Infrastructure.Persistence;

public class GameDbContextFactory : IDesignTimeDbContextFactory<GameDbContext>
{
    public GameDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<GameDbContext>();
        optionsBuilder.UseNpgsql(
            "Host=localhost;Port=5433;Database=gamedb;Username=panicKichenDB;Password=PK012345678");

        return new GameDbContext(optionsBuilder.Options);
    }
}
