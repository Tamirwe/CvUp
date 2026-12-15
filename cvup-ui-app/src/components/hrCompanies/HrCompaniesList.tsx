import { List, ListItemText, IconButton, ListItemButton } from "@mui/material";
import { useEffect } from "react";
import { useStore } from "../../Hooks/useStore";
import { MdOutlineDelete } from "react-icons/md";
import { IIdName } from "../../models/AuthModels";
import { observer } from "mobx-react";
import { CrudTypesEnum } from "../../models/GeneralEnums";

interface IProps {
  onAddEditDeleteclick: (hrCompany: IIdName, type: CrudTypesEnum) => void;
}

export const HrCompaniesList = observer((props: IProps) => {
  const { generalStore } = useStore();

  useEffect(() => {
    (async () => {
      await generalStore.getHrCompaniesList(false);
    })();
  }, []); // eslint-disable-line react-hooks/exhaustive-deps

  return (
    <List
      sx={{
        width: "100%",
        bgcolor: "background.paper",
        position: "relative",
        overflow: "auto",
        maxHeight: 300,
      }}
    >
      {generalStore.hrCompaniesList?.map((item, i) => {
        return (
          <ListItemButton
            onClick={() =>
              props.onAddEditDeleteclick(item, CrudTypesEnum.Update)
            }
            key={item.id}
            sx={{ borderBottom: "1px solid var(--line)" }}
          >
            <ListItemText>{item.name}</ListItemText>
            <IconButton
              onClick={(e) => {
                e.stopPropagation();
                e.preventDefault();
                props.onAddEditDeleteclick(item, CrudTypesEnum.Delete);
              }}
              sx={{ color: "var(--icon-faint)" }}
            >
              <MdOutlineDelete />
            </IconButton>
          </ListItemButton>
        );
      })}
    </List>
  );
});
