import { ReactNode, useEffect, useState } from "react";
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

const POLL_MS = 2000;
// The API deletes only names like this. cvupdb_import is an unfinished import, not a copy.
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

const Section = ({ title, head, rows, empty, action }: ISectionProps) => (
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
  </Paper>
);

export const DbAdmin = observer(() => {
  const { dbAdminStore, generalStore } = useStore();
  const { status, importStatus, isImporting } = dbAdminStore;
  const [selected, setSelected] = useState("");
  const [startError, setStartError] = useState("");
  const [deleteError, setDeleteError] = useState("");
  const [deleting, setDeleting] = useState("");

  useEffect(() => {
    dbAdminStore.getImportStatus();
  }, []);

  // On entry, and again when an import ends
  useEffect(() => {
    if (!isImporting) {
      dbAdminStore.getStatus();
      return;
    }

    const timer = setInterval(() => dbAdminStore.getImportStatus(), POLL_MS);
    return () => clearInterval(timer);
  }, [isImporting]);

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
      <h1>Database (dev)</h1>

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

      <Paper variant="outlined" sx={{ p: 2, display: "grid", gap: 2 }}>
        <Typography variant="h6">Import a prod backup</Typography>
        <Box sx={{ display: "flex", gap: 2, flexWrap: "wrap" }}>
          <FormControl size="small" sx={{ flex: "1 1 320px" }}>
            <InputLabel id="backupFileLabel">Backup file</InputLabel>
            <Select
              labelId="backupFileLabel"
              label="Backup file"
              value={selected}
              disabled={isImporting}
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
            disabled={!selected || isImporting}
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
        {isImporting && (
          <>
            <Typography>
              Importing {importStatus?.fileName}. It takes a few minutes, and
              you can keep working meanwhile.
            </Typography>
            <LinearProgress />
          </>
        )}
        {importStatus?.state === "done" && (
          <Alert severity="success">
            {importStatus.fileName} was imported at{" "}
            {formatDate(importStatus.finishedAt)}. CV search still uses the old
            index until LuceneConsoleApp is run.
          </Alert>
        )}
        {importStatus?.state === "failed" && (
          <Alert severity="error">
            The import of {importStatus.fileName} failed. The details are below.
          </Alert>
        )}
        {!!importStatus?.lines.length && (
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
            {importStatus.lines.join("\n")}
          </Box>
        )}
      </Paper>

      {status && (
        <>
          <Section
            title="Migrations"
            head={["File", "Ran at"]}
            rows={status.migrations.map((x) => [
              x.filename,
              formatDate(x.appliedAt) || "Missing",
            ])}
            empty="No migrations"
          />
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
                  disabled={isImporting || !!deleting}
                  onClick={() => handleDelete(name, size)}
                >
                  {deleting === name ? "Deleting..." : "Delete"}
                </Button>
              )
            }
          />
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
