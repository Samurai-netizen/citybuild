using System.Globalization;
using System.Text.Json;
using CityBuilder.Application.Cities;
using CityBuilder.Application.Content;
using CityBuilder.Application.Persistence;
using CityBuilder.Application.Players;
using CityBuilder.Domain.Players;
using CityBuilder.Infrastructure.Content;
using CityBuilder.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace CityBuilder.TelegramTimeSkip;

/// <summary>Runs the bot as a separate development process.</summary>
internal static class Program
{
    /// <summary>Starts the bot, handles Ctrl+C, and prints errors without secrets.</summary>
    private static async Task<int> Main()
    {
        using var shutdown = new CancellationTokenSource();
        Console.CancelKeyPress += (_, args) =>
        {
            args.Cancel = true;
            shutdown.Cancel();
        };
        try
        {
            await RunBotAsync(shutdown.Token);
            return 0;
        }
        catch (OperationCanceledException) when (shutdown.IsCancellationRequested)
        {
            return 0;
        }
        catch (FormatException error)
        {
            Console.Error.WriteLine(error.Message);
            return 1;
        }
        catch (Exception error)
        {
            // Do not write exception details containing the bot URL, connection settings or operator ids.
            Console.Error.WriteLine($"Telegram bot stopped ({error.GetType().Name}). Check the local setup.");
            return 1;
        }
    }

    /// <summary>Validates the isolated developer setup before the first Telegram poll.</summary>
    private static async Task RunBotAsync(CancellationToken cancellationToken)
    {
        string connection = BotAccess.ValidateDatabase(Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT"), Required("TELEGRAM_SKIP_DATABASE"));
        string allowlistFile = Required("TELEGRAM_SKIP_ALLOWLIST");
        string token = Required("TELEGRAM_SKIP_TOKEN");
        if (token.Any(character => !char.IsAsciiLetterOrDigit(character) && character is not (':' or '-' or '_')))
        {
            throw new FormatException("TELEGRAM_SKIP_TOKEN contains an invalid character.");
        }

        _ = BotAccess.ReadAllowlist(await File.ReadAllTextAsync(allowlistFile, cancellationToken));
        await VerifyDatabaseAsync(connection, cancellationToken);

        var services = new ServiceCollection();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(new PresencePolicy(300));
        services.AddSingleton<IContentProvider>(new ContentProvider(ContentFileLoader.Load(Path.GetFullPath(Required("TELEGRAM_SKIP_CONTENT")))));
        services.AddCityBuilderPersistence(_ => new PersistenceSettings(connection, LockTimeoutMilliseconds: 3000));
        services.AddScoped<OfflineTimeSkip>();
        await using ServiceProvider provider = services.BuildServiceProvider(validateScopes: true);

        using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(40) };
        var telegram = new TelegramClient(http, token);
        long botId = await telegram.GetBotIdAsync(cancellationToken);
        Console.WriteLine("Telegram offline time skip is polling.");
        await PollAsync(telegram, botId, allowlistFile, provider, cancellationToken);
    }

