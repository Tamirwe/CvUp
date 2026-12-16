-- Read-only login for the agent (dev and prod). Safe to run again: run it after
-- a migration that adds tables or columns, so the grants are recalculated.
--
-- It is closed by default. The agent can read:
--   * columns that cannot hold free text (numbers, booleans, dates)
--   * the text columns listed below
-- Every other column (names, emails, phones, CV text, passwords, tokens, jsonb)
-- is refused by the server. A new text column stays hidden until it is listed.
-- Run through tools/setup-roles.ps1, which passes the password in AGENT_RO_PASSWORD.
\getenv ro_password AGENT_RO_PASSWORD

SELECT 'CREATE ROLE cvup_agent_ro' WHERE NOT EXISTS
    (SELECT 1 FROM pg_roles WHERE rolname = 'cvup_agent_ro') \gexec

ALTER ROLE cvup_agent_ro WITH LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION
    NOBYPASSRLS CONNECTION LIMIT 5 PASSWORD :'ro_password';
ALTER ROLE cvup_agent_ro SET default_transaction_read_only = on;
ALTER ROLE cvup_agent_ro SET statement_timeout = '30s';
ALTER ROLE cvup_agent_ro SET lock_timeout = '3s';
ALTER ROLE cvup_agent_ro SET idle_in_transaction_session_timeout = '60s';

GRANT USAGE ON SCHEMA public TO cvup_agent_ro;
REVOKE ALL ON ALL TABLES IN SCHEMA public FROM cvup_agent_ro;

DO $$
DECLARE
    r record;
    allowed_text text[] := ARRAY[
        'cand_pos_stages.name', 'cand_pos_stages.stage_Type',
        'cand_pos_stages.color', 'cand_pos_stages.stage_event',
        'companies.active_status',
        'cvs.file_extension',
        'emails_templates.name', 'emails_templates.stage_to_update', 'emails_templates.template_type',
        'job_queue.queue_name', 'job_queue.status',
        'keywords.name_he', 'keywords.name_en', 'keywords_groups.name',
        'parser_rules.delimiter', 'parser_rules.value_type', 'parsers.name',
        'position_candidates.stage_type',
        'position_types.type_name',
        'positions.name', 'positions.status',
        'schema_migrations.filename', 'schema_migrations.checksum', 'schema_migrations.applied_by',
        'users.permission_type', 'users.active_status'
    ];
BEGIN
    FOR r IN
        SELECT c.relname, string_agg(quote_ident(a.attname), ', ' ORDER BY a.attnum) AS cols
        FROM pg_class c
        JOIN pg_attribute a ON a.attrelid = c.oid AND a.attnum > 0 AND NOT a.attisdropped
        WHERE c.relnamespace = 'public'::regnamespace
          AND c.relkind IN ('r', 'p')
          AND (a.atttypid IN ('int2'::regtype, 'int4'::regtype, 'int8'::regtype,
                              'numeric'::regtype, 'float4'::regtype, 'float8'::regtype,
                              'bool'::regtype, 'date'::regtype,
                              'timestamp'::regtype, 'timestamptz'::regtype)
               OR c.relname || '.' || a.attname = ANY (allowed_text))
        GROUP BY c.relname
    LOOP
        EXECUTE format('GRANT SELECT (%s) ON public.%I TO cvup_agent_ro', r.cols, r.relname);
    END LOOP;
END $$;
