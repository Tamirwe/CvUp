import { PositionStatusEnum, UserRoleEnum } from "./GeneralEnums";

export interface ISelectBox {
  id: number;
  name: string;
  isSelected?: boolean;
}

export interface IUserClaims {
  CompanyId?: string;
  UserId?: string;
  DisplayName?: string;
  email?: string;
  role?: UserRoleEnum;
}

export interface ICand {
  cvId: number;
  posCvId?: number;
  review?: string;
  customerReview?: string;
  candidateId: number;
  keyId: string;
  phone?: string;
  city?: string;
  email?: string;
  emailSubject: string;
  firstName?: string;
  lastName?: string;
  fileType: string;
  cvSent: Date;
  candFoldersIds: number[];
  candPosIds: number[];
  hasDuplicates: boolean;
  posStages?: ICandPosStage[];
  isSeen: boolean;
  reviewDate?: Date;
  score: number | null;
  allCustomersReviews?: ICustomersReviews[];
  candPosHistory?: ICandPosHistory;
  isBlackList: boolean;
  nameAI?: string;
  estimateAgeAI: number | null;
  locationAI?: string;
  jobsTitlesAI: string[];
  professionWordsAI: string[];
  seniorityHeAI?: string;
  educationAI: IEducationAI[];
  workExperienceAI: IWorkExperienceAI[];
  companiesAI?: string[];
  summaryAI?: string;
}

export interface IEducationAI {
  degree: string;
  field_he: string;
  field_en: string;
}

export interface IWorkExperienceAI {
  company: string;
  title_he: string;
  title_en: string;
  title_raw: string;
  seniority_he: string;
  seniority_en: string;
  start_year: number;
  end_year: number | null;
  is_current: boolean;
}

export interface ICandPosHistory {
  callEmailToCandidate?: Date;
  emailToContact?: Date;
  rejectEmailToCandidate?: Date;
  customerInterview?: Date;
  removeCandidacy?: Date;
  rejected?: Date;
  accepted?: Date;
}

export interface ICandPosStage {
  _pid: number;
  _tp: string;
  _dt: string;
  _ec: string;
}

export interface ICustomersReviews {
  candId: number;
  posId: number;
  custId: number;
  posName: string;
  custName: string;
  review: string;
  updated?: Date;
}
export interface IPosStagesType {
  stageType: string;
  order: number;
  name: string;
  color?: string;
}

export interface ICandCv {
  cvId: number;
  candidateId: number;
  keyId: string;
  emailSubject: string;
  fileType: string;
  cvSent: Date;
}

export interface IPosCandCvs {
  cvId: number;
  keyId: string;
  isSentByEmail: boolean;
}

export interface IPosition {
  id: number;
  name: string;
  descr?: string;
  requirements?: string;
  updated: Date;
  created: Date;
  status: PositionStatusEnum;
  customerId: number;
  customerName: string;
  interviewersIds: number[];
  contactsIds: number[];
  emailsubjectAddon?: string;
  remarks?: string;
  matchEmailsubject?: string;
  candsCount?: number;
  positionAd?: string;
}

export interface IPositionTypeCount {
  id: number;
  typeName: string;
  todayCount?: string;
  yesterdayCount?: string;
}

export interface IPositionType {
  id: number;
  typeName: string;
  dateUpdated: Date;
}

export interface ICvReview {
  candidateId: number;
  reviewHtml: string;
  reviewText: string;
}

export interface IEmailsAddress {
  id?: number;
  Name?: string;
  Address?: string;
  userTyped?: boolean;
}

export interface IEmailForm {
  subject: string;
  subjectAdditionalText?: string;
  body: string;
}

export interface IEmailTemplate {
  id: number;
  name: string;
  subject: string;
  body: string;
  stageToUpdate?: string;
  templateType?: string;
}

export interface ICandPosStageTypeUpdate {
  positionId: number;
  candidateId: number;
  stageType: string;
  newDate?: Date;
}

export interface ISendEmail {
  toAddresses: IEmailsAddress[];
  subject: string;
  body: string;
  attachCvs?: IAttachCv[];
  // candId?: number;
  // cvId?: number;
  // positionId?: number;
  // customerId?: number;
  // positionName?: string;
  // customerName?: string;
}

