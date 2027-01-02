using CityBuilder.Application.Audit;
using CityBuilder.Application.Cities;
using CityBuilder.Application.Commands;
using CityBuilder.Application.Content;
using CityBuilder.Application.Metrics;
using CityBuilder.Application.Operations;
using CityBuilder.Application.Persistence;
using CityBuilder.Application.Players;
using CityBuilder.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CityBuilder.Infrastructure.Persistence;

/// <summary>Registers the EF Core persistence on PostgreSQL in the Api's composition root (core-instructions/03-architecture.md).</summary>
public static class PersistenceServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="CityBuilderDbContext"/> (scoped, one per request) on the Npgsql provider, and the ports over it, scoped as well
    /// so the repositories and the unit of work of a request share its context: <see cref="ICityRepository"/>,
    /// <see cref="INewCityRepository"/> (both <see cref="CityRepository"/>), <see cref="IPlayerRepository"/>, <see cref="ICommandReceiptRepository"/>,
    /// <see cref="IPlayerEventRepository"/> (CR-0009) and <see cref="IUnitOfWork"/>;
    /// <see cref="ICityTransactionRunner"/>, scoped, the one entry point of every change of a stored city; and <see cref="ILedgerAuditSource"/>
    /// (<see cref="LedgerAuditSource"/>), the ledger audit's read-only view (M0-64). The repositories need a <see cref="TimeProvider"/>, which the Api registers. The settings are read when they are first needed, so the Api
    /// can build them from its validated options.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="settings">Gives the persistence settings from the app's services.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddCityBuilderPersistence(
        this IServiceCollection services, Func<IServiceProvider, PersistenceSettings> settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        services.AddSingleton<PersistenceSettings>(settings);
        services.AddDbContext<CityBuilderDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<PersistenceSettings>().ConnectionString));
        services.AddScoped<ICityRepository, CityRepository>();
        services.AddScoped<ICityContentVersionReader, CityRepository>();
        services.AddScoped<INewCityRepository, CityRepository>();
        services.AddScoped<IPlayerRepository, PlayerRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IPlayerDataExportRepository, PlayerDataExportRepository>();
        services.AddScoped<ICommandReceiptRepository, CommandReceiptRepository>();
        services.AddScoped<IPlayerEventRepository, PlayerEventRepository>();
        services.AddScoped<IClientErrorReportRepository, ClientErrorReportRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ICityTransactionRunner, CityTransactionRunner>();
        services.AddScoped<ILedgerAuditSource, LedgerAuditSource>();
        return services;
    }
}
