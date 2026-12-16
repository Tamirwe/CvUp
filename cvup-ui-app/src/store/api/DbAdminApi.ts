import {
  IDbBackupFile,
  IDbJob,
  IDbStatus,
} from "../../models/GeneralModels";
import BaseApi from "./BaseApi";

export default class DbAdminApi extends BaseApi {
  async getAccess() {
    return await this.apiWrapper2(async () => {
      return await this.http.get("DbStatus/GetAccess");
    });
  }

  async getStatus() {
    return await this.apiWrapper2<IDbStatus>(async () => {
      return await this.http.get("DbStatus/GetStatus");
    });
  }

  async getJob() {
    return await this.apiWrapper2<IDbJob>(async () => {
      return await this.http.get("DbAdmin/GetJobStatus");
    });
  }

  async startImport(file: IDbBackupFile) {
    return await this.apiWrapper2(async () => {
      return await this.http.post("DbAdmin/StartImport", {
        fileName: file.fileName,
        folder: file.folder,
      });
    });
  }

  async runMigrations() {
    return await this.apiWrapper2(async () => {
      return await this.http.post("DbAdmin/RunMigrations");
    });
  }

  async deleteOldCopy(name: string) {
    return await this.apiWrapper2(async () => {
      return await this.http.delete("DbAdmin/DeleteOldCopy", {
        params: { name },
      });
    });
  }
}
