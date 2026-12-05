using GloboTicket.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace GloboTicket.Infrastructure.Tests.Email;

public class EmailOutboxModelTests
{
    [Fact]
    public void PostgreSqlModel_UsesXminToDetectOutboxConflicts()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=localhost;Database=unused;Username=unused;Password=unused")
            .Options;
        using var dbContext = new ApplicationDbContext(options);

        var entity = dbContext.Model.FindEntityType(typeof(EmailOutboxMessage));
        Assert.NotNull(entity);
        var version = entity.FindProperty("Version");
        Assert.NotNull(version);
        Assert.True(version.IsConcurrencyToken);
        Assert.Equal(ValueGenerated.OnAddOrUpdate, version.ValueGenerated);
        Assert.Equal("xmin", version.GetColumnName(StoreObjectIdentifier.Table("EmailOutboxMessages", null)));
    }

    [Fact]
    public async Task SqliteModel_DoesNotRequirePostgreSqlSystemColumn()
    {
        await using var testContext = await EmailFlowTestContext.CreateAsync();
        var entity = testContext.DbContext.Model.FindEntityType(typeof(EmailOutboxMessage));

        Assert.NotNull(entity);
        Assert.Null(entity.FindProperty("Version"));
    }
}
