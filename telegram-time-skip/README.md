# Telegram offline time skip

Use a private Telegram chat with the bot to advance an assigned development city. Send `/skip 15m`, `/skip 1h`, `/skip 6h` or `/skip 24h`. The normal simulation runs through the interval with the player absent from its start. Courier stamina, workers, research, construction and storage limits apply. The reply shows the duration and resulting city clock. Reopen or refresh the city to see the new state.

## Setup

1. Create a fresh database for the bot and a local Development API. The following command uses the existing local PostgreSQL container without resetting your usual database.

   ```bash
   docker compose exec postgres sh -c 'createdb -U "$POSTGRES_USER" citybuilder_telegram_dev'
   ```

2. Start the local Development API with `ConnectionStrings__CityBuilder` pointing to that database. Follow the [local API setup](../docs/getting-started.md) for credentials and migrations. Keep `Simulation:DevTimeScale=1` and the default `Simulation:PresenceGraceSeconds=300`. Log in to the local API with the development account to create its city.
3. Provision the bot's replay index after the API applies its normal migrations.

   ```bash
   docker compose exec -T postgres sh -c 'psql -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d citybuilder_telegram_dev' < telegram-time-skip/enable-time-skip.sql
   ```

4. Copy `allowlist.example.json` to `allowlist.local.json` inside this folder. Edit it manually. Each quoted key is a numeric Telegram user ID and each value is the corresponding local dev player's UUID from the `players` table. Example values below are placeholders. The file stays local and is read for each incoming private text message.

   ```json
   {
     "123456789": "51bf2d8e-63de-4d79-a02e-a6e7d2855100"
   }
   ```

5. Create a dedicated bot with [BotFather](https://core.telegram.org/bots/features#botfather). Supply its token and the database connection through local environment variables or your local secret manager. Set the other variables below from the repository root. Set the content path to the exact file the Development API is using.

   | Variable | Value |
   |---|---|
   | `DOTNET_ENVIRONMENT` | `Development` |
   | `TELEGRAM_SKIP_DATABASE` | PostgreSQL connection for `citybuilder_telegram_dev`, with host `127.0.0.1` or `::1` |
   | `TELEGRAM_SKIP_TOKEN` | The bot token |
   | `TELEGRAM_SKIP_ALLOWLIST` | `telegram-time-skip/allowlist.local.json` |
   | `TELEGRAM_SKIP_CONTENT` | The API's content file, for example `server/content/era1-content.json` |

6. Start one instance with `dotnet run --project telegram-time-skip`. It polls Telegram over HTTPS and needs no inbound listener. Stop it with Ctrl+C. Keep the bot on the development machine and keep its database separate from live player data.

Unknown senders and group messages are ignored. Invalid allowlist files stop the bot. Regular game credentials and the public API provide no way to invoke a skip. The bot checks that each mapped UUID still belongs to a development account. Bot skips write ordinary settlement ledger entries and a replay receipt, without recording player sessions or gameplay analytics.

## Tests

Run `dotnet test telegram-time-skip/tests` for command parsing, identity, authorization and configuration tests. The tests use no live Telegram account.
