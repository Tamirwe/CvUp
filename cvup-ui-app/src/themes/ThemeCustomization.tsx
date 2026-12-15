import { ThemeProvider } from "@emotion/react";
import { StyledEngineProvider, CssBaseline } from "@mui/material";
import { observer } from "mobx-react";
import { useLayoutEffect, useMemo } from "react";
import { useStore } from "../Hooks/useStore";
import themes from ".";

interface props {
  children: React.ReactNode;
}

export const ThemeCustomization = observer(({ children }: props) => {
  const { generalStore } = useStore();
  const { nightMode } = generalStore;
  const theme = useMemo(() => themes(nightMode), [nightMode]);

  // Selects the values of the css variables in styles/colors.css.
  // index.html sets it too, before the first paint.
  useLayoutEffect(() => {
    document.documentElement.dataset.theme = nightMode ? "dark" : "light";
  }, [nightMode]);

  return (
    <StyledEngineProvider injectFirst>
      <ThemeProvider theme={theme}>
        <CssBaseline />
        {children}
      </ThemeProvider>
    </StyledEngineProvider>
  );
});
