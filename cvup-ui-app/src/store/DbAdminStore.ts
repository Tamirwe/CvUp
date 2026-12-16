import { makeAutoObservable, runInAction } from "mobx";
import {
  IDbBackupFile,
  IDbImportStatus,
  IDbStatus,
} from "../models/GeneralModels";
import DbAdminApi from "./api/DbAdminApi";

// The database page. It exists only on the dev server: the API has no DbAdmin
// controller outside Development, and the link and the route are not in the build.
export class DbAdminStore {
  private dbAdminApi;
  hasAccess = false;
  status?: IDbStatus;
  statusError = "";
  importStatus?: IDbImportStatus;

  constructor() {
    makeAutoObservable(this);
    this.dbAdminApi = new DbAdminApi();
  }

  get isImporting() {
    return this.importStatus?.state === "running";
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

  async getImportStatus() {
    const res = await this.dbAdminApi.getImportStatus();

    // A failed poll keeps the last known state, the next one will update it
    if (res.isSuccess) {
      runInAction(() => {
        this.importStatus = res.data;
      });
    }
  }

  // Returns an error message, or an empty string when the import started
  async startImport(file: IDbBackupFile) {
    const res = await this.dbAdminApi.startImport(file);
    await this.getImportStatus();

    if (res.isSuccess) {
      return "";
    }

    const message = (res.errorData as any)?.response?.data;
    return typeof message === "string" && message
      ? message
      : "The import could not be started";
  }
}
