import { observer } from "mobx-react";
import { useEffect, useState } from "react";
import {
  Box,
  ButtonBase,
  Grid,
  List,
  ListItem,
  ListItemButton,
  ListItemText,
  Paper,
  Typography,
} from "@mui/material";
import { format } from "date-fns";
import {
  MdAdd,
  MdGroup,
  MdOutlineBarChart,
  MdOutlineTextSnippet,
} from "react-icons/md";
import { useNavigate } from "react-router-dom";
import { WhatsNew } from "../components/home/WhatsNew";
import { useStore } from "../Hooks/useStore";

const DATE_REFRESH_INTERVAL_MS = 60 * 1000;

export const Home = observer(() => {
  const navigate = useNavigate();
  const { authStore, generalStore, positionsStore } = useStore();

  const [now, setNow] = useState(() => new Date());

  // Keeps the date right when the page stays open past midnight
  useEffect(() => {
    const interval = setInterval(
      () => setNow(new Date()),
      DATE_REFRESH_INTERVAL_MS
    );

    return () => clearInterval(interval);
  }, []);

  const firstName = authStore.currentUser?.firstName;

  const shortcuts = [
    {
      label: "New Position",
      icon: <MdAdd />,
      onClick: () => {
        positionsStore.editPosition = undefined;
        generalStore.showPositionFormDialog = true;
      },
    },
    {
      label: "Customers",
      icon: <MdGroup />,
      onClick: () => {
        generalStore.showCustomersListDialog = true;
      },
    },
    {
      label: "Candidates Report",
      icon: <MdOutlineTextSnippet />,
      onClick: () => navigate("/candidatesreport"),
    },
    {
      label: "Positions Cv`s Report",
      icon: <MdOutlineBarChart />,
      onClick: () => navigate("/dashboard"),
    },
  ];

  return (
    <Box sx={{ p: 2, pt: 4 }}>
      <Typography variant="h2" component="h1">
        {firstName ? `Hello, ${firstName}` : "Hello"}
      </Typography>
      <Typography variant="h4" component="p" color="text.secondary" mt={1}>
        {format(now, "EEEE, MMMM d, yyyy")}
      </Typography>

      <WhatsNew now={now} />

      <Grid container spacing={2} sx={{ mt: 1 }}>
        {shortcuts.map((item) => (
          <Grid key={item.label} item xs={6} lg={3}>
            <Paper variant="outlined">
              <ButtonBase
                onClick={item.onClick}
                sx={{
                  width: "100%",
                  minHeight: "6.5rem",
                  p: 1,
                  display: "flex",
                  flexDirection: "column",
                  gap: 1,
                  fontSize: "0.95rem",
                  borderRadius: "inherit",
                  "& svg": { fontSize: "1.8rem", color: "primary.main" },
                  "&:hover, &:focus-visible": { bgcolor: "action.hover" },
                }}
              >
                {item.icon}
                {item.label}
              </ButtonBase>
            </Paper>
          </Grid>
        ))}
      </Grid>

      {positionsStore.recentPositions.length > 0 && (
        <>
          <Typography variant="h4" component="h2" sx={{ mt: 4, mb: 1 }}>
            Recently updated positions
          </Typography>
          <Paper variant="outlined">
            <List disablePadding>
              {positionsStore.recentPositions.map((pos, i) => (
                <ListItem
                  key={pos.id}
                  disablePadding
                  divider={i < positionsStore.recentPositions.length - 1}
                >
                  <ListItemButton
                    onClick={() => positionsStore.positionClick(pos.id, true)}
                  >
                    <Typography
                      variant="body2"
                      color="text.secondary"
                      sx={{ whiteSpace: "nowrap" }}
                    >
                      {pos.updated &&
                        format(new Date(pos.updated), "MMM d, yyyy")}
                    </Typography>
                    <ListItemText
                      dir="rtl"
                      primary={pos.name}
                      secondary={pos.customerName}
                      sx={{ textAlign: "right", pl: 2 }}
                    />
                  </ListItemButton>
                </ListItem>
              ))}
            </List>
          </Paper>
        </>
      )}
    </Box>
  );
});
