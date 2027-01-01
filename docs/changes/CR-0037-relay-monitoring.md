# CR-0037 — Relay server monitoring console

- **Status:** In progress
- **Type:** Feature
- **Requested by:** owner · **Date:** 2026-12-29
- **Milestone / era:** Era I operations, outside game progression
- **Conflicts with pillars (`22`) or the era rule (`25`):** none

## Problem / goal

Operators need live VPS and game-service metrics and enough history to investigate incidents from macOS and Windows. The owner approved the Relay desktop design and requested implementation in a new top-level folder.

## Proposal

Use `server-monitoring/` for Relay. Start with one VPS, one game service and one live metric. The first implementation slice samples host CPU every 15 seconds, reads back a timestamped history through an authenticated endpoint and displays it in the Operations deck. Use fixture data for the remaining widgets until their collectors are ready.

The proposed stack is a .NET 10 monitoring service, private time-series storage and an installable web client. Use the existing VPS with an unprivileged Linux process and a loopback listener reached through SSH. Confirm any new dependencies before adding them. Use fixtures to verify the first slice independently of production access.

Later slices follow the approved design with its strict 8×10 editor, Operations and Game activity starter decks, 22 metrics and the Monitor, Decks, Library, History, Alerts, Inbox, Server profiles, Settings and Help workflows.

## Existing telemetry and gaps

| Source | Available today | What Relay needs |
|---|---|---|
| API health and uptime check | `GET /health` and an external Telegram check that reports down and recovered transitions. | Keep the external check. Collect host uptime and CPU, memory, disk and network counters separately. |
| API and client diagnostics | Rotated container logs and bounded, authenticated client error reports. | Define bounded server request metrics for latency histograms, throughput and 5xx responses. Define DB timing and connection metrics separately. |
| Player metrics | The read-only MetricsReport uses city last-seen timestamps and gameplay events, including `session.start`. It supports excluding named test accounts. | Define which authenticated requests count toward online presence. Exclude test accounts and background polling, deduplicate players across instances and persist aggregate samples for peaks and history. |

The activity collector counts distinct authenticated players with a recorded game command in the previous five minutes. It excludes developer and deleted accounts, and snapshot polling does not contribute. It samples once per minute for the trailing 24-hour peak and UTC daily peak and keeps at least 35 days of minute counts.

## Acceptance criteria

- [x] A deterministic CPU counter fixture produces a timestamped series at 15-second intervals, including a gap when a sample is unavailable.
- [x] Unauthenticated clients cannot read the series. The Operations CPU block shows the last observed timestamp and signals stale data on disconnect.
- [ ] The CPU slice works on macOS and Windows. The collector runs separately from gameplay and has no CityBuilder database write access.
- [x] A saved deck preserves integer coordinates, allows edge contact and rejects collisions throughout the 8×10 grid. Cancel and undo restore the expected layout.
- [x] The approved menus work with fixtures, then use profile-scoped live data. History shows gaps. An alert produces one event per sustained breach and rearms after recovery.

## Out of scope

- Android implementation in the desktop release.
- Changes to gameplay, simulation, the Unity client or the public game API contract.
- OS notifications and native desktop packaging decisions until the desktop pilot establishes a need.

## Impact analysis

| Area | Impact | Files / docs |
|---|---|---|
| Engine (`04`) | No change. | — |
| Content (`23`, JSON) | No change. | — |
| API (`05`) | Separate monitoring API. Later phases may add bounded server-side instrumentation under an approved task. | `server-monitoring/` |
| Data / migration (`06`) | Store aggregate time series privately, outside the game database. | `server-monitoring/` |
| Security (`07`) | Authenticate reads over a private connection or TLS gateway. Keep collector ports and database credentials off desktop clients. Publish aggregate data with bounded labels. | `server-monitoring/`, `docs/operations/README.md` |
| Client (`09`) | Standalone desktop-facing web UI. | `server-monitoring/` |
| Docs (`19`) | Add operator setup, a rollback procedure and a worked example for adding a metric. | `server-monitoring/README.md`, `docs/operations/README.md` |
| Tests (`08`) | Use fixture counters and a controlled clock, authenticated read integration tests and desktop workflow checks. | `server-monitoring/` |

## Risks and alternatives

