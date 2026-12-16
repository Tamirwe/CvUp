-- DEV ONLY: lets the agent change data, but not the schema. Schema changes go
-- through tools/migrate.ps1, so each one is kept as a file that also reaches prod.
-- Run through tools/setup-roles.ps1, which passes the password in AGENT_RW_PASSWORD.
\getenv rw_password AGENT_RW_PASSWORD

SELECT 'CREATE ROLE cvup_agent_dev' WHERE NOT EXISTS
    (SELECT 1 FROM pg_roles WHERE rolname = 'cvup_agent_dev') \gexec

ALTER ROLE cvup_agent_dev WITH LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION
    NOBYPASSRLS CONNECTION LIMIT 5 PASSWORD :'rw_password';
ALTER ROLE cvup_agent_dev SET statement_timeout = '5min';
ALTER ROLE cvup_agent_dev SET lock_timeout = '10s';
ALTER ROLE cvup_agent_dev SET idle_in_transaction_session_timeout = '60s';

GRANT USAGE ON SCHEMA public TO cvup_agent_dev;
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO cvup_agent_dev;
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO cvup_agent_dev;

-- Only migrate.ps1 writes here.
REVOKE INSERT, UPDATE, DELETE ON public.schema_migrations FROM cvup_agent_dev;
