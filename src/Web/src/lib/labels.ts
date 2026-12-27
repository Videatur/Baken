import type {
  ActionStatus,
  EntityCategory,
  IncidentCategory,
  MilestoneStatus,
  ReportStage,
  Significance,
  SignificanceCriterion,
} from '../api/types';

/** Texts for the code names the API uses. */

export const stageLabels: Record<ReportStage, string> = {
  EarlyWarning: 'Early warning',
  IncidentNotification: 'Incident notification',
  IntermediateReport: 'Intermediate report',
  ProgressReport: 'Progress report',
  FinalReport: 'Final report',
};

export const milestoneLabels: Record<MilestoneStatus, string> = {
  Waiting: 'Not started',
  Open: 'Open',
  Overdue: 'Overdue',
  Submitted: 'Sent on time',
  SubmittedLate: 'Sent late',
};

export const categoryLabels: Record<IncidentCategory, string> = {
  Ransomware: 'Ransomware',
  Phishing: 'Phishing',
  AccountCompromise: 'Compromised account',
  DataBreach: 'Data breach',
  DenialOfService: 'Denial of service',
  SupplierOutage: 'Outage at a supplier',
  SystemFailure: 'System failure',
  Other: 'Other',
};

export const significanceLabels: Record<Significance, string> = {
  Undecided: 'Not decided yet',
  NotSignificant: 'Not significant',
  Significant: 'Significant',
};

export const criterionLabels: Record<SignificanceCriterion, string> = {
  MaliciousDisruption: 'Suspected attack that severely disrupts operations',
  ServiceUnavailable: 'At least 20% of users without service for an hour or more',
  FinancialLoss: 'Direct financial loss above the threshold',
  TradeSecrets: 'Trade secrets stolen',
  DamageToOthers: 'Considerable damage to other people or companies',
};

export const entityCategoryLabels: Record<EntityCategory, string> = {
  OutOfScope: 'Not in scope of NIS2',
  Important: 'Important entity',
  Essential: 'Essential entity',
};

export const actionStatusLabels: Record<ActionStatus, string> = {
  Open: 'Open',
  InProgress: 'In progress',
  Done: 'Done',
};

/** The five maturity levels of CyberFundamentals. */
export const maturityLevels = [
  { value: 1, label: '1 Initial' },
  { value: 2, label: '2 Repeatable' },
  { value: 3, label: '3 Defined' },
  { value: 4, label: '4 Managed' },
  { value: 5, label: '5 Optimizing' },
];
