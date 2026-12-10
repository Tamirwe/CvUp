import { Box, Container, Grid, Link as MuiLink, Stack, Typography, useTheme } from "@mui/material";
import { Link } from "react-router-dom";
import logo from "../../assets/images/CvUpLogo2.png";
import { AuthCardWrapper } from "../../components/authentication/AuthCardWrapper";
import { LoginWrapper } from "../../components/authentication/LoginWrapper";
import { PublicFooter } from "../../components/public/PublicFooter";
import { LOGIN_TYPE } from "../../constants/AuthConsts";

const features = [
  "Collect CVs from email and keep every candidate in one place",
  "Search CVs by text and skills, and match candidates to positions",
  "Manage positions, customers and their contacts",
  "Schedule interviews and send the invitations to all participants",
];

// The login page is also the app's public home page (the Application home page of the
// Google OAuth consent screen): it says what CvUp is and links to the privacy policy
// and the terms of service.
export const Login = () => {
  const theme = useTheme();

  return (
    <Box sx={{ minHeight: "100vh", display: "flex", flexDirection: "column", bgcolor: "grey.50" }}>
      <Container
        component="main"
        maxWidth="lg"
        sx={{ flex: 1, display: "flex", alignItems: "center", py: { xs: 3, md: 6 } }}
      >
        <Grid container spacing={{ xs: 2, md: 8 }} alignItems="center">
          <Grid item xs={12} md={6} order={{ xs: 2, md: 1 }}>
            <Box sx={{ px: { xs: 2.5, md: 0 } }}>
              <img src={logo} alt="CvUp" style={{ height: 56, display: "block" }} />
              <Typography
                component="h1"
                sx={{
                  mt: 3,
                  fontSize: { xs: "1.6rem", md: "2.25rem" },
                  fontWeight: 700,
                  lineHeight: 1.25,
                  color: "text.primary",
                }}
              >
                Recruiting and CV management, in one place
              </Typography>
              <Typography sx={{ mt: 2, fontSize: "1.05rem", color: "text.secondary", lineHeight: 1.6 }}>
                CvUp helps recruiters organize CVs, candidates, positions and customers,
                from the first CV to the interview.
              </Typography>

              <Stack component="ul" spacing={1.25} sx={{ mt: 3, mb: 0, pl: 0, listStyle: "none" }}>
                {features.map((feature) => (
                  <Stack component="li" key={feature} direction="row" spacing={1.5} alignItems="flex-start">
                    <Box
                      sx={{
                        mt: "9px",
                        width: 7,
                        height: 7,
                        borderRadius: "50%",
                        flexShrink: 0,
                        bgcolor: theme.palette.secondary.main,
                      }}
                    />
                    <Typography sx={{ color: "text.primary", lineHeight: 1.6 }}>{feature}</Typography>
                  </Stack>
                ))}
              </Stack>

              <Typography variant="body2" sx={{ mt: 3, color: "text.secondary", lineHeight: 1.6 }}>
                Optional Google Calendar connection: each user can connect their own Google
                Calendar, and the interviews they schedule in CvUp are added to it. CvUp only
                creates, updates and removes those interview events. Read how we handle your
                data in the{" "}
                <MuiLink component={Link} to="/privacy" color="secondary">
                  Privacy Policy
                </MuiLink>
                .
              </Typography>
            </Box>
          </Grid>

          <Grid item xs={12} md={6} order={{ xs: 1, md: 2 }} sx={{ display: "flex", justifyContent: "center" }}>
            <AuthCardWrapper>
              <LoginWrapper loginType={LOGIN_TYPE.REGULAR_LOGIN} />
            </AuthCardWrapper>
          </Grid>
        </Grid>
      </Container>

      <PublicFooter />
    </Box>
  );
};
