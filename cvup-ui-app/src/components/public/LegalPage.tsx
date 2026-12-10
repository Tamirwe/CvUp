import { Box, Container, Typography } from "@mui/material";
import { ReactNode, useEffect } from "react";
import { Link } from "react-router-dom";
import logo from "../../assets/images/CvUpLogo2.png";
import { LEGAL_LAST_UPDATED } from "../../constants/LegalConsts";
import { PublicFooter } from "./PublicFooter";

interface IProps {
  title: string;
  children: ReactNode;
}

// A public, readable text page (privacy policy, terms), open with or without a login
export const LegalPage = ({ title, children }: IProps) => {
  useEffect(() => {
    const previousTitle = document.title;
    document.title = `${title} - CvUp`;
    window.scrollTo(0, 0);

    return () => {
      document.title = previousTitle;
    };
  }, [title]);

  return (
    <Box sx={{ minHeight: "100vh", display: "flex", flexDirection: "column", bgcolor: "grey.50" }}>
      <Box
        component="header"
        sx={{ borderBottom: 1, borderColor: "divider", bgcolor: "background.paper" }}
      >
        <Container maxWidth="md" sx={{ py: 1.5 }}>
          <Link to="/" aria-label="CvUp home">
            <img src={logo} alt="CvUp" style={{ height: 40, display: "block" }} />
          </Link>
        </Container>
      </Box>

      <Container
        component="main"
        maxWidth="md"
        sx={{
          flex: 1,
          py: { xs: 4, md: 6 },
          color: "text.primary",
          "& h2": { fontSize: "1.2rem", fontWeight: 600, mt: 4, mb: 1 },
          "& h3": { fontSize: "1rem", fontWeight: 600, mt: 2.5, mb: 0.5 },
          "& p, & li": { fontSize: "0.95rem", lineHeight: 1.7 },
          "& p": { my: 1 },
          "& ul": { pl: 3, my: 1 },
          "& a": { color: "secondary.main" },
        }}
      >
        <Typography component="h1" sx={{ fontSize: { xs: "1.75rem", md: "2.1rem" }, fontWeight: 700 }}>
          {title}
        </Typography>
        <Typography variant="body2" color="text.secondary" sx={{ mt: 1, mb: 3 }}>
          Last updated: {LEGAL_LAST_UPDATED}
        </Typography>
        {children}
      </Container>

      <PublicFooter />
    </Box>
  );
};
