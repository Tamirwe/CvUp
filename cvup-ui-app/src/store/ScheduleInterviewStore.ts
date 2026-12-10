import { makeAutoObservable } from "mobx";
import { IGoogleCalendarStatus, IScheduleInterviewSend } from "../models/GeneralModels";
import GoogleCalendarApi from "./api/GoogleCalendarApi";
import ScheduleInterviewApi from "./api/ScheduleInterviewApi";
import { RootStore } from "./RootStore";

// The connect popup is followed by polling the status: Google's pages cut the
// link to the opener, so the app cannot tell when the popup is closed
const GOOGLE_STATUS_POLL_MS = 3000;
const GOOGLE_STATUS_POLL_LIMIT_MS = 5 * 60 * 1000;

export class ScheduleInterviewStore {
  private scheduleInterviewApi;
  private googleCalendarApi;
  private _googleCalendarStatus: IGoogleCalendarStatus | null = null;
  private googleStatusPollTimer: ReturnType<typeof setInterval> | null = null;

  constructor(private rootStore: RootStore) {
    makeAutoObservable(this);
    this.scheduleInterviewApi = new ScheduleInterviewApi();
    this.googleCalendarApi = new GoogleCalendarApi();
  }

  reset() {
    this.stopGoogleStatusPoll();
    this.googleCalendarStatus = null;
  }

  get googleCalendarStatus() {
    return this._googleCalendarStatus;
  }

  set googleCalendarStatus(value: IGoogleCalendarStatus | null) {
    this._googleCalendarStatus = value;
  }

  async getGoogleCalendarStatus() {
    const res = await this.googleCalendarApi.getStatus();

    if (res.isSuccess && res.data) {
      this.googleCalendarStatus = res.data;
    }

    return res;
  }

  async connectGoogleCalendar() {
    // Opened before the await - a popup opened after it is blocked by the browser
    const popup = window.open("", "cvupGoogleCalendar", "width=520,height=700");

    const res = await this.googleCalendarApi.getAuthUrl();

    if (!res.isSuccess || !res.data) {
      popup?.close();
      return false;
    }

    if (popup) {
      popup.location.href = res.data;
    } else {
      window.open(res.data, "_blank");
    }

    this.startGoogleStatusPoll();

    return true;
  }

  async disconnectGoogleCalendar() {
    this.stopGoogleStatusPoll();

    const res = await this.googleCalendarApi.disconnect();

    await this.getGoogleCalendarStatus();

    return res;
  }

  private startGoogleStatusPoll() {
    this.stopGoogleStatusPoll();

    const startedAt = Date.now();

    this.googleStatusPollTimer = setInterval(async () => {
      await this.getGoogleCalendarStatus();

      if (
        this.googleCalendarStatus?.isConnected ||
        Date.now() - startedAt > GOOGLE_STATUS_POLL_LIMIT_MS
      ) {
        this.stopGoogleStatusPoll();
      }
    }, GOOGLE_STATUS_POLL_MS);
  }

  private stopGoogleStatusPoll() {
    if (this.googleStatusPollTimer) {
      clearInterval(this.googleStatusPollTimer);
      this.googleStatusPollTimer = null;
    }
  }

  async getScheduleInterview(positionId?: number, candidateId?: number) {
    this.rootStore.generalStore.backdrop = true;

    const res = await this.scheduleInterviewApi.getScheduleInterview(
      positionId,
      candidateId
    );

    this.rootStore.generalStore.backdrop = false;

    return res;
  }

  async addScheduleInterview(scheduleInterview: IScheduleInterviewSend) {
    this.rootStore.generalStore.backdrop = true;

    const res = await this.scheduleInterviewApi.addScheduleInterview(scheduleInterview);

    if (res.isSuccess) {
      await this.rootStore.candsStore.updateCandPositionStatus("customer_interview");
    }

    this.rootStore.generalStore.backdrop = false;

    return res;
  }

  async updateScheduleInterview(scheduleInterview: IScheduleInterviewSend) {
    this.rootStore.generalStore.backdrop = true;

    const res = await this.scheduleInterviewApi.updateScheduleInterview(scheduleInterview);

    this.rootStore.generalStore.backdrop = false;

    return res;
  }

  async cancelScheduleInterview(scheduleInterview: IScheduleInterviewSend) {
    this.rootStore.generalStore.backdrop = true;

    const res = await this.scheduleInterviewApi.cancelScheduleInterview(scheduleInterview);

    this.rootStore.generalStore.backdrop = false;

    return res;
  }
}
