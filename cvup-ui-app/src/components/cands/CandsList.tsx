import {
  Box,
  Fab,
  IconButton,
  List,
  ListItem,
  ListItemButton,
  ListItemIcon,
  Slide,
} from "@mui/material";
import { format, isToday } from "date-fns";
import { observer } from "mobx-react-lite";
import { useCallback, useEffect, useRef, useState } from "react";
import {
  MdHistory,
  MdKeyboardArrowUp,
  MdOutlineFilterNone,
} from "react-icons/md";
import { useLocation, useNavigate } from "react-router-dom";
import { useStore } from "../../Hooks/useStore";
import { CandsSourceEnum } from "../../models/GeneralEnums";
import { ICand, ICandPosStage } from "../../models/GeneralModels";
import { isMobile } from "react-device-detect";
import styles from "./CandsList.module.scss";
import classNames from "classnames";

interface IProps {
  candsListData: ICand[];
  candsSource: CandsSourceEnum;
  advancedOpen?: boolean;
}

export const CandsList = observer(
  ({ candsListData, candsSource, advancedOpen }: IProps) => {
    const { candsStore, generalStore, positionsStore } = useStore();
    let location = useLocation();
    const navigate = useNavigate();

    const listRef = useRef<any>(null);
    // const [dupOpenCandId, setDupOpenCandId] = useState(0);
    const [listCands, setListCands] = useState<ICand[]>([]);
    const [isScrolled, setIsScrolled] = useState(false);

    useEffect(() => {
      if (candsListData) {
        setListCands([
          ...candsListData?.slice(0, Math.max(listCands.length, 50)),
        ]);
      }

      //setDupOpenCandId(0);
    }, [candsListData]); // eslint-disable-line react-hooks/exhaustive-deps

    useEffect(() => {
      setTimeout(() => {
        listRef.current.scrollTop = 0;
      }, 200);
    }, [positionsStore.selectedPosition]); // eslint-disable-line react-hooks/exhaustive-deps

    const onScroll = useCallback(() => {
      const instance = listRef.current;
      const sTop = instance.scrollTop;

      if (sTop > 50) {
        setIsScrolled(true);
      } else {
        setIsScrolled(false);
      }

      if (instance.scrollHeight - instance.clientHeight < sTop + 50) {
        if (listCands) {
          const numRecords = listCands.length;

          const newPosList = listCands.concat(
            candsListData?.slice(numRecords, numRecords + 50),
          );

          setListCands(newPosList);
        }

        // console.log(instance.scrollTop);
      }
    }, [listCands, setListCands]);

    useEffect(() => {
      const instance = listRef.current;

      instance.addEventListener("scroll", onScroll);

      return () => {
        instance.removeEventListener("scroll", onScroll);
      };
    }, [onScroll]);

    const candColor = (cand: ICand, posStage: ICandPosStage | undefined) => {
      let color = "";

      if (cand.isBlackList) {
        color = "#ff229b";
      } else if (posStage) {
        color = candsStore.findStageColor(posStage._tp) || "";
      } else if (!cand.isSeen) {
        color = generalStore.readableColor("green") || "";
      }

      return color;
    };

    return (
      <>
        <List
          ref={listRef}
          dense={true}
          sx={{
            height: isMobile
              ? advancedOpen
                ? "64vh"
                : "70vh"
              : advancedOpen
                ? "calc(100vh - 173px)"
                : "calc(100vh - 125px)",
          }}
          className={classNames({
            [styles.candList]: true,
            [styles.isMobile]: isMobile,
          })}
        >
          {listCands.map((cand, i) => {
            const posStage = cand.posStages?.find(
              (x) => x._pid === positionsStore.selectedPosition?.id,
            );
            return (
              <ListItem
                key={`${cand.candidateId}${i}`}
                data-candid={cand.candidateId}
                dense
                disablePadding
                component="nav"
                sx={{
                  flexDirection: "column",
                  alignItems: "normal",
                  direction: "rtl",
                  pl: "2px",
                }}
              >
                <ListItemButton
                  sx={{
                    pl: 0,
                    fontWeight: "bold",
                    color: candColor(cand, posStage),
                  }}
                  selected={
                    cand.candidateId === candsStore.candDisplay?.candidateId
                  }
                  onClick={async (event) => {
                    event.stopPropagation();
                    event.preventDefault();

                    if (location.pathname !== "/cv") {
                      navigate(`/cv`);
                    }

                    await candsStore.displayCv(cand, candsSource);

                    if (isMobile) {
                      generalStore.rightDrawerOpen = false;
                    }
                  }}
                >
                  <Box
                    sx={{
                      width: "100%",
                    }}
                  >
                    <div
                      style={{
                        display: "flex",
                        justifyContent: "space-between",
                        alignItems: "center",
                      }}
                    >
                      <div
                        title={
                          candsSource === CandsSourceEnum.AllCands
                            ? "Email subject"
                            : ""
                        }
                        className={classNames({
                          [styles.listItemText]: true,
                          [styles.isMobile]: isMobile,
                        })}
                      >
                        {candsSource === CandsSourceEnum.AllCands
                          ? cand.emailSubject
                              .replace("מועמדות חדשה מ", "")
                              .replace(" למשרת ", " - ")
                          : `${cand.firstName || ""} ${cand.lastName || ""}`}
                      </div>

                      <div
                        style={{
                          display: "flex",
                          alignItems: "center",
                        }}
                      >
                        <div
                          title="Cv received"
                          className={classNames({
                            [styles.listItemDate]: true,
                            [styles.isMobile]: isMobile,
                          })}
                        >
                          {posStage ? (
                            <div style={{ width: "100%", textAlign: "right" }}>
                              {` ${format(
                                new Date(posStage._dt),
                                "MMM d, yyyy",
                              )} - ${candsStore.findStageName(posStage._tp)} `}
                            </div>
                          ) : (
                            format(new Date(cand.cvSent), isToday(new Date(cand.cvSent)) ? "HH:mm" : "MMM d, yy")
                          )}
                        </div>
                        {candsSource === CandsSourceEnum.Position ? (
                          <ListItemIcon
                            title="Has duplicates cv`s"
                            sx={{
                              minWidth: 0,
                              visibility: "hidden",
                            }}
                          >
                            <IconButton
                              color="primary"
                              sx={{ fontSize: "0.8rem", paddingLeft: "1px" }}
                            >
                              <MdOutlineFilterNone />
                            </IconButton>
                          </ListItemIcon>
                        ) : (
                          <>
                            <ListItemIcon
                              title="Has duplicates cv`s"
                              sx={{
                                minWidth: 0,
                                visibility: cand.hasDuplicates
                                  ? "visible"
                                  : "hidden",
                              }}
                            >
                              <IconButton
                                color="primary"
                                sx={{ fontSize: "0.8rem", paddingLeft: "1px" }}
                              >
                                <MdOutlineFilterNone />
                              </IconButton>
                            </ListItemIcon>
                            <ListItemIcon
                              title="Has history"
                              sx={{
                                minWidth: 0,
                                visibility:
                                  cand.posStages && cand.posStages?.length > 0
                                    ? "visible"
                                    : "hidden",
                              }}
                            >
                              <IconButton
                                color="primary"
                                sx={{ fontSize: "0.8rem", paddingLeft: "1px" }}
                              >
                                <MdHistory />
                              </IconButton>
                            </ListItemIcon>
                          </>
                        )}
                      </div>
                    </div>
                    <div style={{ display: "flex", alignItems: "center", gap: "0.4rem" }}>
                      {cand.city && (
                        <div
                          className={classNames({
                            [styles.listItemCity]: true,
                            [styles.isMobile]: isMobile,
                          })}
                        >
                          {cand.city}
                        </div>
                      )}
                      {!cand.city && cand.locationAI && (
                        <div
                          className={classNames({
                            [styles.listItemCity]: true,
                            [styles.isMobile]: isMobile,
                          })}
                        >
                          {cand.locationAI}
                        </div>
                      )}
                      {((cand.estimateAgeAI != null &&
                          cand.estimateAgeAI > 0) ||
                          cand.seniorityHeAI) && (
                          <div
                            className={classNames({
                              [styles.listItemCity]: true,
                              [styles.isMobile]: isMobile,
                            })}
                            style={{ color: "var(--text-gold)" }}
                          >
                            {`(${[
                              cand.seniorityHeAI,
                              cand.estimateAgeAI != null &&
                              cand.estimateAgeAI > 0
                                ? cand.estimateAgeAI
                                : null,
                            ]
                              .filter(Boolean)
                              .join(", ")})`}
                          </div>
                        )}
                    </div>
                    <>
                      {cand.summaryAI && (
                          <div
                            style={{
                              fontSize: "0.9rem",
                              fontWeight: "normal",
                              color: "var(--text-blue-grey)",
                              whiteSpace: "normal",
                              wordBreak: "break-word",
                              textAlign: "right",
                              paddingLeft: "3.0rem",
                            }}
                            title={cand.summaryAI}
                          >
                            {cand.summaryAI}
                          </div>
                        )}
                        {cand.workExperienceAI?.length > 0 && (
                          <table
                            style={{
                              width: "100%",
                              fontSize: "0.85rem",
                              fontWeight: "normal",
                              color: "var(--text-soft)",
                              borderCollapse: "collapse",
                              marginTop: "0.3rem",
                            }}
                          >
                            <tbody>
                              {cand.workExperienceAI.map((w, i) => (
                                <tr key={i}>
                                  <td
                                    style={{
                                      padding: "1px 4px",
                                      fontWeight: "500",
                                      textAlign: "right",
                                      color: "var(--text-blue)",
                                    }}
                                  >
                                    {w.company}
                                  </td>
                                  <td
                                    style={{
                                      padding: "1px 4px",
                                      textAlign: "right",
                                      color: "var(--text-blue-deep)",
                                    }}
                                  >
                                    {w.title_he}
                                  </td>
                                </tr>
                              ))}
                            </tbody>
                          </table>
                        )}
                    </>
                  </Box>
                </ListItemButton>
              </ListItem>
            );
          })}
        </List>
        <Slide direction="up" in={isScrolled} mountOnEnter unmountOnExit>
          <Fab
            size="medium"
            color="primary"
            sx={{
              zIndex: 999,
              position: "fixed",
              bottom: "7rem",
              right: "4rem",
              fontSize: "2rem",
            }}
            onClick={() => {
              listRef.current.scrollTop = 0;
            }}
          >
            <MdKeyboardArrowUp />
          </Fab>
        </Slide>
      </>
    );
  },
);
