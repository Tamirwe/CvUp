import {
  Button,
  Divider,
  IconButton,
  Stack,
  useMediaQuery,
  useTheme,
} from "@mui/material";
import { CiLogout } from "react-icons/ci";
import { MdDarkMode, MdGroup, MdLightMode } from "react-icons/md";
import { useNavigate } from "react-router-dom";
import { useStore } from "../../Hooks/useStore";
import { observer } from "mobx-react";
import { SettingsMenu } from "./SettingsMenu";

const navButtonSx = { textTransform: "none", whiteSpace: "nowrap" };

export const HeaderNav = observer(() => {
  const { generalStore, authStore } = useStore();
  const navigate = useNavigate();
  const theme = useTheme();
  const isLargeScreen = useMediaQuery(theme.breakpoints.up("md"));

  if (!isLargeScreen) {
    return <SettingsMenu />;
  }

  return (
    <Stack
      component="nav"
      direction="row"
      alignItems="center"
      spacing={0.5}
      divider={<Divider orientation="vertical" flexItem />}
    >
      <SettingsMenu withLabel />
      <IconButton
        color="inherit"
        size="small"
        title={generalStore.nightMode ? "Light mode" : "Night mode"}
        aria-label={generalStore.nightMode ? "Light mode" : "Night mode"}
        onClick={() => generalStore.toggleNightMode()}
      >
        {generalStore.nightMode ? <MdLightMode /> : <MdDarkMode />}
      </IconButton>
      <Button
        color="inherit"
        startIcon={<MdGroup />}
        sx={navButtonSx}
        onClick={() => (generalStore.showCustomersListDialog = true)}
      >
        Customers
      </Button>
      <Button
        color="inherit"
        startIcon={<CiLogout />}
        sx={navButtonSx}
        onClick={() => {
          authStore.logout();
          navigate("/login");
        }}
      >
        Logout
      </Button>
    </Stack>
  );
});
