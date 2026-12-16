import { PropsWithChildren, ReactNode, useEffect, useState } from "react";
import { observer } from "mobx-react";
import {
  Alert,
  Box,
  Button,
  FormControl,
  InputLabel,
  LinearProgress,
  MenuItem,
  Paper,
  Select,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableRow,
  Typography,
} from "@mui/material";
import { format } from "date-fns";
import { useStore } from "../Hooks/useStore";
import { AlertConfirmDialogEnum } from "../models/GeneralEnums";
import { IDbJob, IDbStatus } from "../models/GeneralModels";

const POLL_MS = 2000;
// The API deletes only names like this. cvupdb_import is an unfinished import, not a copy.
// The backup runs every night at 1:00, with retries until 4:00
const BACKUP_MAX_AGE_HOURS = 28;
const BACKUPS_TO_SHOW = 5;
const OLD_COPY = /_before_\d{8}_\d{4}$/;
const DATE_FORMAT = "dd/MM/yyyy HH:mm";

const formatSize = (bytes: number) => {
  const mb = bytes / 1024 / 1024;
  return mb >= 1024 ? `${(mb / 1024).toFixed(1)} GB` : `${mb.toFixed(1)} MB`;
};

const formatDate = (date?: string) =>
  date ? format(new Date(date), DATE_FORMAT) : "";

interface ISectionProps {
  title: string;
  head: string[];
  rows: string[][];
  empty: string;
  // An extra cell at the end of the row
  action?: (row: string[]) => ReactNode;
}

const Section = ({
  title,
  head,
  rows,
  empty,
  action,
  children,
}: PropsWithChildren<ISectionProps>) => (
  <Paper variant="outlined" sx={{ p: 2, overflowX: "auto" }}>
    <Typography variant="h6">{title}</Typography>
    {rows.length === 0 ? (
      <Typography color="text.secondary">{empty}</Typography>
    ) : (
      <Table size="small">
        <TableHead>
          <TableRow>
            {head.map((x) => (
              <TableCell key={x} align="left">
                {x}
              </TableCell>
            ))}
            {action && <TableCell />}
          </TableRow>
        </TableHead>
        <TableBody>
          {rows.map((row) => (
            <TableRow key={row.join("|")}>
              {row.map((cell, i) => (
                <TableCell key={head[i]} align="left">
                  {cell}
                </TableCell>
              ))}
              {action && <TableCell align="right">{action(row)}</TableCell>}
            </TableRow>
          ))}
        </TableBody>
      </Table>
    )}
    {children && <Box sx={{ display: "grid", gap: 2, mt: 2 }}>{children}</Box>}
  </Paper>
);

interface IJobProgressProps {
  job: IDbJob;
  runningText: string;
  doneText: string;
  failedText: string;
}

const JobProgress = ({
  job,
  runningText,
  doneText,
  failedText,
}: IJobProgressProps) => (
  <>
    {job.state === "running" && (
      <>
        <Typography>{runningText}</Typography>
        <LinearProgress />
      </>
    )}
    {job.state === "done" && <Alert severity="success">{doneText}</Alert>}
    {job.state === "failed" && <Alert severity="error">{failedText}</Alert>}
    {job.lines.length > 0 && (
      <Box
        component="pre"
        sx={{
          m: 0,
          p: 1,
          maxHeight: 260,
          overflow: "auto",
          fontSize: "0.8rem",
          whiteSpace: "pre-wrap",
          bgcolor: "action.hover",
        }}
      >
        {job.lines.join("\n")}
      </Box>
    )}
  </>
);

const Commands = ({ lines }: { lines: string[] }) => (
  <Box
    component="pre"
    sx={{
      m: 0,
      p: 1,
      overflowX: "auto",
      fontSize: "0.8rem",
      bgcolor: "action.hover",
    }}
  >
    {lines.join("\n")}
  </Box>
);