- Logs and the existing MetricsReport support incident triage today. A separate collector adds operational work but provides the periodic samples and alert inputs Relay needs.
- Monitoring competes for VPS resources. Bound buffers, measure CPU and storage overhead in the synthetic pilot and drop samples under overload.
- The two desktop platforms need separate install and reconnect checks. An installable web client is the initial proposal. Revisit native packaging if the pilot establishes a need.

## Tasks (filled in after approval)

| ID | Title | Model | Status |
|---|---|---|---|
| CR-0037-T1 | CPU monitoring slice | S | In review |
| CR-0037-T2 | Metric registry and query-time fixture | S | In review |
| CR-0037-T3 | Magnetic deck editor | S | In review |
| CR-0037-T4 | Game activity and retained history | S | In review |
| CR-0037-T5 | Menus and live integrations | S | In review |
| CR-0037-T6 | Synthetic pilot and desktop release preparation | S | Blocked (VPS and Windows verification) |

## CR-0037-T1 — CPU monitoring slice

Read first: the proposal and telemetry inventory above, the focused test loop in `08`, and the deploy boundary in the operations runbook.

- A. Test the Linux aggregate CPU counters and 15-second history, including missing reads and counter resets. Test denied and successful series requests and the widget’s fresh, stale and unavailable states.
- Deliver the CPU block in the Operations deck with the approved Relay styling and document the SSH setup. The broader deck editor and other metrics belong to later tasks.
- [MANUAL] Verify the existing VPS connection and check the widget from macOS and Windows.

## CR-0037-T2 — Metric registry and query-time fixture

Read first: the approved plan, phase 3, and the Relay module documentation.

- A. Test that the private catalog discovers registered modules, serves their metadata and typed series, and rejects callers without a token.
- Prove registration with a database query-time fixture. Display its sample mode in the catalog and keep the CPU collector and grid placement independent of the catalog.
- Preserve the existing CPU route for current clients. Live database instrumentation belongs to a later task.

## CR-0037-T3 — Magnetic deck editor

Read first: the approved plan, phase 4, and the Relay module documentation.

- A. Test the 8×10 placement rules, including all edges, exact coverage, deterministic anchored and unanchored placement, collision rejection, and scale-independent pointer proposals. Test draft undo, cancel and versioned save and reload.
- Add the editor to Monitor with pointer and keyboard movement, corner and control resizing, independent widget settings, missing metric placeholders and JSON export.
- [MANUAL] Check the editor in a desktop browser at two display scales, including pointer cancellation and live CPU after a layout change.

## CR-0037-T4 — Game activity and retained history

Read first: the approved plan, phase 5, and the Relay module documentation.

- A. Sample distinct players using recent authenticated command events from the shared game database. Exclude developer accounts and background polls. Use the existing PostgreSQL tooling and a read-only role.
- Retain 35 days of minute counts and expose active players, rolling 24-hour peak and UTC daily peak. Verify restart, midnight, expiry, missing samples and the private history API.
- Connect the three Operations widgets and their 1h, 24h and 30d ranges. Fetch each requested metric and range once per refresh cycle.
- [MANUAL] Confirm the read-only collector and its cost on the VPS before enabling regular sampling there.

## CR-0037-T5 — Menus and live integrations

Read first: the approved plan, phase 6, and the Relay module documentation.

- A. Build deck management, the searchable library, inspection, comparison, settings and help against the existing deck editor and registry.
- B. Scope authenticated reads and alerts to the selected server profile, rejecting results after switches. Test sustained thresholds, gaps, rearming, pause and acknowledgement.
- [MANUAL] Check menu and dialog flows on desktop with sample and authenticated data.

## CR-0037-T6 — Synthetic pilot and desktop release preparation

Read first: the approved plan, phase 7, and Relay setup.

- Run a disposable Linux and PostgreSQL pilot with synthetic commands. Compare CPU and player aggregates with source measurements, record resource use and storage growth, and verify collector outage, credential rotation and shutdown.
- Document desktop setup, version switching, rollback and a worked metric example. Treat VPS deployment, production budgets and Windows verification as separate pilot gates until the target is accessible.

## Owner approval

- **Design direction:** The owner approved the interactive Relay desktop design and asked to start implementation in a new folder under `citybuild/`.
- **Implementation approval (2026-12-29):** “Approved. Use the existing VPS and .NET 10. Start implementing the CPU widget.”
- **Delivery (2026-12-29):** “Do everything in the same PR. Continue working.” Continue Relay on PR #161.
