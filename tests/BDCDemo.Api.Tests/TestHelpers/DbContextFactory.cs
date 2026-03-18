using BDCDemo.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace BDCDemo.Api.Tests.TestHelpers;

public static class DbContextFactory
{
    public static AppDbContext Create() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
}