// Production: what is going on, and how to do the things that have no button here
const ProdStatus = ({ status }: { status: IDbStatus }) => {
  const newest = status.backups[0];
  const missing = status.migrations.filter((x) => !x.appliedAt);
  const isBackupRecent =
    !!newest &&
    Date.now() - new Date(newest.modified).getTime() <
      BACKUP_MAX_AGE_HOURS * 60 * 60 * 1000;

  return (
    <>
      <Alert severity="info">
        This page only shows information. It has no buttons for importing,
        deleting or running migrations, because a wrong click, or someone else
        using your login, could damage the real data. Those are done on the
        server, and the commands are shown here when they are needed.
      </Alert>

      <Section
        title="Backups"
        head={["File", "Created", "Size"]}
        rows={status.backups
          .slice(0, BACKUPS_TO_SHOW)
          .map((x) => [
            x.fileName,
            formatDate(x.modified),
            formatSize(x.sizeBytes),
          ])}
        empty="No backup file was found. The site may not have permission to read the backups folder."
      >
        {newest && (
          <Alert severity={isBackupRecent ? "success" : "error"}>
            {isBackupRecent
              ? `The last backup is from ${formatDate(newest.modified)}.`
              : `There is no backup since ${formatDate(
                  newest.modified
                )}. Check that the scheduler service is running on the server.`}
          </Alert>
        )}
      </Section>

      {status.hasMigrationLog ? (
        <Section
          title="Migrations (database changes)"
          head={["File", "Ran at"]}
          rows={status.migrations.map((x) => [
            x.filename,
            formatDate(x.appliedAt) || "Waiting",
          ])}
          empty="No migrations"
        >
          {missing.length === 0 ? (
            <Alert severity="success">
              Up to date. There is nothing to run.
            </Alert>
          ) : (
            <>
              <Alert severity="warning">
                {missing.length} waiting to run. Check that there is a backup
                from last night, then run this on the server, in the Sql\tools
                folder:
              </Alert>
              <Commands lines={[".\\migrate.ps1 -Env prod -Apply"]} />
            </>
          )}
        </Section>
      ) : (
        <Paper variant="outlined" sx={{ p: 2, display: "grid", gap: 2 }}>
          <Typography variant="h6">Migrations (database changes)</Typography>
          <Alert severity="info">
            Production does not keep a list of the changes that ran yet, so this
            page can&apos;t tell if something is missing. To start the list, run
            this once on the server, in the Sql\tools folder (it needs a
            .env.prod file, see .env.example):
          </Alert>
          <Commands
            lines={[
              ".\\migrate.ps1 -Env prod -Init",
              ".\\setup-roles.ps1 -Env prod",
              ".\\migrate.ps1 -Env prod -Apply",
            ]}
          />
        </Paper>
      )}
    </>
  );
};

