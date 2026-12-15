import { createTheme } from "@mui/material/styles";

// assets
import colors from "../assets/scss/_themes-vars.module.scss";

// project imports
import componentStyleOverrides from "./CompStyleOverride";
import themePalette from "./Palette";
import themeTypography from "./Typography";

export type themeType = {
  isNight: boolean;
  inputBackground?: string;
  listSelected?: string;
  listHover?: string;
  tooltipText?: string;
  colors?: { readonly [key: string]: string };
  heading: any;
  paper?: string;
  backgroundDefault?: string;
  background: any;
  darkTextPrimary: any;
  darkTextSecondary: any;
  textDark: any;
  menuSelected?: string;
  menuSelectedBack?: string;
  divider?: string;
  customization?: any;
};

// The light colors with the ones that do not fit a dark background replaced
const nightColors = {
  ...colors,
  primaryLight: "#34407a",
  secondaryLight: "#34407a",
  secondaryMain: colors.darkSecondary200,
  secondaryDark: colors.darkSecondaryLight,
  grey50: colors.darkPaper,
  grey100: colors.darkLevel1,
};

const nightThemeOption: themeType = {
  isNight: true,
  colors: nightColors,
  heading: colors.darkTextTitle,
  paper: colors.darkBackground,
  backgroundDefault: colors.darkPaper,
  background: colors.darkPaper,
  darkTextPrimary: colors.darkTextPrimary,
  darkTextSecondary: colors.darkTextSecondary,
  textDark: colors.darkTextTitle,
  menuSelected: nightColors.secondaryDark,
  menuSelectedBack: nightColors.secondaryLight,
  divider: "#37416a",
  inputBackground: colors.darkLevel2,
  listSelected: "#2b3763",
  listHover: colors.darkLevel1,
  tooltipText: "#ffffff",
};

export const theme = (isNight: boolean = false) => {
  const color = colors;

  const lightThemeOption: themeType = {
    isNight: false,
    colors: color,
    heading: color.grey900,
    paper: color.paper,
    backgroundDefault: color.paper,
    background: color.primaryLight,
    darkTextPrimary: color.grey700,
    darkTextSecondary: color.grey500,
    textDark: color.grey900,
    menuSelected: color.secondaryDark,
    menuSelectedBack: color.secondaryLight,
    divider: color.grey200,
    inputBackground: color.grey50,
    listSelected: "#ecf1fb",
    listHover: "#efefef",
    tooltipText: color.paper,
  };

  const themeOption = isNight ? nightThemeOption : lightThemeOption;

  const themeOptions = {
    // direction: "ltr",
    palette: themePalette(themeOption),
    props: {
      MuiInput: { inputProps: { spellCheck: "false" } },
    },
    // mixins: {
    //   toolbar: {
    //     minHeight: "48px",
    //     padding: "16px",
    //     "@media (min-width: 600px)": {
    //       minHeight: "48px",
    //     },
    //   },
    // },
    typography: themeTypography(themeOption),
  };


  
  const themes = createTheme(themeOptions);

  // const themes = createTheme({
  //   direction: "ltr",
  //   mixins: {
  //     toolbar: {
  //       minHeight: "48px",
  //       padding: "16px",
  //       "@media (min-width: 600px)": {
  //         minHeight: "48px",
  //       },
  //     },
  //   },
  //   typography: themeTypography(themeOption),
  // });

  themes.components = componentStyleOverrides(themeOption);

  return themes;
};

export default theme;
