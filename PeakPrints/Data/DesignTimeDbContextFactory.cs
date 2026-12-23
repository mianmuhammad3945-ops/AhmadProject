using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PeakPrints.Data;

// Lets "dotnet ef migrations add" work without a running database.
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=PeakPrintsDb;Trusted_Connection=True;MultipleActiveResultSets=true")
            .Options;
        return new ApplicationDbContext(options);
    }
}
