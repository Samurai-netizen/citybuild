# Operations Runbook

This folder documents how **CityBuilder** (`CityBuilder.Api` + PostgreSQL 18.6 + Caddy 2) is hosted, deployed, monitored, backed up, and restored (`core-instructions/12-decisions.md`, decision 059).

| Page | Purpose |
|---|---|
| `docs/operations/vps-setup.md` | Numbered first-time manual checklist (f3cloud Helsinki VPS, DuckDNS/`sslip.io` HTTPS, Docker, secrets, isolated DBs, Telegram bot) |
| `docs/operations/restore-drill.md` | Evidence log of the executed backup & restore drill against PostgreSQL 18.6 |

## Environments and hosting architecture

- **Provider (initial closed alpha):** single **f3cloud** Helsinki KVM VPS (£3.75/mo recommended: 1 vCPU Ryzen 9 5950X, 2 GB RAM, 30 GB NVMe, ~500–1,500 DAU; £2.15/mo 1 GB RAM / 10 GB NVMe minimal single-env option).
- **Stack (`deploy/docker-compose.prod.yml`):**
  - `postgres` (`postgres:18.6`, volume at `/var/lib/postgresql`) hosting two isolated databases and roles: `citybuilder_prod` and `citybuilder_staging`.
  - `api-prod` and `api-staging` built from the repository root `Dockerfile` (non-root user, `ASPNETCORE_ENVIRONMENT=Production`, dev login and OpenAPI disabled).
  - `caddy` (`caddy:2-alpine`, `deploy/Caddyfile`) terminating HTTPS on ports 80/443 with automatic Let's Encrypt certificates for both `PROD_DOMAIN` and `STAGING_DOMAIN`.
- **Who can deploy:** the owner only, over SSH using `scripts/ops/deploy.sh`.
- **Secrets:** root-only `/etc/citybuilder/{compose,prod,staging}.env` (`chmod 600`), never committed to git or baked into images.
- **Provider neutrality (G33):** all containers and scripts use standard PostgreSQL connection strings and Docker Compose. Migrating later to a Russian cloud with managed PostgreSQL (152-FZ, decision G33) requires only dumping/restoring the database and updating `/etc/citybuilder/*.env`.

## Deploy

Deploy staging first, smoke-test it, then deploy production:

```bash
DEPLOY_HOST=root@<VPS_IP> bash scripts/ops/deploy.sh staging
DEPLOY_HOST=root@<VPS_IP> bash scripts/ops/deploy.sh production
```

What `scripts/ops/deploy.sh` does:
1. Builds `Dockerfile` for `linux/amd64` with tag `<utc-timestamp>-<short-sha>` (or a custom tag passed as argument 2).
2. Copies `deploy/docker-compose.prod.yml` and `deploy/Caddyfile` to `/opt/citybuilder/deploy/`.
3. Streams the built image over SSH (`docker save | gzip | ssh ... docker load`) — no container registry required.
4. Runs pending EF Core migrations explicitly via `docker run --rm ... <image> --migrate` before touching the live API container (`Database:ApplyMigrationsAtStartup` stays `false` in Production).
5. Updates `STAGING_IMAGE_TAG` or `PROD_IMAGE_TAG` in `/etc/citybuilder/compose.env`, recreates the target API container, and polls `https://<domain>/health` for `200 Healthy`.
6. Automatically rolls back to the previous image tag if `/health` does not answer `Healthy` within 45 seconds.

## Roll back

- **Automatic rollback:** if `/health` fails during `scripts/ops/deploy.sh`, the script restores the previous image tag automatically.
- **Manual rollback to a previous image tag:**
  1. List cached images on the VPS: `ssh root@<VPS_IP> "docker images citybuilder-api"`
  2. Set `PROD_IMAGE_TAG` (or `STAGING_IMAGE_TAG`) in `/etc/citybuilder/compose.env` to the known-good tag and restart the container:
     ```bash
     ssh root@<VPS_IP> "docker compose -f /opt/citybuilder/deploy/docker-compose.prod.yml --env-file /etc/citybuilder/compose.env up -d --no-deps api-prod"
     ```
  3. Verify `curl -fsS https://<PROD_DOMAIN>/health` prints `Healthy`.
  4. **Database note:** EF Core migrations are forward-only; if a release contained a destructive schema change, restore the pre-deploy database backup first (see **Restore** below).

## Backups and restore

### Automated daily backups (14-day retention)

Copy `scripts/ops/backup-db.sh` and `scripts/ops/prune-client-errors.sql` to `/opt/citybuilder/scripts/ops/` on the VPS and install a root cron entry (`crontab -e`):

```cron
# Daily 03:00 UTC PostgreSQL custom-format backup (14-day local retention)
0 3 * * * bash /opt/citybuilder/scripts/ops/backup-db.sh citybuilder_prod >> /var/log/citybuilder-backup.log 2>&1
15 3 * * * bash /opt/citybuilder/scripts/ops/backup-db.sh citybuilder_staging >> /var/log/citybuilder-backup.log 2>&1
# Daily 03:30 UTC prune client_error_reports older than 30 days
30 3 * * * docker compose -f /opt/citybuilder/deploy/docker-compose.prod.yml --env-file /etc/citybuilder/compose.env exec -T postgres psql -U postgres -d citybuilder_prod -v ON_ERROR_STOP=1 < /opt/citybuilder/scripts/ops/prune-client-errors.sql >> /var/log/citybuilder-backup.log 2>&1
```

Backups are stored in `/var/backups/citybuilder/` (`chmod 600`) with matching `.sha256` checksum files. Copy the latest dump off-box periodically (`scp root@<VPS_IP>:/var/backups/citybuilder/citybuilder_prod-*.dump ./`).

