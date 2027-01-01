# Relay.Checks

Last updated: CR-0037-T5

Relay.Checks verifies Linux CPU counters, bounded history, authentication over loopback HTTP and fresh or stale widget rendering. Run the focused commands in [Relay setup](../../server-monitoring/README.md).

The registry checks cover token enforcement, module discovery, typed fixtures, missing readings, and unknown metric IDs. The Node tests also verify the catalog status and sample labels.

The deck tests cover all grid edges, exact 80-cell coverage, contact and collisions, anchored placement, display-scale-independent snapping, draft restoration and versioned layout export and reload. The Chrome smoke covers editing and moving a duplicate CPU widget while the deck uses a fixture connection.

The activity checks cover restart, missing readings versus observed zero, the exact rolling boundary, UTC midnight, expiry, range resolution and HTTP authorization. A Node check covers shared requests for duplicate widget ranges.

Menu checks cover workspace migration, deck persistence failures, library filters and cancellation of requests on a profile switch. Alert checks cover consecutive observations, stale or missing data, recovery, authorization, exact CORS origin and persisted acknowledgement.
