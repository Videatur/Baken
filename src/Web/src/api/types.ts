/** The API's request and response types. Moments are ISO 8601 strings, days are yyyy-mm-dd. */

export type Language = 'Dutch' | 'French' | 'English';
export type EntityCategory = 'OutOfScope' | 'Important' | 'Essential';

export interface OrganisationProfile {
  name: string;
  enterpriseNumber: string;
  category: EntityCategory;
  isTrustServiceProvider: boolean;
  annualTurnoverEur: number;
  securityContactEmail: string;
  language: Language;
}

export type IncidentCategory =
  | 'Ransomware'
  | 'Phishing'
  | 'AccountCompromise'
  | 'DataBreach'
  | 'DenialOfService'
  | 'SupplierOutage'
  | 'SystemFailure'
  | 'Other';
export type IncidentStatus = 'Investigating' | 'Resolved' | 'Closed';
export type Significance = 'Undecided' | 'NotSignificant' | 'Significant';
export type ReportStage =
  'EarlyWarning' | 'IncidentNotification' | 'IntermediateReport' | 'ProgressReport' | 'FinalReport';
export type MilestoneStatus = 'Waiting' | 'Open' | 'Overdue' | 'Submitted' | 'SubmittedLate';
export type SignificanceCriterion =
  'MaliciousDisruption' | 'ServiceUnavailable' | 'FinancialLoss' | 'TradeSecrets' | 'DamageToOthers';

export interface Milestone {
  stage: ReportStage;
  dueAt: string | null;
  submittedAt: string | null;
  status: MilestoneStatus;
}

export interface IncidentSummary {
  id: string;
  reference: string;
  title: string;
  category: IncidentCategory;
  status: IncidentStatus;
  significance: Significance;
  detectedAt: string;
  nextDeadline: Milestone | null;
}

export interface ImpactFacts {
  suspectedMalicious: boolean;
  severeOperationalDisruption: boolean;
  personalDataInvolved: boolean;
  crossBorderImpact: boolean;
  usersAffectedPercent: number | null;
  unavailableMinutes: number;
  financialLossEur: number;
  tradeSecretsStolen: boolean;
  considerableDamageToOthers: boolean;
}

export interface IncidentReport {
  stage: ReportStage;
  submittedAt: string;
  authorityReference: string | null;
  content: string;
  submittedBy: string;
}

export interface IncidentDetails {
  summary: IncidentSummary;
  description: string;
  affectedServices: string;
  registeredBy: string;
  impact: ImpactFacts;
  criteriaMet: SignificanceCriterion[];
  financialLossThresholdEur: number;
  significanceRationale: string | null;
  awareAt: string | null;
  resolvedAt: string | null;
  rootCause: string | null;
  milestones: Milestone[];
  reports: IncidentReport[];
  notes: { writtenAt: string; author: string; message: string }[];
  reminders: { stage: ReportStage; kind: string; sentAt: string }[];
}

export interface NewIncident {
  title: string;
  description: string;
  category: IncidentCategory;
  affectedServices: string;
  detectedAt: string;
}

export interface ControlAnswer {
  isApplicable: boolean;
  documentation: number | null;
  implementation: number | null;
  notes: string | null;
}

export interface Control {
  code: string;
  title: string;
  evidenceHint: string;
  keyMeasure: boolean;
  meetsTarget: boolean;
  answer: (ControlAnswer & { answeredBy: string; answeredAt: string }) | null;
}

export interface AssessmentCategory {
  code: string;
  function: string;
  name: string;
  score: number;
  controls: Control[];
}

export interface Assessment {
  framework: string;
  startedAt: string;
  completedAt: string | null;
  total: number;
  target: number;
  passes: boolean;
  answeredCount: number;
  controlCount: number;
  categories: AssessmentCategory[];
}

export interface Evidence {
  id: string;
  controlCode: string;
  fileName: string;
  sizeInBytes: number;
  sha256: string;
  uploadedBy: string;
  uploadedAt: string;
}

export type ActionStatus = 'Open' | 'InProgress' | 'Done';

export interface ActionUpdate {
  title: string;
  owner: string | null;
  dueOn: string;
  status: ActionStatus;
}

export interface ImprovementAction extends ActionUpdate {
  id: string;
  controlCode: string;
  isLate: boolean;
}

export type Criticality = 'Low' | 'Medium' | 'High';
export type RiskLevel = 'Unknown' | 'Low' | 'Medium' | 'High';
export type SupplierAnswer = 'No' | 'Partially' | 'Yes';

export interface NewSupplier {
  name: string;
  service: string;
  contactEmail: string;
  criticality: Criticality;
}

export interface Supplier extends NewSupplier {
  id: string;
  risk: RiskLevel;
  latestQuestionnaire: {
    status: 'Waiting' | 'Answered' | 'Expired' | 'Withdrawn';
    sentAt: string;
    expiresAt: string;
    answeredAt: string | null;
    respondentName: string | null;
    remarks: string | null;
    score: number | null;
    answers: { question: string; answer: SupplierAnswer }[];
  } | null;
}

export interface Questionnaire {
  askedBy: string;
  supplierName: string;
  expiresAt: string;
  questions: { code: string; text: string }[];
}

export interface AuditEntry {
  sequence: number;
  occurredAt: string;
  userName: string;
  action: 'Created' | 'Updated' | 'Deleted';
  entityType: string;
  entityId: string;
  changes: Record<string, { Old?: unknown; New?: unknown }>;
}

export interface AuditPage {
  entries: AuditEntry[];
  nextBefore: number | null;
}

export interface LedgerVerification {
  isIntact: boolean;
  digestsChecked: number;
  latestDigestAt: string | null;
  problem: string | null;
}

export interface Dashboard {
  openIncidents: IncidentSummary[];
  assessment: {
    total: number;
    target: number;
    passes: boolean;
    failingKeyMeasures: number;
    answeredCount: number;
    controlCount: number;
  } | null;
  openActions: number;
  lateActions: number;
  supplierCount: number;
  highRiskSuppliers: number;
  unratedSuppliers: number;
}
