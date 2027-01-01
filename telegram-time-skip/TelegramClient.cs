using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CityBuilder.TelegramTimeSkip;

/// <summary>Sends requests to Telegram's Bot API using a private HTTP client.</summary>
/// <param name="http">The HTTP client with redirects disabled.</param>
/// <param name="token">The bot's secret token.</param>
internal sealed class TelegramClient(HttpClient http, string token)
{
    /// <summary>Maps the Telegram API's snake_case fields to the message records.</summary>
    private static readonly JsonSerializerOptions _json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>Only ask Telegram to deliver new messages.</summary>
    private static readonly string[] _messageUpdates = ["message"];

    /// <summary>Reads the bot's stable identity, which survives token rotation.</summary>
    public async Task<long> GetBotIdAsync(CancellationToken cancellationToken) =>
        (await CallAsync<TelegramUser>("getMe", new { }, cancellationToken)).Id;

    /// <summary>Polls new messages, confirming offsets strictly below <paramref name="offset"/>.</summary>
    public Task<TelegramUpdate[]> PollAsync(long? offset, CancellationToken cancellationToken) =>
        CallAsync<TelegramUpdate[]>("getUpdates", new { offset, timeout = 25, allowed_updates = _messageUpdates }, cancellationToken);

    /// <summary>Sends a plain text reply without formatting or links supplied by the user.</summary>
    public async Task ReplyAsync(long chatId, string text, CancellationToken cancellationToken) =>
        _ = await CallAsync<JsonElement>("sendMessage", new { chat_id = chatId, text }, cancellationToken);

    /// <summary>Calls a fixed API method and validates the response envelope.</summary>
    private async Task<T> CallAsync<T>(string method, object body, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await http.PostAsJsonAsync(new Uri($"https://api.telegram.org/bot{token}/{method}"), body, _json, cancellationToken);
        response.EnsureSuccessStatusCode();
        TelegramResponse<T>? result = await response.Content.ReadFromJsonAsync<TelegramResponse<T>>(_json, cancellationToken);
        if (result is not { Ok: true, Result: { } value })
        {
            throw new HttpRequestException("Telegram did not accept the request.");
        }

        return value;
    }

    /// <summary>The response envelope from a Telegram API call.</summary>
    /// <param name="Ok">Whether the API accepted the request.</param>
    /// <param name="Result">The response payload.</param>
    private sealed record TelegramResponse<T>(bool Ok, T? Result);
}

/// <summary>A polled Telegram update.</summary>
/// <param name="UpdateId">The acknowledgement offset.</param>
/// <param name="Message">The new message, when present.</param>
internal sealed record TelegramUpdate(long UpdateId, TelegramMessage? Message);

/// <summary>A Telegram message with only the fields needed for authorization and routing.</summary>
/// <param name="MessageId">The message's id within the chat.</param>
/// <param name="From">The Telegram sender, when identified.</param>
/// <param name="Chat">The chat that received the command.</param>
/// <param name="Text">The message body, when it has one.</param>
internal sealed record TelegramMessage(long MessageId, TelegramUser? From, TelegramChat? Chat, string? Text);

/// <summary>A Telegram user supplied by the Bot API.</summary>
/// <param name="Id">The numeric Telegram user id.</param>
/// <param name="IsBot">Whether this user is a bot.</param>
internal sealed record TelegramUser(long Id, bool? IsBot);

/// <summary>The chat where a Telegram update originated.</summary>
/// <param name="Id">The Telegram chat id.</param>
/// <param name="Type">The Telegram chat kind, such as private or group.</param>
internal sealed record TelegramChat(long Id, string Type);
