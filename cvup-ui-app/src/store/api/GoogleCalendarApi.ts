import { IGoogleCalendarStatus } from "../../models/GeneralModels";
import BaseApi from "./BaseApi";

export default class GoogleCalendarApi extends BaseApi {
  async getStatus() {
    return await this.apiWrapper2<IGoogleCalendarStatus>(async () => {
      return await this.http.get("GoogleCalendar/GetStatus");
    });
  }

  async getAuthUrl() {
    return await this.apiWrapper2<string>(async () => {
      return await this.http.get("GoogleCalendar/GetAuthUrl");
    });
  }

  async disconnect() {
    return await this.apiWrapper2(async () => {
      return await this.http.post("GoogleCalendar/Disconnect");
    });
  }
}
