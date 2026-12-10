import { Box, Container, Link as MuiLink, Stack, Typography } from "@mui/material";
import { Link } from "react-router-dom";

// The footer of the public pages: Google requires the home page to link
// to the privacy policy and the terms of service.
export const PublicFooter = () => {
  return (
    <Box
      component="footer"
      sx={{ borderTop: 1, borderColor: "divider", bgcolor: "background.paper" }}
    >
      <Container
        maxWidth="lg"
        sx={{
          py: 2,
          display: "flex",
          flexDirection: { xs: "column", sm: "row" },
          alignItems: "center",
          justifyContent: "space-between",
          gap: 1,
        }}
      >
        <Typography variant="body2" color="text.secondary">
          © {new Date().getFullYear()} CvUp
        </Typography>
        <Stack direction="row" spacing={3}>
          <MuiLink component={Link} to="/privacy" variant="body2" underline="hover" color="text.secondary">
            Privacy Policy
          </MuiLink>
          <MuiLink component={Link} to="/terms" variant="body2" underline="hover" color="text.secondary">
            Terms of Service
          </MuiLink>
        </Stack>
      </Container>
    </Box>
  );
};
