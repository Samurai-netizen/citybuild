-- Owner-runnable read-only player data export (M1-12 Part B, 152-FZ).
-- Usage: psql -v player_id='<uuid>' -f server-panel/export-player.sql
-- Outputs one JSON object for the requested player with no secret hashes, token hashes, or recovery hashes.

BEGIN TRANSACTION READ ONLY;

SELECT jsonb_pretty(
    jsonb_build_object(
        'player', (
            SELECT jsonb_build_object(
                'id', p.id,
                'createdAtUtc', p.created_at,
                'deletionRequestedAtUtc', p.deletion_requested_at,
                'deletedAtUtc', p.deleted_at
            )
            FROM players p
            WHERE p.id = :'player_id'::uuid
        ),
        'city', (
            SELECT jsonb_build_object(
                'id', c.id,
                'townName', c.town_name,
                'era', c.era,
                'purse', c.purse,
                'clockSeconds', c.clock_seconds,
                'createdAtUtc', c.created_at,
                'updatedAtUtc', c.updated_at
            )
            FROM cities c
            WHERE c.player_id = :'player_id'::uuid
        ),
        'commandReceiptCount', (
            SELECT count(*)
            FROM command_receipts r
            WHERE r.player_id = :'player_id'::uuid
        ),
        'ledgerEntries', COALESCE((
            SELECT jsonb_agg(
                jsonb_build_object(
                    'id', l.id,
                    'itemId', l.item_id,
                    'delta', l.delta,
                    'balanceAfter', l.balance_after,
                    'reason', l.reason,
                    'createdAtUtc', l.created_at
                )
                ORDER BY l.id
            )
            FROM ledger_entries l
            JOIN cities c ON c.id = l.city_id
            WHERE c.player_id = :'player_id'::uuid
        ), '[]'::jsonb)
    )
) AS player_export;

COMMIT;
