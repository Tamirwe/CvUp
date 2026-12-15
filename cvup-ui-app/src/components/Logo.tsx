import { observer } from "mobx-react";
import { CSSProperties } from "react";
import logo from "../assets/images/CvUpLogo2.png";
import logoNight from "../assets/images/CvUpLogo2Night.png";
import { useStore } from "../Hooks/useStore";

interface IProps {
  style?: CSSProperties;
}

export const Logo = observer(({ style }: IProps) => {
  const { generalStore } = useStore();

  return (
    <img
      src={generalStore.nightMode ? logoNight : logo}
      alt="CvUp"
      style={{ display: "block", ...style }}
    />
  );
});
