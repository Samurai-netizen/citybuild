-- Installs the bot's cross-city replay guard in an empty or existing dedicated development database.
DO $guard$
BEGIN
    IF current_database() <> 'citybuilder_telegram_dev' THEN
        RAISE EXCEPTION 'Time skip setup requires the citybuilder_telegram_dev database';
    END IF;
END;
$guard$;

CREATE UNIQUE INDEX IF NOT EXISTS ux_telegram_skip_request
    ON public.command_receipts (request_id)
    WHERE command_type = 'dev.telegram.offline-skip';
