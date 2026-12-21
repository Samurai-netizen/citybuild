-- Prunes client_error_reports older than the 30-day privacy policy retention window (M1-13, core-instructions/12-decisions.md 059).
-- Run daily via cron on the VPS against citybuilder_prod and citybuilder_staging.

DELETE FROM client_error_reports
WHERE received_at < (NOW() AT TIME ZONE 'UTC') - INTERVAL '30 days';