export interface IAttachCv {
  cvKey: string;
  name: string;
}

export interface IContact {
  id: number;
  firstName: string;
  lastName: string;
  customerId: number;
  customerName?: string;
  email: string;
  phone: string;
  role: string;
}

export interface ICustomer {
  id: number;
  name: string;
  address?: string;
  descr?: string;
  created?: Date;
}

export interface IFolder {
  id: number;
  name: string;
  parentId: number;
}

export interface IFolderNode {
  folder: IFolder;
  children: IFolder[];
}

export interface ISearchModel {
  id?: number;
  value: string;
  exact: boolean;
  star?: boolean;
  advancedValue?: string;
  updated?: Date;
  luceneFilter?: string;
}

export interface ICandsReport {
  candidateId: number;
  firstName: string;
  lastName: string;
  positionId?: number;
  customerId?: number;
  positionName?: string;
  stageDate?: Date;
}

export interface IRestoreCandDetails {
  id: number;
  firstName: string;
  lastName: string;
  review: string;
  updatedDateTime: string;
}

export interface IPositionAiRewriteResult {
  requirements?: string;
  description?: string;
}

export interface SearchTermsModel {
  id: number;
  positionId: number;
  mustHave: string[];
  shouldHave: string[];
  mustHaveInResult: string[];
  shouldHaveInResult: string[];
  aiSearchPhrase?: string;
  isAiSearch: boolean;
  isIndexSearch: boolean;
}

export interface ISearchTermsListItem {
  id: number;
  searchDescr?: string;
}

export interface IContractSend {
  id: number;
  contractTemplateName: string;
  contractTemplateDescr?: string;
  companyName: string;
  companyAddress?: string;
  companyIdNumber?: string;
  contactName?: string;
  emailAddress: string;
  emailSubject?: string;
  emailBody?: string;
  dateSent: string;
}

export interface ISendContract {
  contractTemplateId: number;
  companyName: string;
  // The customer's business registration number
  companyIdNumber: string;
  companyAddress: string;
  contactName: string;
  emailAddress: string;
  emailSubject: string;
  emailBody: string;
}

export interface IContractTemplate {
  id: number;
  name: string;
  descr?: string;
  dateCreated: Date;
}

export interface IScheduleInterviewSend {
  id?: number;
  positionId?: number;
  candidateId?: number;
  subject: string;
  start: string;
  durationMinutes: number;
  location?: string;
  notes?: string;
  candidates: IEmailsAddress[];
  contacts: IEmailsAddress[];
  optionalParticipants: IEmailsAddress[];
  isAddMeAsOptionalGuest: boolean;
  // The candidate and the contacts get separate meetings, only the contacts get the cv
  isHideRecipients: boolean;
  attachCvs?: IAttachCv[];
}

export interface IGoogleCalendarStatus {
  // The Google client is set in the API .env, without it the feature is hidden
  isConfigured: boolean;
  isConnected: boolean;
  email?: string;
}

export interface IScheduleInterview {
  id: number;
  subject: string;
  candidates: IEmailsAddress[];
  contacts: IEmailsAddress[];
  positionId?: number;
  startDate?: Date;
  startTime?: Date;
  durationMinutes: number;
  location?: string;
  notes?: string;
}
export interface IDbSize {
  name: string;
  rowsEstimate: number;
  sizeBytes: number;
}

export interface IDbBackupFile {
  fileName: string;
  folder: string;
  sizeBytes: number;
  modified: string;
}

export interface IDbStatus {
  database: string;
  isDev: boolean;
  hasMigrationLog: boolean;
  summary: {
    sizeBytes: number;
    candidates: number;
    cvs: number;
    newestCv?: string;
  };
  tables: IDbSize[];
  otherDatabases: IDbSize[];
  queue: { queueName: string; status: string; jobs: number }[];
  migrations: { filename: string; appliedAt?: string }[];
  backups: IDbBackupFile[];
}

export interface IDbJob {
  kind: "" | "import" | "migrations";
  state: "idle" | "running" | "done" | "failed";
  fileName: string;
  startedAt?: string;
  finishedAt?: string;
  lines: string[];
}
