import { Box, Drawer, Grid } from "@mui/material";
import { Link, Outlet } from "react-router-dom";
import { Header } from "../components/header/Header";
import { HeaderNav } from "../components/header/HeaderNav";
import { observer } from "mobx-react";
import { CandsListsTabs } from "../candsLists/tabs/CandsListsTabs";
import { LeftListsContainer } from "../components/containers/LeftListsContainer";
import logo from "../assets/images/CvUpLogo2.png";

export const CvsDashboardBrowserLayout = observer(() => {
  return (
    <Box sx={{ flexGrow: 1 }}>
      <Grid container columns={24} spacing={0}>
        <Grid item xs={17}>
          <Grid container columns={24} spacing={0}>
            <Grid item xs={8}>
              <Grid container spacing={0}>
                <Grid item xs={12}>
                  <div
                    style={{
                      height: "2.78rem",
                      paddingLeft: "1rem",
                      display: "flex",
                      alignItems: "center",
                      gap: "2.5rem",
                      // on narrow screens the menu extends over the Header (zIndex 1290)
                      position: "relative",
                      zIndex: 1291,
                    }}
                  >
                    <Link to="/" aria-label="Home" style={{ flexShrink: 0 }}>
                      <img
                        src={logo}
                        alt="CvUp"
                        style={{ width: "5rem", display: "block" }}
                      />
                    </Link>
                    <div style={{ position: "relative", top: "4px" }}>
                      <HeaderNav />
                    </div>
                  </div>
                </Grid>
              </Grid>
              <LeftListsContainer />
            </Grid>
            <Grid item xs={16} sx={{ backgroundColor: "#fff" }}>
              <Grid container spacing={0}>
                <Grid item xs={12}>
                  <Header />
                </Grid>
              </Grid>
              <Outlet />
            </Grid>
          </Grid>
        </Grid>
        <Grid item xs={7} sx={{ direction: "rtl" }}>
          <CandsListsTabs />
        </Grid>
      </Grid>
    </Box>
  );
});
