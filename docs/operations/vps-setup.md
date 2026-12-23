# VPS, DNS, and First-Time Account Setup (Manual Checklist)

This numbered checklist sets up the **f3cloud Helsinki** KVM VPS, free HTTPS hostnames (**DuckDNS** or `sslip.io`), isolated PostgreSQL 18.6 roles/databases for **staging** and **production**, secrets under `/etc/citybuilder/`, and the **Telegram bot** used for uptime alerts (`core-instructions/12-decisions.md`, decision 059).

Complete these steps once before running the first deploy. Follow the checklist for the operating system you install: [Ubuntu 24.04 LTS](#numbered-setup-steps-ubuntu-2404-lts) [Debian 13 / 12](#numbered-setup-steps-debian-13-trixie-or-debian-12-bookworm), or [AlmaLinux 10 / 9](#numbered-setup-steps-almalinux-10-or-9). The plan choice below applies to both.

## Plan choice and expected capacity

| f3cloud Helsinki plan | Specs | Estimated capacity | Notes |
|---|---|---|---|
| **£3.75/mo (recommended)** | 1 vCPU Ryzen 9 5950X, 2 GB RAM, 30 GB NVMe, 1 Gbps, 32 TB | ~500–1,500 DAU (~30–80 concurrent players) | Runs `api-prod`, `api-staging`, `postgres:18.6`, and `caddy:2-alpine` together with room for 14-day backups and zero-risk deploys. |
| **£2.15/mo (minimal)** | 1 vCPU Ryzen 9 3900, 1 GB RAM, 10 GB NVMe, 125 Mbps, 1 TB | ~50–150 DAU (~5–15 concurrent players) | Requires 1 GB swap and lower memory limits (commented in `deploy/env.example`); tight on 10 GB disk during deploys and backups. |

## Numbered setup steps (Ubuntu 24.04 LTS)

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

## Numbered setup steps (Debian 13 "trixie" or Debian 12 "bookworm")

The same setup on Debian. Debian's minimal images ship fewer packages than Ubuntu's: no `ufw`, often no `curl`, `python3` or `cron`, and security updates are not always applied automatically. The steps below install them. Run every command on the VPS as `root` unless the step says "from your laptop".

1. **Provision the VPS:** Create a KVM VPS in **Helsinki** on f3cloud with **Debian 13 (trixie)**; Debian 12 (bookworm) works the same. Add your SSH public key. Record the IPv4 address (`<VPS_IP>`).
2. **Create DNS hostnames (free HTTPS without buying a domain):**
   - **Recommended — DuckDNS:** Sign in at `https://www.duckdns.org`, create two subdomains (for example `<slug>-api.duckdns.org` and `<slug>-staging.duckdns.org`), and point both to `<VPS_IP>`. Moving to another VPS later then needs only a DuckDNS update, not a new Android build.
   - **Zero-signup fallback — `sslip.io`:** Replace dots in `<VPS_IP>` with dashes and use `api.<ip-dashes>.sslip.io` and `staging.<ip-dashes>.sslip.io` (for example `api.203-0-113-10.sslip.io`).
   - **Check from your laptop** that both names answer with `<VPS_IP>` before step 7: `dig +short <prod-host>` and `dig +short <staging-host>`.
3. **Update the system and install the base packages:**
   ```bash
   ssh root@<VPS_IP>
   apt-get update && apt-get full-upgrade -y
   apt-get install -y ufw curl ca-certificates openssl python3 cron unattended-upgrades systemd-timesyncd
   systemctl enable --now cron systemd-timesyncd
   dpkg-reconfigure -f noninteractive unattended-upgrades   # turn on automatic security updates
   timedatectl                                             # "System clock synchronized: yes" (certificates need a correct clock)
   ```
   If `apt-get upgrade` installed a new kernel, `reboot` and reconnect before going on.
4. **Turn on the firewall:**
   ```bash
   ufw allow 22/tcp
   ufw allow 80/tcp
   ufw allow 443/tcp
   ufw --force enable
   ufw status
   ```
   Allow port 22 **before** `enable`, or you lock yourself out of SSH. Ports that Docker publishes skip `ufw` rules; only Caddy publishes ports (80 and 443), and PostgreSQL stays on Docker's internal network.
   *(If on the £2.15 / 1 GB RAM plan, add a 1 GB swap file: `fallocate -l 1G /swapfile && chmod 600 /swapfile && mkswap /swapfile && swapon /swapfile && echo '/swapfile none swap sw 0 0' >> /etc/fstab`.)*
5. **Install Docker Engine and the Compose plugin** (the official script supports Debian 12 and 13):
   ```bash
   curl -fsSL https://get.docker.com | sh
   systemctl enable --now docker
   docker --version && docker compose version
   ```
6. **Copy the deploy files to the VPS (from your laptop, in the repository root):** step 8 needs them before the first deploy.
   ```bash
   ssh root@<VPS_IP> 'mkdir -p /opt/citybuilder/deploy /opt/citybuilder/scripts/ops'
   scp deploy/docker-compose.prod.yml deploy/Caddyfile root@<VPS_IP>:/opt/citybuilder/deploy/
   scp scripts/ops/backup-db.sh scripts/ops/restore-db.sh scripts/ops/prune-client-errors.sql root@<VPS_IP>:/opt/citybuilder/scripts/ops/
   ```
7. **Generate distinct secrets and write `/etc/citybuilder/` (root-only, `chmod 600`):**
   Run the whole block in one paste: the passwords exist only in shell variables until the files below are written. If PostgreSQL was already started by an earlier attempt, remove its empty volume first (`docker compose -f /opt/citybuilder/deploy/docker-compose.prod.yml --env-file /etc/citybuilder/compose.env down -v`), or it keeps the old admin password. Replace the three values in the first lines with your hostnames and e-mail.
   ```bash
   PROD_DOMAIN="<prod-host>"; STAGING_DOMAIN="<staging-host>"; ACME_EMAIL="<you@example.com>"
   install -d -m 700 /etc/citybuilder
   PG_ADMIN_PASS="$(openssl rand -base64 32 | tr -dc 'A-Za-z0-9' | head -c 32)"
   PG_PROD_PASS="$(openssl rand -base64 32 | tr -dc 'A-Za-z0-9' | head -c 32)"
   PG_STAGING_PASS="$(openssl rand -base64 32 | tr -dc 'A-Za-z0-9' | head -c 32)"
   PROD_SIGNING_KEY="$(openssl rand -base64 48)"
   STAGING_SIGNING_KEY="$(openssl rand -base64 48)"
   umask 077
   cat > /etc/citybuilder/compose.env <<EOF
   PROD_DOMAIN=${PROD_DOMAIN}
   STAGING_DOMAIN=${STAGING_DOMAIN}
   ACME_EMAIL=${ACME_EMAIL}
   POSTGRES_ADMIN_USER=postgres
   POSTGRES_ADMIN_PASSWORD=${PG_ADMIN_PASS}
   PROD_IMAGE_TAG=initial
   STAGING_IMAGE_TAG=initial
   EOF
   cat > /etc/citybuilder/prod.env <<EOF
   ConnectionStrings__CityBuilder=Host=postgres;Port=5432;Database=citybuilder_prod;Username=citybuilder_prod;Password=${PG_PROD_PASS}
   Auth__SigningKey=${PROD_SIGNING_KEY}
   EOF
   cat > /etc/citybuilder/staging.env <<EOF
   ConnectionStrings__CityBuilder=Host=postgres;Port=5432;Database=citybuilder_staging;Username=citybuilder_staging;Password=${PG_STAGING_PASS}
   Auth__SigningKey=${STAGING_SIGNING_KEY}
   EOF
   chmod 600 /etc/citybuilder/compose.env /etc/citybuilder/prod.env /etc/citybuilder/staging.env
   ```
   On the £2.15 plan, also add the memory limits commented in `deploy/env.example` to `compose.env`.
8. **Start PostgreSQL once and create the isolated staging and production databases/roles** (the first two lines read the passwords back from the files written in step 7):
   ```bash
   PG_PROD_PASS="$(sed -n 's/.*Password=\([A-Za-z0-9]*\).*/\1/p' /etc/citybuilder/prod.env)"
   PG_STAGING_PASS="$(sed -n 's/.*Password=\([A-Za-z0-9]*\).*/\1/p' /etc/citybuilder/staging.env)"
   docker compose -f /opt/citybuilder/deploy/docker-compose.prod.yml --env-file /etc/citybuilder/compose.env up -d --wait postgres
   docker compose -f /opt/citybuilder/deploy/docker-compose.prod.yml --env-file /etc/citybuilder/compose.env exec -T postgres \
     psql -U postgres -d postgres -v ON_ERROR_STOP=1 <<SQL
   CREATE ROLE citybuilder_prod LOGIN PASSWORD '${PG_PROD_PASS}';
   CREATE DATABASE citybuilder_prod OWNER citybuilder_prod;
   CREATE ROLE citybuilder_staging LOGIN PASSWORD '${PG_STAGING_PASS}';
   CREATE DATABASE citybuilder_staging OWNER citybuilder_staging;
   SQL
   ```
   Then close the session (`exit`); the passwords now live only in `/etc/citybuilder/`.
9. **Deploy staging first, then production (from your laptop):**
   ```bash
   DEPLOY_HOST=root@<VPS_IP> bash scripts/ops/deploy.sh staging
   DEPLOY_HOST=root@<VPS_IP> bash scripts/ops/deploy.sh production
   ```
   Caddy obtains Let's Encrypt certificates for both hostnames on first start. Both commands finish only when `https://<domain>/health` answers `200 Healthy`. The image is built for `linux/amd64`; on an Apple Silicon Mac, Docker Desktop emulates it, so the first build is slow.
10. **Create the Telegram alert bot (for uptime checks):**
    - Message `@BotFather` on Telegram → `/newbot` → copy the bot token (`TELEGRAM_BOT_TOKEN`).
    - Send one message to your new bot, then open `https://api.telegram.org/bot<TELEGRAM_BOT_TOKEN>/getUpdates` to copy your numeric `chat.id` (`TELEGRAM_CHAT_ID`).
    - Run `scripts/ops/uptime-check.sh` every 5 minutes from a machine **outside** the VPS, so a full VPS outage still raises an alert (see `docs/operations/README.md` → Uptime check and Telegram alerts).
11. **Enable automated daily backups on the VPS:**
    The scripts are already in `/opt/citybuilder/scripts/ops/` (step 6). Add the cron entries from `docs/operations/README.md` → Backups with `crontab -e`, then run one test backup immediately:
    ```bash
    bash /opt/citybuilder/scripts/ops/backup-db.sh citybuilder_prod && ls -l /var/backups/citybuilder/
    ```

## Numbered setup steps (AlmaLinux 10 or 9)

The same setup on AlmaLinux, a Red Hat Enterprise Linux (RHEL) rebuild. It differs from Ubuntu and Debian in four ways: packages come from `dnf`, the firewall is `firewalld` instead of `ufw`, SELinux is usually on (enforcing) and stays on, and Docker comes from Docker's own RHEL repository (the `get.docker.com` script does not support AlmaLinux). Run every command on the VPS as `root` unless the step says "from your laptop".

1. **Provision the VPS:** Create a KVM VPS in **Helsinki** on f3cloud with **AlmaLinux 10**; AlmaLinux 9 works the same. Add your SSH public key. Record the IPv4 address (`<VPS_IP>`).
2. **Create DNS hostnames (free HTTPS without buying a domain):**
   - **Recommended — DuckDNS:** Sign in at `https://www.duckdns.org`, create two subdomains (for example `<slug>-api.duckdns.org` and `<slug>-staging.duckdns.org`), and point both to `<VPS_IP>`. Moving to another VPS later then needs only a DuckDNS update, not a new Android build.
   - **Zero-signup fallback — `sslip.io`:** Replace dots in `<VPS_IP>` with dashes and use `api.<ip-dashes>.sslip.io` and `staging.<ip-dashes>.sslip.io` (for example `api.203-0-113-10.sslip.io`).
   - **Check from your laptop** that both names answer with `<VPS_IP>` before step 9: `dig +short <prod-host>` and `dig +short <staging-host>`.
3. **Update the system and install the base packages:**
   ```bash
   ssh root@<VPS_IP>
   dnf -y upgrade
   dnf -y install dnf-plugins-core curl ca-certificates openssl python3 tar \
     cronie chrony firewalld dnf-automatic policycoreutils-python-utils
   systemctl enable --now crond chronyd
   sed -i 's/^upgrade_type.*/upgrade_type = security/; s/^apply_updates.*/apply_updates = yes/' /etc/dnf/automatic.conf
   systemctl enable --now dnf-automatic.timer             # automatic security updates
   timedatectl                                             # "System clock synchronized: yes" (certificates need a correct clock)
   getenforce                                              # "Enforcing": leave it on; "Disabled" on some provider images
   ```
   If `dnf upgrade` installed a new kernel, `reboot` and reconnect before going on.
4. **Turn on the firewall:**
   ```bash
   systemctl enable --now firewalld
   firewall-cmd --permanent --add-service=ssh
   firewall-cmd --permanent --add-service=http
   firewall-cmd --permanent --add-service=https
   firewall-cmd --reload
   firewall-cmd --list-services                            # ssh http https (plus any defaults)
   ```
   Ports that Docker publishes skip the `firewalld` zone rules; only Caddy publishes ports (80 and 443), and PostgreSQL stays on Docker's internal network.
   *(If on the £2.15 / 1 GB RAM plan, add a 1 GB swap file. AlmaLinux uses XFS, which rejects swap files made with `fallocate`, so use `dd`: `dd if=/dev/zero of=/swapfile bs=1M count=1024 && chmod 600 /swapfile && mkswap /swapfile && swapon /swapfile && echo '/swapfile none swap sw 0 0' >> /etc/fstab`.)*
5. **Install Docker Engine and the Compose plugin** from Docker's RHEL repository. Remove Podman first; it conflicts with Docker's packages:
   ```bash
   dnf -y remove podman buildah runc || true
   dnf config-manager --add-repo https://download.docker.com/linux/rhel/docker-ce.repo
   dnf -y install docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin iptables-nft
   systemctl restart firewalld
   systemctl enable --now docker
   docker --version && docker compose version && docker run --rm hello-world
   ```
   `iptables-nft` is listed explicitly: on AlmaLinux 10 the Docker packages do not pull it in. Docker creates its network rules through `firewalld`, which checks for `iptables` only when it starts, so restart `firewalld` after the install and before starting Docker. Otherwise `docker.service` fails with `failed to create NAT chain DOCKER: COMMAND_FAILED: INVALID_IPV: 'ipv4' is not a valid backend or is unavailable`. If `semodule` usage text and `can't read /etc/selinux//contexts/customizable_types` appear during the install, the image has SELinux disabled; that is harmless here.
6. **Copy the deploy files to the VPS (from your laptop, in the repository root):** step 8 needs them before the first deploy.
   ```bash
   ssh root@<VPS_IP> 'mkdir -p /opt/citybuilder/deploy /opt/citybuilder/scripts/ops'
   scp deploy/docker-compose.prod.yml deploy/Caddyfile root@<VPS_IP>:/opt/citybuilder/deploy/
   scp scripts/ops/backup-db.sh scripts/ops/restore-db.sh scripts/ops/prune-client-errors.sql root@<VPS_IP>:/opt/citybuilder/scripts/ops/
   ```
   **Only if `getenforce` prints `Enforcing`** (some provider images ship with SELinux `Disabled`; then skip this), give the deploy folder the SELinux label for container files, so Caddy can always read the mounted `Caddyfile` (the rule also covers the copies `deploy.sh` makes on every deploy):
   ```bash
   semanage fcontext -a -t container_file_t '/opt/citybuilder/deploy(/.*)?'
   restorecon -Rv /opt/citybuilder/deploy
   ```
7. **Generate distinct secrets and write `/etc/citybuilder/` (root-only, `chmod 600`):**
   Run the whole block in one paste: the passwords exist only in shell variables until the files below are written. If PostgreSQL was already started by an earlier attempt, remove its empty volume first (`docker compose -f /opt/citybuilder/deploy/docker-compose.prod.yml --env-file /etc/citybuilder/compose.env down -v`), or it keeps the old admin password. Replace the three values in the first lines with your hostnames and e-mail.
   ```bash
   PROD_DOMAIN="<prod-host>"; STAGING_DOMAIN="<staging-host>"; ACME_EMAIL="<you@example.com>"
   install -d -m 700 /etc/citybuilder
   PG_ADMIN_PASS="$(openssl rand -base64 32 | tr -dc 'A-Za-z0-9' | head -c 32)"
   PG_PROD_PASS="$(openssl rand -base64 32 | tr -dc 'A-Za-z0-9' | head -c 32)"
   PG_STAGING_PASS="$(openssl rand -base64 32 | tr -dc 'A-Za-z0-9' | head -c 32)"
   PROD_SIGNING_KEY="$(openssl rand -base64 48)"
   STAGING_SIGNING_KEY="$(openssl rand -base64 48)"
   umask 077
   cat > /etc/citybuilder/compose.env <<EOF
   PROD_DOMAIN=${PROD_DOMAIN}
   STAGING_DOMAIN=${STAGING_DOMAIN}
   ACME_EMAIL=${ACME_EMAIL}
   POSTGRES_ADMIN_USER=postgres
   POSTGRES_ADMIN_PASSWORD=${PG_ADMIN_PASS}
   PROD_IMAGE_TAG=initial
   STAGING_IMAGE_TAG=initial
   EOF
   cat > /etc/citybuilder/prod.env <<EOF
   ConnectionStrings__CityBuilder=Host=postgres;Port=5432;Database=citybuilder_prod;Username=citybuilder_prod;Password=${PG_PROD_PASS}
   Auth__SigningKey=${PROD_SIGNING_KEY}
   EOF
   cat > /etc/citybuilder/staging.env <<EOF
   ConnectionStrings__CityBuilder=Host=postgres;Port=5432;Database=citybuilder_staging;Username=citybuilder_staging;Password=${PG_STAGING_PASS}
   Auth__SigningKey=${STAGING_SIGNING_KEY}
   EOF
   chmod 600 /etc/citybuilder/compose.env /etc/citybuilder/prod.env /etc/citybuilder/staging.env
   ```
   On the £2.15 plan, also add the memory limits commented in `deploy/env.example` to `compose.env`.
8. **Start PostgreSQL once and create the isolated staging and production databases/roles** (the first two lines read the passwords back from the files written in step 7):
   ```bash
   PG_PROD_PASS="$(sed -n 's/.*Password=\([A-Za-z0-9]*\).*/\1/p' /etc/citybuilder/prod.env)"
   PG_STAGING_PASS="$(sed -n 's/.*Password=\([A-Za-z0-9]*\).*/\1/p' /etc/citybuilder/staging.env)"
   docker compose -f /opt/citybuilder/deploy/docker-compose.prod.yml --env-file /etc/citybuilder/compose.env up -d --wait postgres
   docker compose -f /opt/citybuilder/deploy/docker-compose.prod.yml --env-file /etc/citybuilder/compose.env exec -T postgres \
     psql -U postgres -d postgres -v ON_ERROR_STOP=1 <<SQL
   CREATE ROLE citybuilder_prod LOGIN PASSWORD '${PG_PROD_PASS}';
   CREATE DATABASE citybuilder_prod OWNER citybuilder_prod;
   CREATE ROLE citybuilder_staging LOGIN PASSWORD '${PG_STAGING_PASS}';
   CREATE DATABASE citybuilder_staging OWNER citybuilder_staging;
   SQL
   ```
   Then close the session (`exit`); the passwords now live only in `/etc/citybuilder/`.
9. **Deploy staging first, then production (from your laptop):**
   ```bash
   DEPLOY_HOST=root@<VPS_IP> bash scripts/ops/deploy.sh staging
   DEPLOY_HOST=root@<VPS_IP> bash scripts/ops/deploy.sh production
   ```
   Caddy obtains Let's Encrypt certificates for both hostnames on first start. Both commands finish only when `https://<domain>/health` answers `200 Healthy`. The image is built for `linux/amd64`; on an Apple Silicon Mac, Docker Desktop emulates it, so the first build is slow. If Caddy fails to start with `permission denied` on `/etc/caddy/Caddyfile`, rerun the two SELinux commands from step 6 (`ausearch -m avc -ts recent` shows the denial).
10. **Create the Telegram alert bot (for uptime checks):**
    - Message `@BotFather` on Telegram → `/newbot` → copy the bot token (`TELEGRAM_BOT_TOKEN`).
    - Send one message to your new bot, then open `https://api.telegram.org/bot<TELEGRAM_BOT_TOKEN>/getUpdates` to copy your numeric `chat.id` (`TELEGRAM_CHAT_ID`).
    - Run `scripts/ops/uptime-check.sh` every 5 minutes from a machine **outside** the VPS, so a full VPS outage still raises an alert (see `docs/operations/README.md` → Uptime check and Telegram alerts).
11. **Enable automated daily backups on the VPS:**
    The scripts are already in `/opt/citybuilder/scripts/ops/` (step 6). Add the cron entries from `docs/operations/README.md` → Backups with `crontab -e` (served by `crond`, installed in step 3), then run one test backup immediately:
    ```bash
    bash /opt/citybuilder/scripts/ops/backup-db.sh citybuilder_prod && ls -l /var/backups/citybuilder/
    ```