### Restore

1. To test a backup safely, restore into staging or a scratch database:
   ```bash
   bash /opt/citybuilder/scripts/ops/restore-db.sh /var/backups/citybuilder/<file>.dump citybuilder_staging
   ```
2. To restore production during an incident:
   - Stop `api-prod`: `docker compose -f /opt/citybuilder/deploy/docker-compose.prod.yml --env-file /etc/citybuilder/compose.env stop api-prod`
   - Run the restore with explicit confirmation:
     ```bash
     bash /opt/citybuilder/scripts/ops/restore-db.sh /var/backups/citybuilder/<file>.dump citybuilder_prod --confirm-production
     ```
   - Start `api-prod` and verify `https://<PROD_DOMAIN>/health` returns `Healthy`.

## Rotate secrets

Rotate secrets immediately on suspected exposure, or quarterly:

1. **Rotate `Auth__SigningKey` (access token signing key):**
   - Generate a new 48-byte key: `openssl rand -base64 48`.
   - Replace `Auth__SigningKey` in `/etc/citybuilder/prod.env` (or `staging.env`).
   - Recreate the API container: `docker compose -f /opt/citybuilder/deploy/docker-compose.prod.yml --env-file /etc/citybuilder/compose.env up -d --force-recreate --no-deps api-prod`.
   - Existing access tokens become invalid immediately; clients silently obtain new access tokens on their next request using their refresh tokens (`POST /api/v1/auth/refresh`).
2. **Rotate PostgreSQL role password (`citybuilder_prod` or `citybuilder_staging`):**
   - Generate a new password: `NEW_PASS="$(openssl rand -base64 32 | tr -dc 'A-Za-z0-9' | head -c 32)"`.
   - Update the role in PostgreSQL:
     ```bash
     docker compose -f /opt/citybuilder/deploy/docker-compose.prod.yml --env-file /etc/citybuilder/compose.env exec -T postgres \
       psql -U postgres -d postgres -v ON_ERROR_STOP=1 -c "ALTER ROLE citybuilder_prod WITH PASSWORD '${NEW_PASS}';"
     ```
   - Update `ConnectionStrings__CityBuilder` in `/etc/citybuilder/prod.env` and recreate `api-prod` as above.
   - Verify `https://<PROD_DOMAIN>/health` and a guest login succeed.

## Structured logs and retention (30 days)

- `CityBuilder.Api` writes structured JSON lines to stdout with UTC ISO 8601 timestamps, trace ids, and sanitized `ClientVersion` scopes (`docs/api/logs-and-correlation.md`); tokens, secrets, and display names are never logged.
- Container logs use Docker's `json-file` driver capped at `10m × 5` files per container (`deploy/docker-compose.prod.yml`), keeping disk usage bounded and rotating out older logs well within the **30-day** privacy policy retention window.
- `client_error_reports` (accepted via `POST /api/v1/client-errors`, authenticated, bounded, rate-limited, zero personal data) is pruned to **30 days** daily via `scripts/ops/prune-client-errors.sql`.

## Uptime check and Telegram alerts

Run `scripts/ops/uptime-check.sh` every 5 minutes from a host **outside** the game VPS (for example your workstation, a second cheap box, or a private scheduled runner) so full-VPS outages trigger an alert:

```bash
# Test once:
TELEGRAM_BOT_TOKEN="<token>" TELEGRAM_CHAT_ID="<chat_id>" bash scripts/ops/uptime-check.sh --test-alert

# Cron (every 5 minutes):
*/5 * * * * HEALTH_URL="https://<PROD_DOMAIN>/health" TELEGRAM_BOT_TOKEN="<token>" TELEGRAM_CHAT_ID="<chat_id>" bash /path/to/citybuild/scripts/ops/uptime-check.sh
```

The script records the last state (`up` / `down`) and sends a Telegram message on transitions (**DOWN** and **RECOVERED**).

## Relay host CPU monitoring

Relay samples CPU on the VPS and serves the Operations deck through an SSH tunnel to a loopback listener. See the [Relay setup and verification guide](../../server-monitoring/README.md).

Configure the optional activity collector with a read-only PostgreSQL login and private persistent storage. The [Relay activity setup](../../server-monitoring/README.md#enable-game-activity-and-history) gives the grants, retention and rollback procedure.

Use the [Relay update and rollback procedure](../../server-monitoring/README.md#update-or-roll-back) to switch releases independently of the game service. Keep the activity and alert data outside the publish directory.

## Opening the funnel, retention, and stalls report

The funnel and retention report runs **read-only** from your machine against an SSH tunnel to PostgreSQL (or against a local copy of a daily backup), never exposing an analytics endpoint on the internet:

```bash
# 1. Open a local SSH tunnel to the VPS PostgreSQL container (if bound locally) or restore a backup locally:
# 2. Generate the self-contained Era I HTML report:
ConnectionStrings__CityBuilder="Host=127.0.0.1;Port=5432;Database=citybuilder_prod;Username=citybuilder_prod;Password=<password>" \
  dotnet run --project tools/MetricsReport -- \
  --out /tmp/citybuilder-era1-metrics.html \
  --content server/content/era1-content.json \
  --checkpoints server/analytics/era1-checkpoints.json \
  --exclude devtest
open /tmp/citybuilder-era1-metrics.html
```

The report includes:
- **Era I summary (`#tutorial`):** registered players, completion count/share of every Chapter 1 tutorial goal, players who claimed all of Chapter 1, aggregate Day 1 / Day 3 / Day 7 retention, and stalls grouped by refusal reason code.
- **Checkpoint explorer, Chapter 1 tutorial funnel, actions, friction (leavers' last events & last-session refusals), and cohort return table.**
