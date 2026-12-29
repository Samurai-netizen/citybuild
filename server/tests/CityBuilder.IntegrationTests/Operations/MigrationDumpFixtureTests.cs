using CityBuilder.Infrastructure.Persistence;
using CityBuilder.IntegrationTests.Postgres;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CityBuilder.IntegrationTests.Operations;

/// <summary>
/// Migration upgrade safety (M1-13 part B): restores a SQL dump fixture from the previous release's schema
/// (<c>20261207234125_AddTownManagement</c>, prior to M1-12 guest accounts), applies every subsequent EF Core migration, and verifies
/// that all existing player, city, building, store, ledger, command receipt, and player event rows survive the upgrade, including the survey map coordinate shift.
/// </summary>
/// <param name="server">The run's PostgreSQL 18.6 container.</param>
[Trait("Category", "Integration")]
public sealed class MigrationDumpFixtureTests(PostgresServer server) : PostgresTest(server, migrated: false)
{
    /// <summary>The committed SQL dump fixture representing the previous release's schema and live player data.</summary>
    private static readonly string _fixturePath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "release-before-m1-12-dump.sql");

    /// <summary>
    /// Loading the previous release SQL dump into an empty database and running <see cref="DatabaseMigrator.MigrateAsync"/> applies
    /// every newer migration without data loss and leaves the city loadable by EF Core.
    /// </summary>
    [Fact]
    public async Task Migrate_FromPreviousReleaseDumpFixture_PreservesAllExistingData()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Assert.True(File.Exists(_fixturePath), $"Missing dump fixture: {_fixturePath}");

        PsqlResult load = await server.RunPsqlFileAsync(Database, _fixturePath);
        Assert.True(load.ExitCode == 0, $"Loading dump fixture failed (exit {load.ExitCode}): {load.Stderr}");

        ServiceCollection services = new();
        services.AddCityBuilderPersistence(_ => new PersistenceSettings(Database.ConnectionString, 5000));
        await using ServiceProvider provider = services.BuildServiceProvider();

        IReadOnlyList<string> applied = await DatabaseMigrator.MigrateAsync(provider, cancellationToken);
        Assert.NotEmpty(applied);

        await using CityBuilderDbContext db = Database.CreateContext();
        Assert.Empty(await db.Database.GetPendingMigrationsAsync(cancellationToken));

        var player = await db.Players.AsNoTracking().SingleAsync(cancellationToken);
        Assert.Equal("dump_steward", player.DevName);

        var city = await db.Cities.AsNoTracking().SingleAsync(cancellationToken);
        Assert.Equal(player.Id, city.PlayerId);
        Assert.Equal("Old Crossing", city.TownName);
        Assert.Equal(1_250L, city.Purse);
        Assert.Equal(420L, city.ClockSeconds);
        Assert.Equal(8L, city.StateVersion);

        var buildings = await db.CityBuildings.AsNoTracking().OrderBy(building => building.BuildingId).ToListAsync(cancellationToken);
        int storeCount = await db.CityStores.AsNoTracking().CountAsync(cancellationToken);
        int ledgerCount = await db.LedgerEntries.AsNoTracking().CountAsync(cancellationToken);
        int receiptCount = await db.CommandReceipts.AsNoTracking().CountAsync(cancellationToken);
        int eventCount = await db.PlayerEvents.AsNoTracking().CountAsync(cancellationToken);

        Assert.Equal([(1, 24, 20), (2, 22, 20)], buildings.Select(building => (building.BuildingId, (int)building.X, (int)building.Y)));
        Assert.Equal(1, storeCount);
        Assert.Equal(1, ledgerCount);
        Assert.Equal(1, receiptCount);
        Assert.Equal(1, eventCount);
    }
}
