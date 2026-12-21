using CityBuilder.Infrastructure.Persistence.Configurations;
using CityBuilder.Infrastructure.Persistence.Rows;
using Microsoft.EntityFrameworkCore;

namespace CityBuilder.Infrastructure.Persistence;

/// <summary>
/// The EF Core context over the game database (core-instructions/06-data-model.md): one set per table, each mapped by its configuration
/// in <c>Persistence/Configurations</c>. Only Infrastructure uses it; Application sees ports (M0-20).
/// </summary>
/// <param name="options">The options with the Npgsql provider and the connection string (<see cref="PersistenceServiceCollectionExtensions"/>).</param>
public sealed class CityBuilderDbContext(DbContextOptions<CityBuilderDbContext> options) : DbContext(options)
{
    /// <summary>The <c>players</c> table.</summary>
    public DbSet<PlayerRow> Players => Set<PlayerRow>();

    /// <summary>The <c>refresh_tokens</c> table (M1-12): hashed refresh tokens for guest sessions and rotation families.</summary>
    public DbSet<RefreshTokenRow> RefreshTokens => Set<RefreshTokenRow>();

    /// <summary>The <c>cities</c> table.</summary>
    public DbSet<CityRow> Cities => Set<CityRow>();

    /// <summary>The <c>city_stores</c> table: the goods in each building's store (CR-0008; it replaced <c>city_inventory</c>).</summary>
    public DbSet<CityStoreRow> CityStores => Set<CityStoreRow>();

    /// <summary>The <c>city_project_needs</c> table: what waiting projects still need (CR-0008).</summary>
    public DbSet<CityProjectNeedRow> CityProjectNeeds => Set<CityProjectNeedRow>();

    /// <summary>The <c>city_research_needs</c> table: what a waiting research still needs (CR-0008).</summary>
    public DbSet<CityResearchNeedRow> CityResearchNeeds => Set<CityResearchNeedRow>();

    /// <summary>The <c>city_trips</c> table: the trips under way (CR-0008).</summary>
    public DbSet<CityTripRow> CityTrips => Set<CityTripRow>();

    /// <summary><c>city_couriers</c>: one courier per worker of a courier station (CR-0008).</summary>
    public DbSet<CityCourierRow> CityCouriers => Set<CityCourierRow>();

    /// <summary><c>city_courier_loads</c>: the parts of the couriers' loads (CR-0008).</summary>
    public DbSet<CityCourierLoadRow> CityCourierLoads => Set<CityCourierLoadRow>();

    /// <summary>The <c>city_delivery_lines</c> table: each courier's delivery queue (CR-0008 amendment 1).</summary>
    public DbSet<CityDeliveryLineRow> CityDeliveryLines => Set<CityDeliveryLineRow>();

    /// <summary>The <c>city_goals</c> table: each city's completed Chronicle goals, claimed or not (M1-04).</summary>
    public DbSet<CityGoalRow> CityGoals => Set<CityGoalRow>();

    /// <summary>The <c>city_chronicle_counters</c> table: each city's produced counters and the open chapter's baseline (M1-04).</summary>
    public DbSet<CityChronicleCounterRow> CityChronicleCounters => Set<CityChronicleCounterRow>();

    /// <summary>The <c>city_decorations</c> table: the decorations each city owns and has not placed (M1-04).</summary>
    public DbSet<CityDecorationRow> CityDecorations => Set<CityDecorationRow>();

    /// <summary>The <c>city_placed_decorations</c> table: the decorations standing on each city's map, one per tile (M1-06).</summary>
    public DbSet<CityPlacedDecorationRow> CityPlacedDecorations => Set<CityPlacedDecorationRow>();

    /// <summary>The <c>city_orders</c> table: each city's order board slots and the caravan in town (M1-05).</summary>
    public DbSet<CityOrderRow> CityOrders => Set<CityOrderRow>();

    /// <summary>The <c>city_order_goods</c> table: the goods each order asks (M1-05).</summary>
    public DbSet<CityOrderGoodRow> CityOrderGoods => Set<CityOrderGoodRow>();

    /// <summary><c>city_route_actions</c>: the routes, an action per row (CR-0008).</summary>
    public DbSet<CityRouteActionRow> CityRouteActions => Set<CityRouteActionRow>();

    /// <summary>The <c>city_buildings</c> table.</summary>
    public DbSet<CityBuildingRow> CityBuildings => Set<CityBuildingRow>();

    /// <summary>The <c>city_research</c> table.</summary>
    public DbSet<CityResearchRow> CityResearch => Set<CityResearchRow>();

    /// <summary>The <c>city_roads</c> table (CR-0008).</summary>
    public DbSet<CityRoadRow> CityRoads => Set<CityRoadRow>();

    /// <summary>The <c>command_receipts</c> table.</summary>
    public DbSet<CommandReceiptRow> CommandReceipts => Set<CommandReceiptRow>();

    /// <summary>The <c>ledger_entries</c> table.</summary>
    public DbSet<LedgerEntryRow> LedgerEntries => Set<LedgerEntryRow>();

    /// <summary>The <c>player_events</c> table (CR-0009): written by <c>PlayerEventRepository</c>, read only by the report tool.</summary>
    public DbSet<PlayerEventRow> PlayerEvents => Set<PlayerEventRow>();

    /// <summary>The <c>client_error_reports</c> table (M1-13): bounded, personal-data-free client diagnostic reports.</summary>
    public DbSet<ClientErrorReportRow> ClientErrorReports => Set<ClientErrorReportRow>();

    /// <summary>Applies the configuration of every table, one by one, so the list of tables is visible here.</summary>
    /// <param name="modelBuilder">The builder of the model.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.ApplyConfiguration(new PlayerConfiguration());
        modelBuilder.ApplyConfiguration(new RefreshTokenConfiguration());
        modelBuilder.ApplyConfiguration(new CityConfiguration());
        modelBuilder.ApplyConfiguration(new CityBuildingConfiguration());
        modelBuilder.ApplyConfiguration(new CityStoreConfiguration());
        modelBuilder.ApplyConfiguration(new CityProjectNeedConfiguration());
        modelBuilder.ApplyConfiguration(new CityResearchConfiguration());
        modelBuilder.ApplyConfiguration(new CityResearchNeedConfiguration());
        modelBuilder.ApplyConfiguration(new CityRoadConfiguration());
        modelBuilder.ApplyConfiguration(new CityTripConfiguration());
        modelBuilder.ApplyConfiguration(new CityCourierConfiguration());
        modelBuilder.ApplyConfiguration(new CityCourierLoadConfiguration());
        modelBuilder.ApplyConfiguration(new CityDeliveryLineConfiguration());
        modelBuilder.ApplyConfiguration(new CityRouteActionConfiguration());
        modelBuilder.ApplyConfiguration(new CityGoalConfiguration());
        modelBuilder.ApplyConfiguration(new CityChronicleCounterConfiguration());
        modelBuilder.ApplyConfiguration(new CityDecorationConfiguration());
        modelBuilder.ApplyConfiguration(new CityPlacedDecorationConfiguration());
        modelBuilder.ApplyConfiguration(new CityOrderConfiguration());
        modelBuilder.ApplyConfiguration(new CityOrderGoodConfiguration());
        modelBuilder.ApplyConfiguration(new CommandReceiptConfiguration());
        modelBuilder.ApplyConfiguration(new LedgerEntryConfiguration());
        modelBuilder.ApplyConfiguration(new PlayerEventConfiguration());
        modelBuilder.ApplyConfiguration(new ClientErrorReportConfiguration());
    }
}
