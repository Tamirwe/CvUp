import { makeAutoObservable, runInAction } from "mobx";
import {
  IDbBackupFile,
  IDbJob,
  IDbStatus,
} from "../models/GeneralModels";
import DbAdminApi from "./api/DbAdminApi";

// The API answers 400 with the reason as plain text
const getErrorMessage = (errorData: any, defaultMessage: string) => {
  const message = errorData?.response?.data;
  return typeof message === "string" && message ? message : defaultMessage;
};

// The database page. It exists only on the dev server: the API has no DbAdmin
// controller outside Development, and the link and the route are not in the build.
export class DbAdminStore {
  private dbAdminApi;
  hasAccess = false;
  status?: IDbStatus;
  statusError = "";
  job?: IDbJob;

  constructor() {
    makeAutoObservable(this);
    this.dbAdminApi = new DbAdminApi();
  }

  get isRunning() {
    return this.job?.state === "running";
  }

  async checkAccess() {
    const res = await this.dbAdminApi.getAccess();

    runInAction(() => {
      this.hasAccess = res.isSuccess;
    });
  }

  async getStatus() {
    const res = await this.dbAdminApi.getStatus();

    runInAction(() => {
      this.statusError = res.isSuccess
        ? ""
        : "The database status could not be loaded";

      if (res.isSuccess) {
        this.status = res.data;
      }
    });
  }

  async getJob() {
    const res = await this.dbAdminApi.getJob();

    // A failed poll keeps the last known state, the next one will update it
    if (res.isSuccess) {
      runInAction(() => {
        this.job = res.data;
      });
    }
  }

  // Returns an error message, or an empty string when the import started
  async startImport(file: IDbBackupFile) {
    const res = await this.dbAdminApi.startImport(file);
    await this.getJob();

    return res.isSuccess
      ? ""
      : getErrorMessage(res.errorData, "The import could not be started");
  }

  // Returns an error message, or an empty string when the migrations started
  async runMigrations() {
    const res = await this.dbAdminApi.runMigrations();
    await this.getJob();

    return res.isSuccess
      ? ""
      : getErrorMessage(res.errorData, "The migrations could not be started");
  }

  // Returns an error message, or an empty string when the copy was deleted
  async deleteOldCopy(name: string) {
    const res = await this.dbAdminApi.deleteOldCopy(name);
    await this.getStatus();

    return res.isSuccess
      ? ""
      : getErrorMessage(res.errorData, `${name} could not be deleted`);
  }
}