export const DbAdmin = observer(() => {
  const { dbAdminStore, generalStore } = useStore();
  const { status, job, isRunning } = dbAdminStore;
  const [selected, setSelected] = useState("");
  const [startError, setStartError] = useState("");
  const [migrationsError, setMigrationsError] = useState("");
  const [deleteError, setDeleteError] = useState("");
  const [deleting, setDeleting] = useState("");

  // Production has no jobs, see DbAdminStore
  useEffect(() => {
    if (status?.isDev) {
      dbAdminStore.getJob();
    }
  }, [status?.isDev]);

  // On entry, and again when a job ends. A short job can end before it was ever seen
  // running, so the end time is checked too.
  useEffect(() => {
    if (!isRunning) {
      dbAdminStore.getStatus();
      return;
    }

    const timer = setInterval(() => dbAdminStore.getJob(), POLL_MS);
    return () => clearInterval(timer);
  }, [isRunning, job?.finishedAt]);

  const missing = (status?.migrations ?? []).filter((x) => !x.appliedAt);

  const fileKey = (x: { folder: string; fileName: string }) =>
    `${x.folder}\\${x.fileName}`;

  const handleImport = async () => {
    const file = status?.backups.find((x) => fileKey(x) === selected);

    if (!file) {
      return;
    }

    const isConfirmed = await generalStore.alertConfirmDialog(
      AlertConfirmDialogEnum.Confirm,
      "Import backup",
      `Replace the dev database with ${file.fileName}? The current database is kept under another name.`
    );

    if (isConfirmed) {
      setStartError(await dbAdminStore.startImport(file));
    }
  };

  const handleMigrations = async () => {
    const isConfirmed = await generalStore.alertConfirmDialog(
      AlertConfirmDialogEnum.Confirm,
      "Run missing migrations",
      `Run on the dev database: ${missing.map((x) => x.filename).join(", ")}?`
    );

    if (isConfirmed) {
      setMigrationsError(await dbAdminStore.runMigrations());
    }
  };

  const handleDelete = async (name: string, size: string) => {
    const isConfirmed = await generalStore.alertConfirmDialog(
      AlertConfirmDialogEnum.Confirm,
      "Delete old copy",
      `Delete ${name} (${size})? This cannot be undone.`
    );

    if (isConfirmed) {
      setDeleting(name);
      setDeleteError(await dbAdminStore.deleteOldCopy(name));
      setDeleting("");
    }
  };

  return (
    <Box
      sx={{
        direction: "ltr",
        textAlign: "left",
        display: "grid",
        gap: 2,
        p: 2,
        pt: 4,
        maxWidth: 1000,
      }}
    >
      <h1>Database{status && (status.isDev ? " (dev)" : " (production)")}</h1>

      {dbAdminStore.statusError && (
        <Alert severity="error">{dbAdminStore.statusError}</Alert>
      )}

      {status && (
        <Typography>
          <b>{status.database}</b>: {formatSize(status.summary.sizeBytes)},{" "}
          {status.summary.candidates.toLocaleString()} candidates,{" "}
          {status.summary.cvs.toLocaleString()} CVs. Newest CV:{" "}
          {formatDate(status.summary.newestCv) || "none"}
        </Typography>
      )}

      {status && !status.isDev && <ProdStatus status={status} />}

      {status?.isDev && (
        <Paper variant="outlined" sx={{ p: 2, display: "grid", gap: 2 }}>
          <Typography variant="h6">Import a prod backup</Typography>
          <Box sx={{ display: "flex", gap: 2, flexWrap: "wrap" }}>
            <FormControl size="small" sx={{ flex: "1 1 320px" }}>
              <InputLabel id="backupFileLabel">Backup file</InputLabel>
              <Select
                labelId="backupFileLabel"
                label="Backup file"
                value={selected}
                disabled={isRunning}
                onChange={(e) => setSelected(e.target.value)}
              >
                {(status?.backups ?? []).map((x) => (
                  <MenuItem key={fileKey(x)} value={fileKey(x)}>
                    {x.fileName} ({formatSize(x.sizeBytes)},{" "}
                    {x.folder.split("\\").pop()})
                  </MenuItem>
                ))}
              </Select>
            </FormControl>
            <Button
              variant="contained"
              disabled={!selected || isRunning}
              onClick={handleImport}
            >
              Import
            </Button>
          </Box>
          {status?.backups.length === 0 && (
            <Typography color="text.secondary">
              No cvupdb_*.sql.gz file was found in Downloads or in the backups
              folder.
            </Typography>
          )}
          {startError && <Alert severity="error">{startError}</Alert>}
          {job?.kind === "import" && (
            <JobProgress
              job={job}
              runningText={`Importing ${job.fileName}. It takes a few minutes, and you can keep working meanwhile.`}
              doneText={`${job.fileName} was imported at ${formatDate(
                job.finishedAt
              )}. CV search still uses the old index until LuceneConsoleApp is run.`}
              failedText={`The import of ${job.fileName} failed. The details are below.`}
            />
          )}
        </Paper>
      )}

      {status && (
        <>
          {status.isDev && (
            <Section
              title="Migrations"
              head={["File", "Ran at"]}
              rows={status.migrations.map((x) => [
                x.filename,
                formatDate(x.appliedAt) || "Missing",
              ])}
              empty="No migrations"
            >
              {missing.length > 0 && (
                <Button
                  variant="contained"
                  sx={{ justifySelf: "start" }}
                  disabled={isRunning}
                  onClick={handleMigrations}
                >
                  Run missing ({missing.length})
                </Button>
              )}
              {migrationsError && (
                <Alert severity="error">{migrationsError}</Alert>
              )}
              {job?.kind === "migrations" && (
                <JobProgress
                  job={job}
                  runningText="Running the missing migrations"
                  doneText={`The migrations ran at ${formatDate(
                    job.finishedAt
                  )}. If tables or columns changed, update the C# models (DataModelsLibrary/ReadMe.txt).`}
                  failedText="The run did not finish, the details are below. A migration that fails is undone, and the files after it do not run."
                />
              )}
            </Section>
          )}
          <Section
            title="Job queue"
            head={["Queue", "Status", "Jobs"]}
            rows={status.queue.map((x) => [
              x.queueName,
              x.status,
              x.jobs.toLocaleString(),
            ])}
            empty="The queue is empty"
          />
          {status.isDev && (
            <Section
              title="Databases left from imports"
              head={["Name", "Size"]}
              rows={status.otherDatabases.map((x) => [
                x.name,
                formatSize(x.sizeBytes),
              ])}
              empty="None"
              action={([name, size]) =>
                OLD_COPY.test(name) && (
                  <Button
                    size="small"
                    color="error"
                    disabled={isRunning || !!deleting}
                    onClick={() => handleDelete(name, size)}
                  >
                    {deleting === name ? "Deleting..." : "Delete"}
                  </Button>
                )
              }
            />
          )}
          {deleteError && <Alert severity="error">{deleteError}</Alert>}
          <Section
            title="Tables"
            head={["Name", "Rows (estimate)", "Size"]}
            rows={status.tables.map((x) => [
              x.name,
              x.rowsEstimate.toLocaleString(),
              formatSize(x.sizeBytes),
            ])}
            empty="No tables"
          />
        </>
      )}
    </Box>
  );
});
