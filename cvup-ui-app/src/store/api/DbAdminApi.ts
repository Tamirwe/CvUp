import {
  IDbBackupFile,
  IDbImportStatus,
  IDbStatus,
} from "../../models/GeneralModels";
import BaseApi from "./BaseApi";

export default class DbAdminApi extends BaseApi {
  async getAccess() {
    return await this.apiWrapper2(async () => {
      return await this.http.get("DbAdmin/GetAccess");
    });
  }

  async getStatus() {
    return await this.apiWrapper2<IDbStatus>(async () => {
      return await this.http.get("DbAdmin/GetStatus");
    });
  }

  async getImportStatus() {
    return await this.apiWrapper2<IDbImportStatus>(async () => {
      return await this.http.get("DbAdmin/GetImportStatus");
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

  async deleteOldCopy(name: string) {
    return await this.apiWrapper2(async () => {
      return await this.http.delete("DbAdmin/DeleteOldCopy", {
        params: { name },
      });
    });
  }
}
