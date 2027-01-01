namespace CityBuilder.TelegramTimeSkip.Tests;

/// <summary>Checks the bot's fail-closed authorization, command presets, and database restrictions.</summary>
public sealed class BotAccessTests
{
    /// <summary>A command resolves only for an allowlisted non-bot sender in their own private chat.</summary>
    [Theory]
    [InlineData(12, false, 12, "private", true)]
    [InlineData(13, false, 13, "private", false)]
    [InlineData(12, false, -23, "group", false)]
    [InlineData(12, false, 13, "private", false)]
    [InlineData(12, true, 12, "private", false)]
    public void ResolveRequiresMatchingPrivateSender(long sender, bool bot, long chat, string type, bool approved)
    {
        Guid player = Guid.NewGuid();
        var allowed = new Dictionary<long, Guid> { [12] = player };
        Assert.Equal(approved ? player : (Guid?)null, BotAccess.Resolve(allowed, sender, bot, chat, type));
    }

    /// <summary>Ambiguous or invalid allowlist data fails closed.</summary>
    [Theory]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{\"12\":\"00000000-0000-0000-0000-000000000000\"}")]
    [InlineData("{\"12\":\"51bf2d8e-63de-4d79-a02e-a6e7d2855100\",\"12\":\"31bf2d8e-63de-4d79-a02e-a6e7d2855100\"}")]
    public void ReadAllowlistRejectsInvalidMappings(string json) =>
        Assert.Throws<FormatException>(() => BotAccess.ReadAllowlist(json));

    /// <summary>Only a loopback connection to the dedicated development database is accepted.</summary>
    [Theory]
    [InlineData("Production", "127.0.0.1", "citybuilder_telegram_dev")]
    [InlineData("Development", "127.0.0.1", "citybuilder")]
    [InlineData("Development", "db.example.com", "citybuilder_telegram_dev")]
    [InlineData("Development", "127.0.0.1,db.example.com", "citybuilder_telegram_dev")]
    public void ValidateDatabaseRejectsOtherEnvironmentsAndDatabases(string environment, string host, string database) =>
        Assert.Throws<FormatException>(() => BotAccess.ValidateDatabase(environment, $"Host={host};Database={database};Username=citybuilder"));

    /// <summary>Valid configuration loads, and commands only accept exact duration presets.</summary>
    [Fact]
    public void PresetsAndValidConfiguration()
    {
        var player = new Guid("51bf2d8e-63de-4d79-a02e-a6e7d2855100");
        Assert.Equal(player, BotAccess.ReadAllowlist($$"""{"12":"{{player}}"}""")[12]);
        Assert.Contains("citybuilder_telegram_dev", BotAccess.ValidateDatabase(
            "Development", "Host=127.0.0.1;Database=citybuilder_telegram_dev;Username=citybuilder"), StringComparison.Ordinal);
        Assert.Equal(3600, BotAccess.Duration("/skip 1h"));
        Assert.Null(BotAccess.Duration("/skip 1h another-player"));
        Assert.Null(BotAccess.Duration("/skip 100d"));
        Assert.Null(BotAccess.Duration("/skip active"));
    }

    /// <summary>Retry identity is stable for a message and distinct between bots, chats and messages.</summary>
    [Fact]
    public void RequestIdScopesRetries()
    {
        Guid first = BotAccess.RequestId(1, 2, 3);
        Assert.Equal(first, BotAccess.RequestId(1, 2, 3));
        Assert.NotEqual(first, BotAccess.RequestId(2, 2, 3));
        Assert.NotEqual(first, BotAccess.RequestId(1, 3, 3));
        Assert.NotEqual(first, BotAccess.RequestId(1, 2, 4));
    }
}
