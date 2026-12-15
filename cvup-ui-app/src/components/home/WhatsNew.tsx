import { Box, Paper, Typography } from "@mui/material";
import { addDays } from "date-fns";
import { isMobile } from "react-device-detect";

// For the next release: update the date and the list
const RELEASE_DATE = new Date(2026, 11, 15); // the month is zero based: December
const DAYS_TO_SHOW = 7;

const changes = [
  {
    title: "Home page",
    text: isMobile
      ? "Shortcuts and the recently updated positions. Open it from the settings menu."
      : "Shortcuts and the recently updated positions. Click the logo to get here from any page.",
  },
  {
    title: "Night mode",
    text: isMobile
      ? "Turn it on from the settings menu."
      : "Turn it on with the moon button in the top menu.",
  },
  ...(isMobile
    ? []
    : [{ title: "Top menu", text: "It is now next to the logo." }]),
  {
    title: "Fixed",
    text: "The page no longer gets stuck after opening a report from the settings menu.",
  },
];

interface IProps {
  now: Date;
}

export const WhatsNew = ({ now }: IProps) => {
  if (now >= addDays(RELEASE_DATE, DAYS_TO_SHOW)) {
    return null;
  }

  return (
    <Paper variant="outlined" sx={{ mt: 3, p: 2 }}>
      <Typography variant="h4" component="h2">
        What's new
      </Typography>
      <Box component="ul" sx={{ m: 0, mt: 1, pl: 2.5 }}>
        {changes.map((item) => (
          <Typography key={item.title} component="li" variant="body2">
            <strong>{item.title}:</strong> {item.text}
          </Typography>
        ))}
      </Box>
    </Paper>
  );
};
