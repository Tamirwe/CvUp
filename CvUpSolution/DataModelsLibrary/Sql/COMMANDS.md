<div dir="rtl">

# Example requests for the database agent

Type a request in the Claude Code chat, in your own words, in English or Hebrew. Start with `/db` to make sure
the agent follows the procedure. If you don't name an environment, dev is assumed. Replace the names, numbers
and dates in the examples as needed.

## Importing a prod backup

Close the local API and pgAdmin before the import.

```text
Import the backup cvupdb_2027-01-10-01-00.sql.gz from Downloads into dev
The import stopped in the middle. Find out why and continue it
Which old databases are left from earlier imports, and how big are they?
Delete the database cvupdb_before_20261216_1219
```

## Questions and reports

```text
How many CVs came in each month over the last year?
How many candidates are in each stage of the open positions?
Which open positions got no new candidate in the last 30 days?
What is the state of job_queue? Are any jobs stuck or failed?
```

## Schema changes

```text
Add a phone2 column to the candidates table, text, optional
Add an index to sent_emails on candidate_id
Show me the migration before you run it
Update the C# models after the migration and make sure the build passes
```

## Data fixes

```text
How many candidates have no CV at all? Only count, don't change anything
On dev, correct cands_count in the positions table to the real number, and first show me how many rows will change
Turn this fix into a migration, so it also runs on prod
```

## Performance and maintenance

```text
This query is slow. Find out why and suggest an index: <paste the query>
What are the largest tables, and how much space do the indexes take?
Which indexes are hardly used?
```

## Moving changes to prod

This needs a connection to prod, which is not set up yet. You run the commands that change prod yourself, in a
terminal. The agent prepares them.

```text
Which migrations have not run on prod yet?
Compare the schema of dev and prod
Prepare the steps for moving the missing migrations to prod, including how to undo them
I ran the migrations on prod. Check that the schemas are the same
```

## Good to know

- **Personal data:** the agent can't see names, emails, phone numbers or CV text, not even on dev. Ask for counts or ids.
- **Checking only:** when you don't want a change, write "only check" or "don't change anything".
- **Deleting:** give the full name of what should be deleted.

</div>
