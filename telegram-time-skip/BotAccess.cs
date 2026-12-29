using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Npgsql;

namespace CityBuilder.TelegramTimeSkip;

/// <summary>Checks Telegram sender and chat data against the operator's configured player mapping.</summary>
public static class BotAccess
{
    /// <summary>The only database name accepted by the standalone tool.</summary>
    public const string DatabaseName = "citybuilder_telegram_dev";

    /// <summary>Resolves an incoming message to the mapped development player, if permitted.</summary>
    public static Guid? Resolve(IReadOnlyDictionary<long, Guid> allowed, long sender, bool isBot, long chat, string type) =>
        !isBot && sender > 0 && sender == chat && type == "private" && allowed.TryGetValue(sender, out Guid player) ? player : null;

    /// <summary>Loads positive numeric user ids and nonempty player ids, rejecting duplicate or ambiguous keys.</summary>
    public static IReadOnlyDictionary<long, Guid> ReadAllowlist(string json)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            var allowed = new Dictionary<long, Guid>();
            foreach (JsonProperty property in document.RootElement.EnumerateObject())
            {
                if (!long.TryParse(property.Name, NumberStyles.None, CultureInfo.InvariantCulture, out long sender) || sender <= 0 ||
                    property.Value.ValueKind != JsonValueKind.String || !property.Value.TryGetGuid(out Guid player) || player == Guid.Empty ||
                    !allowed.TryAdd(sender, player))
                {
                    throw new FormatException("Allowlist entries require a unique positive Telegram id and a valid development player UUID.");
                }
            }

            return allowed.Count > 0 ? allowed : throw new FormatException("The allowlist must contain at least one entry.");
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException)
        {
            throw new FormatException("The allowlist must be a JSON object mapping Telegram ids to development player UUIDs.", error);
        }
    }

    /// <summary>Validates the environment and dedicated database connection.</summary>
    public static string ValidateDatabase(string? environment, string connection)
    {
        if (environment != "Development")
        {
            throw new FormatException("Run the bot with DOTNET_ENVIRONMENT=Development.");
        }

        NpgsqlConnectionStringBuilder settings;
        try
        {
            settings = new NpgsqlConnectionStringBuilder(connection);
        }
        catch (ArgumentException)
        {
            throw new FormatException("TELEGRAM_SKIP_DATABASE must be a valid PostgreSQL connection string.");
        }

        if (settings.Host is not ("127.0.0.1" or "::1") || settings.Database != DatabaseName)
        {
            throw new FormatException("The bot requires a loopback connection to the citybuilder_telegram_dev database.");
        }

        return settings.ConnectionString;
    }

    /// <summary>Decodes a supported offline time skip preset.</summary>
    public static int? Duration(string text) => text.Trim() switch
    {
        "/skip 15m" => 900,
        "/skip 1h" => 3600,
        "/skip 6h" => 21_600,
        "/skip 24h" => 86_400,
        _ => null,
    };

    /// <summary>Derives a stable receipt id for one Telegram message, including across token rotation.</summary>
    public static Guid RequestId(long bot, long chat, long message)
    {
        byte[] key = Encoding.UTF8.GetBytes(FormattableString.Invariant($"telegram:offline-skip:{bot}:{chat}:{message}"));
        return new Guid(SHA256.HashData(key).AsSpan(0, 16));
    }
}
