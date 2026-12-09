using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Capstone.Core.Data;

public sealed class CapstoneDbFactory : IDesignTimeDbContextFactory<CapstoneDb>
{
    public CapstoneDb CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<CapstoneDb>()
            .UseSqlite("Data Source=design.db")
            .Options;
        return new CapstoneDb(options);
    }
}
