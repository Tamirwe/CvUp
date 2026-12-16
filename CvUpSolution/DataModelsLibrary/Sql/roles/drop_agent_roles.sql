-- Removes the agent logins. They own no objects, so only their grants are dropped.
-- Run by hand as the database admin, in each environment where they exist.
SELECT format('DROP OWNED BY %I', rolname) FROM pg_roles
WHERE rolname IN ('cvup_agent_ro', 'cvup_agent_dev') \gexec
DROP ROLE IF EXISTS cvup_agent_ro;
DROP ROLE IF EXISTS cvup_agent_dev;

-- The migration log is left in place. To remove it as well:
-- DROP TABLE public.schema_migrations;
