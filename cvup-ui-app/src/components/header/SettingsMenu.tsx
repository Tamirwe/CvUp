import {
  Avatar,
  Button,
  Divider,
  IconButton,
  ListItemAvatar,
  ListItemIcon,
  Menu,
  MenuItem,
} from "@mui/material";
import { useEffect, useState } from "react";
import { observer } from "mobx-react";

import { CiLogout, CiSettings } from "react-icons/ci";
import {
  MdDarkMode,
  MdDelete,
  MdGroup,
  MdHome,
  MdLightMode,
  MdOutlineDelete,
  MdOutlineDescription,
  MdOutlineTextSnippet,
  MdRule,
  MdStorage,
} from "react-icons/md";
import { useNavigate } from "react-router-dom";
import { isMobile } from "react-device-detect";
import { useStore } from "../../Hooks/useStore";
import {
  AlertConfirmDialogEnum,
  UserRoleEnum,
} from "../../models/GeneralEnums";
import { green } from "@mui/material/colors";

interface IProps {
  // Large screens: labeled button; Customers and Logout are in the nav bar
  withLabel?: boolean;
}

export const SettingsMenu = observer(({ withLabel = false }: IProps) => {
  const { generalStore, authStore, candsStore, dbAdminStore } = useStore();
  const navigate = useNavigate();

  const [anchorEl, setAnchorEl] = useState<null | HTMLElement>(null);
  const open = Boolean(anchorEl);

  useEffect(() => {
    if (import.meta.env.DEV) {
      dbAdminStore.checkAccess();
    }
  }, []);

  const handleClick = (event: React.MouseEvent<HTMLElement>) => {
    setAnchorEl(event.currentTarget);
  };

  const handleClose = () => {
    setAnchorEl(null);
  };

  const handleReports = () => {
    navigate(`/candidatesreport`);
    setAnchorEl(null);
  };

  return (
    <>
      {withLabel ? (
        <Button
          color="inherit"
          onClick={handleClick}
          startIcon={<CiSettings />}
          sx={{ textTransform: "none" }}
        >
          Settings
        </Button>
      ) : (
        <IconButton size="medium" onClick={handleClick}>
          <CiSettings />
        </IconButton>
      )}
      <Menu
        anchorEl={anchorEl}
        id="account-menu"
        open={open}
        onClose={handleClose}
        onClick={handleClose}
        PaperProps={{
          elevation: 0,
          sx: {
            minWidth: "13rem",
            overflow: "visible",
            filter: "drop-shadow(0px 2px 8px rgba(0,0,0,0.32))",
            mt: 1.5,
            "& .MuiAvatar-root": {
              width: 32,
              height: 32,
              ml: -0.5,
              mr: 1,
            },
            "&:before": {
              content: '""',
              display: "block",
              position: "absolute",
              top: 0,
              right: 14,
              width: 10,
              height: 10,
              bgcolor: "background.paper",
              transform: "translateY(-50%) rotate(45deg)",
              zIndex: 0,
            },
          },
        }}
        transformOrigin={{ horizontal: "right", vertical: "top" }}
        anchorOrigin={{ horizontal: "right", vertical: "bottom" }}
      >
        <MenuItem onClick={handleClose}>
          <Avatar />{" "}
          {`${authStore.currentUser?.firstName} ${authStore.currentUser?.lastName}`}
        </MenuItem>
        <Divider />
        {/* the mobile layout has no logo to click */}
        {isMobile && (
          <MenuItem
            onClick={() => {
              generalStore.leftDrawerOpen = false;
              generalStore.rightDrawerOpen = false;
              navigate("/");
            }}
          >
            <Avatar>
              <MdHome />
            </Avatar>
            Home
          </MenuItem>
        )}
        <MenuItem
          onClick={() => {
            generalStore.showRestoreReviewDialog =
              !generalStore.showRestoreReviewDialog;
          }}
        >
          <Avatar>
            <MdRule />
          </Avatar>
          Restore last interview
        </MenuItem>
        <Divider />
        <MenuItem onClick={handleReports}>
          <Avatar sx={{ bgcolor: green[400] }}>
            <MdOutlineTextSnippet style={{ color: "#fff" }} />
          </Avatar>{" "}
          Candidates Report
        </MenuItem>
        <MenuItem
          onClick={() => {
            navigate(`/dashboard`);
            setAnchorEl(null);
          }}
        >
          <Avatar sx={{ bgcolor: green[400] }}>
            <MdOutlineTextSnippet style={{ color: "#fff" }} />
          </Avatar>{" "}
          Positions Cv`s Report
        </MenuItem>
        {/* <MenuItem onClick={handleClose}>
          <Avatar /> My account
        </MenuItem> */}
        {/* <Divider />
        <MenuItem
          onClick={async () => {
            const isDelete = await generalStore.alertConfirmDialog(
              AlertConfirmDialogEnum.Confirm,
              "Delete Cv",
              "Are you sure you want to delete this cv?"
            );

            if (isDelete) {
              await candsStore.deleteCv();
            }
          }}
        >
          <Avatar>
            <MdOutlineDelete />
          </Avatar>
          Delete Cv
        </MenuItem> */}
        {/* <MenuItem
          onClick={async () => {
            const isDelete = await generalStore.alertConfirmDialog(
              AlertConfirmDialogEnum.Confirm,
              "Delete Candidate",
              "Are you sure you want to delete this candidate?"
            );

            if (isDelete) {
              await candsStore.deleteCandidate();
            }
          }}
        >
          <Avatar>
            <MdDelete />
          </Avatar>
          Delete Candidate
        </MenuItem> */}
        <Divider />
        {/* {authStore.userRole === UserRoleEnum.Admin && ( */}
        <MenuItem
          onClick={() => {
            generalStore.showUserListDialog = true;
          }}
        >
          <Avatar>
            <MdGroup />
          </Avatar>
          Users
        </MenuItem>
        {!withLabel && (
          <MenuItem
            onClick={() => {
              generalStore.showCustomersListDialog = true;
            }}
          >
            <Avatar>
              <MdGroup />
            </Avatar>
            Customers
          </MenuItem>
        )}
        {/* )} */}
        <MenuItem
          onClick={() => {
            generalStore.showContractTemplatesDialog = true;
          }}
        >
          <Avatar>
            <MdOutlineDescription />
          </Avatar>
          Send Contract to Customer
        </MenuItem>
        {import.meta.env.DEV && dbAdminStore.hasAccess && (
          <MenuItem onClick={() => navigate("/dbadmin")}>
            <Avatar>
              <MdStorage />
            </Avatar>
            Database (dev)
          </MenuItem>
        )}
        {!withLabel && (
          <MenuItem onClick={() => generalStore.toggleNightMode()}>
            <Avatar>
              {generalStore.nightMode ? <MdLightMode /> : <MdDarkMode />}
            </Avatar>
            {generalStore.nightMode ? "Light mode" : "Night mode"}
          </MenuItem>
        )}
        {!withLabel && (
          <MenuItem
            onClick={() => {
              authStore.logout();
              navigate("/login");
            }}
          >
            <ListItemIcon>
              <CiLogout />
            </ListItemIcon>
            Logout
          </MenuItem>
        )}
      </Menu>
    </>
  );
});