    /// <summary>Processes messages in order and leaves the current update unacknowledged on transient failure.</summary>
    private static async Task PollAsync(TelegramClient telegram, long botId, string allowlistFile, IServiceProvider services, CancellationToken cancellationToken)
    {
        long? offset = null;
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                TelegramUpdate[] updates = await telegram.PollAsync(offset, cancellationToken);
                foreach (TelegramUpdate update in updates)
                {
                    if (update.Message is { From: { IsBot: false } sender, Chat: { Type: "private" } chat, Text: { } text } message &&
                        sender.Id == chat.Id && message.MessageId > 0)
                    {
                        string json = await File.ReadAllTextAsync(allowlistFile, cancellationToken);
                        IReadOnlyDictionary<long, Guid> allowed = BotAccess.ReadAllowlist(json);
                        if (BotAccess.Resolve(allowed, sender.Id, isBot: false, chat.Id, chat.Type) is Guid playerId)
                        {
                            string reply = BotAccess.Duration(text) is int seconds
                                ? await ApplySkipAsync(services, playerId, BotAccess.RequestId(botId, chat.Id, message.MessageId), seconds, cancellationToken)
                                : "Offline time skip. Send /skip 15m, /skip 1h, /skip 6h or /skip 24h.";
                            await SendReplyAsync(telegram, chat.Id, reply, cancellationToken);
                        }
                    }

                    offset = checked(update.UpdateId + 1);
                }
            }
            catch (Exception error) when (!cancellationToken.IsCancellationRequested &&
                error is HttpRequestException or JsonException or NpgsqlException or DbUpdateException or ConcurrencyConflictException or TaskCanceledException)
            {
                Console.Error.WriteLine($"Telegram bot will retry ({error.GetType().Name}).");
                await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
            }
        }
    }

    /// <summary>Revalidates the mapped player and executes the offline command in a fresh persistence scope.</summary>
    private static async Task<string> ApplySkipAsync(IServiceProvider services, Guid playerId, Guid requestId, int seconds, CancellationToken cancellationToken)
    {
        await using AsyncServiceScope scope = services.CreateAsyncScope();
        IPlayerRepository players = scope.ServiceProvider.GetRequiredService<IPlayerRepository>();
        Player? player = await players.FindByIdAsync(playerId, cancellationToken);
        if (player is not { DevName: not null, IsDeletionPendingOrDeleted: false })
        {
            return "The configured development player is unavailable.";
        }

        try
        {
            long clock = await scope.ServiceProvider.GetRequiredService<OfflineTimeSkip>().ExecuteAsync(playerId, requestId, seconds, cancellationToken);
            return string.Create(CultureInfo.InvariantCulture, $"Offline skip applied. {seconds / 60} minutes advanced. City clock {clock}.");
        }
        catch (KeyNotFoundException)
        {
            return "The configured development city is unavailable.";
        }
        catch (InvalidOperationException)
        {
            Console.Error.WriteLine("Offline time skip rejected. Check the development clock and server state.");
            return "The skip could not be applied. Check the development server.";
        }
        catch (DuplicateKeyException error) when (error.InnerException?.InnerException is PostgresException
        { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ux_telegram_skip_request" })
        {
            return "This message has already been processed.";
        }
    }

    /// <summary>Attempts delivery once after the outcome is known so blocked chats cannot stall the queue.</summary>
    private static async Task SendReplyAsync(TelegramClient telegram, long chatId, string text, CancellationToken cancellationToken)
    {
        try
        {
            await telegram.ReplyAsync(chatId, text, cancellationToken);
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested && error is HttpRequestException or JsonException or TaskCanceledException)
        {
            Console.Error.WriteLine($"Telegram reply could not be delivered ({error.GetType().Name}).");
        }
    }

    /// <summary>Checks for the dedicated database's receipt index before enabling the bot.</summary>
    private static async Task VerifyDatabaseAsync(string connection, CancellationToken cancellationToken)
    {
        await using var database = new NpgsqlConnection(connection);
        await database.OpenAsync(cancellationToken);
        const string sql = """
            SELECT EXISTS (
                SELECT 1 FROM pg_index
                WHERE indexrelid = to_regclass('public.ux_telegram_skip_request')
                  AND indrelid = to_regclass('public.command_receipts')
                  AND indisunique AND indisvalid AND indnkeyatts = 1
                  AND pg_get_indexdef(indexrelid, 1, false) = 'request_id'
                  AND pg_get_expr(indpred, indrelid) = '(command_type = ''dev.telegram.offline-skip''::text)'
            )
            """;
        await using var command = new NpgsqlCommand(sql, database);
        if (await command.ExecuteScalarAsync(cancellationToken) is not true)
        {
            throw new FormatException("Provision the dedicated developer database using enable-time-skip.sql before starting the bot.");
        }
    }

    /// <summary>Reads a required environment setting without printing its value.</summary>
    private static string Required(string name) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } value ? value : throw new FormatException($"Set {name} before starting the bot.");
}
