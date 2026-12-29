namespace CityBuilder.TelegramTimeSkip;

/// <summary>Checks Telegram sender and chat data against the operator's configured player mapping.</summary>
public static class BotAccess
{
    /// <summary>Resolves an incoming message to the mapped development player, if permitted.</summary>
    public static Guid? Resolve(IReadOnlyDictionary<long, Guid> allowed, long sender, bool isBot, long chat, string type) =>
        throw new NotImplementedException();

    /// <summary>Loads the operator's allowlist from JSON.</summary>
    public static IReadOnlyDictionary<long, Guid> ReadAllowlist(string json) =>
        throw new NotImplementedException();

    /// <summary>Validates the environment and dedicated database connection.</summary>
    public static string ValidateDatabase(string? environment, string connection) =>
        throw new NotImplementedException();

    /// <summary>Decodes a supported offline time skip preset.</summary>
    public static int? Duration(string text) => throw new NotImplementedException();

    /// <summary>Derives a stable receipt id for one Telegram message.</summary>
    public static Guid RequestId(long bot, long chat, long message) => throw new NotImplementedException();
}
