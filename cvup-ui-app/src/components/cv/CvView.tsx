import { observer } from "mobx-react";
import { PdfViewer } from "../../components/pdfViewer/PdfViewer";
import { useStore } from "../../Hooks/useStore";
import styles from "./CvView.module.scss";
import {
  Button,
  Grid,
  IconButton,
  Link,
  Paper,
  Stack,
  TextField,
} from "@mui/material";
import { CandsSourceEnum } from "../../models/GeneralEnums";
import { useCallback, useEffect, useRef, useState } from "react";
import { format } from "date-fns";
import { isMobile } from "react-device-detect";
import {
  MdContentCopy,
  MdKeyboardArrowDown,
  MdKeyboardArrowUp,
  MdOutlineOpenInFull,
} from "react-icons/md";
import { copyToClipBoard } from "../../utils/GeneralUtils";
import { CandsPosStagesList } from "../cands/CandsPosStagesList";
import { CandDupCvsList } from "../cands/CandDupCvsList";
import { CvViewButtons } from "./CvViewButtons";
import { useLocation, useNavigate } from "react-router-dom";
import { PosStages } from "./PosStages";
import useDebounce from "../../Hooks/useDebounce";

export const CvView = observer(() => {
  const { candsStore, authStore, generalStore } = useStore();
  const navigate = useNavigate();
  let location = useLocation();
  const [candidateName, setCandidateName] = useState("");
  const [review, setReview] = useState("");
  const debouncedValue = useDebounce<string>(review, 500);
  const [isLoaded, setIsLoaded] = useState(false);
  const [showActionButtons, setShowActionButtons] = useState(false);

  const scrollRef = useRef<any>(null);

  useEffect(() => {
    if (isLoaded) {
      candsStore.saveReviewToLocalStorage(review);
    }
  }, [debouncedValue]);

  useEffect(() => {
    scrollRef.current.scrollTop = 0;

    if (candsStore.candDisplay) {
      candsStore.candReviewSync = "";
      setIsLoaded(false);
      getCandName();
      generalStore.showReviewCandDialog = false;
      setReview(candsStore.candDisplay?.review || "");
      candsStore.getDuplicatesCvsList(candsStore.candDisplay);
    }
  }, [candsStore.candDisplay]);

  useEffect(() => {
    if (candsStore.candDisplay) {
      const posCand = candsStore.posCandsList.find(
        (x) => x.candidateId === candsStore.candDisplay?.candidateId,
      );

      if (posCand) {
        candsStore.displayCv(posCand, CandsSourceEnum.Position);
      }
    }
  }, [candsStore.posCandsList]);

  const highlightReviewKeywords = (html: string) => {
    const keywords = candsStore.keywordsHighLight;

    if (!html || !keywords?.length) {
      return html;
    }

    const pattern = keywords
      .map((k) => k.replace(/[.*+?^${}()|[\]\\]/g, "\\$&"))
      .join("|");

    const regex = new RegExp(`(${pattern})`, "gi");

    return html
      .split(/(<[^>]+>)/g)
      .map((part) =>
        part.startsWith("<") ? part : part.replace(regex, "<mark>$1</mark>"),
      )
      .join("");
  };

  const getCandName = useCallback(() => {
    let fullName = `${candsStore.candDisplay?.firstName || ""} ${
      candsStore.candDisplay?.lastName || ""
    }`;

    if (!fullName.trim()) {
      fullName = "Name not found";
    }

    setCandidateName(fullName);
  }, []);

  useEffect(() => {
    if (generalStore.showInterviewFullDialog) {
      candsStore.candReviewSync = review;
    } else if (candsStore.candReviewSync !== "") {
      setReview(candsStore.candReviewSync);
    }
  }, [generalStore.showInterviewFullDialog]);

  return (
    <Paper elevation={3} sx={{ margin: "0rem" }}>
      <div
        ref={scrollRef}
        className={styles.scrollCv}
        style={{
          marginTop: "0.5rem",
          overflow:
            isMobile &&
            (generalStore.rightDrawerOpen || generalStore.leftDrawerOpen)
              ? "hidden"
              : "scroll",
        }}
      >
        {candsStore.candDisplay && (
          <Grid
            container
            sx={{
              direction: "rtl",
              padding: "1rem 1.5rem 1rem 1rem",
            }}
          >
            <Grid item xs={12}>
              <Grid container sx={{ paddingTop: "1rem" }}>
                {/* Candidate name, email, phone */}
                <Grid item xs={12} lg={7}>
                  <Grid
                    container
                    sx={{
                      display: "flex",
                      flexWrap: "wrap",
                      alignItems: "center",
                      gap: "1rem",
                    }}
                  >
                    <Grid item>
                      <span
                        style={{
                          whiteSpace: "nowrap",
                          fontSize: "1.3rem",
                          fontWeight: 700,
                          color: candsStore.candDisplay?.isBlackList
                            ? "#ff229b"
                            : undefined,
                        }}
                      >
                        <Link
                          href="#"
                          title="Edit candidate details"
                          underline="hover"
                          onClick={(e) => {
                            e.preventDefault();
                            generalStore.showCandFormDialog = true;
                          }}
                        >
                          {candidateName}
                        </Link>{" "}
                        {candsStore.candDisplay?.city && (
                          <span
                            style={{
                              color: "var(--text-muted)",
                              fontSize: "1rem",
                              fontWeight: 400,
                            }}
                          >
                            {" - "} {candsStore.candDisplay?.city}
                          </span>
                        )}
                      </span>
                    </Grid>
                    <Grid item>
                      <span>{candsStore.candDisplay?.email} </span>
                      &nbsp;
                      {!isMobile && (
                        <Link
                          title="Copy email"
                          href="#"
                          onClick={async () => {
                            await copyToClipBoard(
                              candsStore.candDisplay?.email || "",
                            );
                          }}
                        >
                          <MdContentCopy />
                        </Link>
                      )}
                    </Grid>
                    <Grid item>
                      {candsStore.candDisplay?.phone && (
                        <Link
                          href={`tel:${candsStore.candDisplay.phone}`}
                          sx={{ fontWeight: "bold", fontSize: "1.1rem" }}
                        >
                          {candsStore.candDisplay.phone}
                        </Link>
                      )}
                    </Grid>
                  </Grid>
                </Grid>
                {/* Position stages */}
                <Grid item xs={12} lg={5}>
                  <PosStages />
                </Grid>
              </Grid>
            </Grid>
            <CvViewButtons />

            <Grid item xs={12} lg={12}>
              {candsStore.candDisplay?.allCustomersReviews && (
                <div>
                  <div
                    style={{
                      padding: "1.5rem 0 0.2rem 0",
                    }}
                  >
                    <Link
                      title="Review updated"
                      sx={{ whiteSpace: "nowrap" }}
                      href="#"
                      onClick={() => {
                        generalStore.showCustomerReviewCandDialog =
                          !generalStore.showCustomerReviewCandDialog;
                      }}
                    >
                      Customers Reviews
                    </Link>
                  </div>

                  {candsStore.candDisplay?.allCustomersReviews?.map(
                    (rev, i) => {
                      return (
                        <div key={i} style={{ paddingBottom: "0.432rem" }}>
                          <div
                            style={{
                              display: "flex",
                              flexFlow: "wrap",
                            }}
                          >
                            <div
                              className={styles.custReviewTitle}
                              style={{ minWidth: "5.5rem" }}
                            >
                              {format(
                                new Date(rev.updated || ""),
                                "MMM d, yyyy",
                              )}{" "}
                            </div>
                            <div className={styles.custReviewTitle}>
                              {rev.posName} -&nbsp;
                            </div>
                            <div className={styles.custReviewTitle}>
                              {rev.custName} :&nbsp;
                            </div>
                            <div style={{ paddingRight: "0.53rem" }}>
                              {rev.review}
                            </div>
                          </div>
                        </div>
                      );
                    },
                  )}
                </div>
              )}
            </Grid>


            <Grid item xs={12} lg={12}>
              {candsStore.candDisplay?.review &&
                candsStore.candDisplay?.reviewDate && (
                  <div
                    title="Review updated date"
                    style={{
                      display: "flex",
                      flexDirection: "row-reverse",
                      fontSize: "0.75rem",
                      paddingTop: "1rem",
                    }}
                  >
                    <Link
                      title="Review updated"
                      sx={{ whiteSpace: "nowrap" }}
                      href="#"
                      onClick={() => {
                        generalStore.showReviewCandDialog =
                          !generalStore.showReviewCandDialog;
                      }}
                    >
                      <span style={{ direction: "ltr" }}></span>
                      {format(
                        new Date(candsStore.candDisplay?.reviewDate),
                        "MMM d, yyyy",
                      )}{" "}
                    </Link>
                  </div>
                )}
              <div>
                {generalStore.showReviewCandDialog && !isMobile ? (
                  <Grid container justifyContent="space-between">
                    <Grid item xs={12}>
                      <TextField
                        sx={{
                          direction: "rtl",
                          //"& .MuiInputBase-input": { maxHeight: "calc(100% - 21rem)" },
                        }}
                        fullWidth
                        multiline
                        rows={17}
                        margin="normal"
                        type="text"
                        id="description"
                        label="Description"
                        variant="outlined"
                        onChange={(e) => {
                          setReview(e.target.value);
                          !isLoaded && setIsLoaded(true);
                        }}
                        value={review}
                      />
                    </Grid>
                    <Grid item xs={12}>
                      <Stack direction="row" justifyContent="flex-end" gap={1}>
                        <IconButton
                          title="Open review in full window"
                          onClick={() => {
                            setReview(candsStore.candDisplay?.review || "");
                            generalStore.showInterviewFullDialog =
                              !generalStore.showInterviewFullDialog;
                          }}
                        >
                          <MdOutlineOpenInFull />
                        </IconButton>
                        <Button
                          color="secondary"
                          onClick={() => {
                            setReview(candsStore.candDisplay?.review || "");
                            generalStore.showReviewCandDialog = false;
                          }}
                        >
                          Cancel
                        </Button>

                        <Button
                          color="secondary"
                          onClick={async () => {
                            const res = await candsStore.saveCandReview(review);
                          }}
                        >
                          Save
                        </Button>
                      </Stack>
                    </Grid>
                  </Grid>
                ) : (
                  <pre
                    className="savedReview"
                    onClick={() => {
                      generalStore.showReviewCandDialog =
                        !generalStore.showReviewCandDialog;
                    }}
                    style={{
                      whiteSpace: "break-spaces",
                      direction: authStore.isRtl ? "rtl" : "ltr",
                      textAlign: authStore.isRtl ? "right" : "left",
                      fontFamily: "inherit",
                      margin: 0,
                    }}
                    dangerouslySetInnerHTML={{
                      __html: highlightReviewKeywords(
                        candsStore.candDisplay?.review || "",
                      ),
                    }}
                  ></pre>
                )}
              </div>
            </Grid>

            <Grid item xs={12} lg={12}>
              <Grid container>
                {candsStore.candDisplay.posStages &&
                candsStore.candDisplay.posStages?.length > 0 ? (
                  <Grid item xs={12} lg={6} pl={2}>
                    <div
                      style={{
                        padding: "1.5rem 0 0.2rem 0",
                        color: "#149bed",
                        fontSize: "1rem",
                        fontWeight: 500,
                      }}
                    >
                      History
                    </div>
                    <div
                      style={{
                        border: "1px solid var(--line-pink)",
                        padding: "0.5rem 1rem 1rem 1rem",
                      }}
                    >
                      <CandsPosStagesList
                        cand={candsStore.candDisplay}
                        candsSource={CandsSourceEnum.AllCands}
                      />
                    </div>
                  </Grid>
                ) : (
                  <Grid item xs={12} lg={6} pl={2}></Grid>
                )}
                <Grid item xs={12} lg={6}>
                  <div
                    style={{
                      padding: "1.5rem 0 0.2rem 0",
                      color: "#149bed",
                      fontSize: "1rem",
                      fontWeight: 500,
                    }}
                  >
                    Duplicates cv`s
                  </div>
                  <CandDupCvsList
                    candPosCvId={candsStore.candDisplay?.posCvId}
                  />
                </Grid>
              </Grid>
            </Grid>
          </Grid>
        )}
        <PdfViewer />
        <br />
        <br />
        <br />
      </div>
      {isMobile && candsStore.candDisplay && (
        <div style={{ position: "fixed", bottom: "1rem", right: "0.1rem" }}>
          <IconButton
            title="Next"
            sx={{ display: "block", fontSize: "3rem", color: "var(--nav-arrow)" }}
            size="medium"
            onClick={async (event) => {
              event.stopPropagation();
              event.preventDefault();

              if (location.pathname !== "/cv") {
                navigate(`/cv`);
              }

              await candsStore.nexePrevCv(-1);
            }}
          >
            <MdKeyboardArrowUp />
          </IconButton>
          <IconButton
            title="Previous"
            sx={{ display: "block", fontSize: "3rem", color: "var(--nav-arrow)" }}
            size="medium"
            onClick={async (event) => {
              event.stopPropagation();
              event.preventDefault();

              if (location.pathname !== "/cv") {
                navigate(`/cv`);
              }

              await candsStore.nexePrevCv(1);
            }}
          >
            <MdKeyboardArrowDown />
          </IconButton>
        </div>
      )}
    </Paper>
  );
});
