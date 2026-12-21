# VPS, DNS, and First-Time Account Setup (Manual Checklist)

This numbered checklist sets up the **f3cloud Helsinki** KVM VPS, free HTTPS hostnames (**DuckDNS** or `sslip.io`), isolated PostgreSQL 18.6 roles/databases for **staging** and **production**, secrets under `/etc/citybuilder/`, and the **Telegram bot** used for uptime alerts (`core-instructions/12-decisions.md`, decision 059).

Complete these steps once before running the first deploy.

## Plan choice and expected capacity

| f3cloud Helsinki plan | Specs | Estimated capacity | Notes |
|---|---|---|---|
| **£3.75/mo (recommended)** | 1 vCPU Ryzen 9 5950X, 2 GB RAM, 30 GB NVMe, 1 Gbps, 32 TB | ~500–1,500 DAU (~30–80 concurrent players) | Runs `api-prod`, `api-staging`, `postgres:18.6`, and `caddy:2-alpine` together with room for 14-day backups and zero-risk deploys. |
| **£2.15/mo (minimal)** | 1 vCPU Ryzen 9 3900, 1 GB RAM, 10 GB NVMe, 125 Mbps, 1 TB | ~50–150 DAU (~5–15 concurrent players) | Requires 1 GB swap and lower memory limits (commented in `deploy/env.example`); tight on 10 GB disk during deploys and backups. |

## Numbered setup steps

1. **Provision the VPS:** Create a KVM VPS in **Helsinki** on f3cloud with **Ubuntu 24.04 LTS**, adding your SSH public key. Record the IPv4 address (`<VPS_IP>`).
2. **Create DNS hostnames (free HTTPS without buying a domain):**
   - **Recommended — DuckDNS:** Sign in at `https://www.duckdns.org`, create two subdomains (for example `<slug>-api.duckdns.org` and `<slug>-staging.duckdns.org`), and point both to `<VPS_IP>`. Because DuckDNS decouples the hostname from the IP, upgrading or moving VPS later does not require rebuilding the Android client.
   - **Zero-signup fallback — `sslip.io`:** Replace dots in `<VPS_IP>` with dashes and use `api.<ip-dashes>.sslip.io` and `staging.<ip-dashes>.sslip.io` (for example `api.203-0-113-10.sslip.io`).
3. **Harden SSH and firewall on the VPS:**
   ```bash
   ssh root@<VPS_IP>
   apt-get update && apt-get upgrade -y
   apt-get install -y ufw curl ca-certificates python3
   ufw allow OpenSSH
   ufw allow 80/tcp
   ufw allow 443/tcp
   ufw --force enable
   ```
   *(If on the £2.15 / 1 GB RAM plan, add a 1 GB swap file: `fallocate -l 1G /swapfile && chmod 600 /swapfile && mkswap /swapfile && swapon /swapfile && echo '/swapfile none swap sw 0 0' >> /etc/fstab`.)*
4. **Install Docker Engine and the Compose plugin:**
   ```bash
   curl -fsSL https://get.docker.com | sh
   docker --version && docker compose version
   ```
5. **Generate distinct secrets and create `/etc/citybuilder/` (root-only, `chmod 600`):**
   ```bash
   install -d -m 700 /etc/citybuilder
   PG_ADMIN_PASS="$(openssl rand -base64 32 | tr -dc 'A-Za-z0-9' | head -c 32)"
   PG_PROD_PASS="$(openssl rand -base64 32 | tr -dc 'A-Za-z0-9' | head -c 32)"
   PG_STAGING_PASS="$(openssl rand -base64 32 | tr -dc 'A-Za-z0-9' | head -c 32)"
   PROD_SIGNING_KEY="$(openssl rand -base64 48)"
   STAGING_SIGNING_KEY="$(openssl rand -base64 48)"
   ```
   Write the three files following `deploy/env.example`:
   - `/etc/citybuilder/compose.env` (`PROD_DOMAIN`, `STAGING_DOMAIN`, `ACME_EMAIL`, `POSTGRES_ADMIN_USER=postgres`, `POSTGRES_ADMIN_PASSWORD`, `PROD_IMAGE_TAG=initial`, `STAGING_IMAGE_TAG=initial`)
   - `/etc/citybuilder/prod.env` (`ConnectionStrings__CityBuilder` for `citybuilder_prod`, `Auth__SigningKey` = `PROD_SIGNING_KEY`)
   - `/etc/citybuilder/staging.env` (`ConnectionStrings__CityBuilder` for `citybuilder_staging`, `Auth__SigningKey` = `STAGING_SIGNING_KEY`)
   Lock down permissions:
   ```bash
   chmod 600 /etc/citybuilder/compose.env /etc/citybuilder/prod.env /etc/citybuilder/staging.env
   ```
6. **Start PostgreSQL once and create the isolated staging and production databases/roles:**
   Copy `deploy/docker-compose.prod.yml` and `deploy/Caddyfile` to `/opt/citybuilder/deploy/` (or let step 7 copy them), start `postgres`, and create the two roles and databases:
   ```bash
   docker compose -f /opt/citybuilder/deploy/docker-compose.prod.yml --env-file /etc/citybuilder/compose.env up -d postgres
   docker compose -f /opt/citybuilder/deploy/docker-compose.prod.yml --env-file /etc/citybuilder/compose.env exec -T postgres \
     psql -U postgres -d postgres -v ON_ERROR_STOP=1 <<SQL
   CREATE ROLE citybuilder_prod LOGIN PASSWORD '${PG_PROD_PASS}';
   CREATE DATABASE citybuilder_prod OWNER citybuilder_prod;
   CREATE ROLE citybuilder_staging LOGIN PASSWORD '${PG_STAGING_PASS}';
   CREATE DATABASE citybuilder_staging OWNER citybuilder_staging;
   SQL
   ```
7. **Deploy staging first, then production (from your laptop):**
   ```bash
   DEPLOY_HOST=root@<VPS_IP> bash scripts/ops/deploy.sh staging
   DEPLOY_HOST=root@<VPS_IP> bash scripts/ops/deploy.sh production
   ```
   Caddy automatically obtains Let's Encrypt certificates for both hostnames on first start. Both commands finish only when `https://<domain>/health` answers `200 Healthy`.
8. **Create the Telegram alert bot (for uptime checks):**
   - Message `@BotFather` on Telegram → `/newbot` → copy the bot token (`TELEGRAM_BOT_TOKEN`).
   - Send one message to your new bot, then open `https://api.telegram.org/bot<TELEGRAM_BOT_TOKEN>/getUpdates` to copy your numeric `chat.id` (`TELEGRAM_CHAT_ID`).
   - Store them in `/etc/citybuilder/alerts.env` (`chmod 600`) or on an external machine/cron running `scripts/ops/uptime-check.sh` every 5 minutes (see `docs/operations/README.md`).
9. **Enable automated daily backups on the VPS:**
   Install the daily cron entry pointing to `scripts/ops/backup-db.sh` as described in `docs/operations/README.md` → Backups, and run one test backup immediately.
