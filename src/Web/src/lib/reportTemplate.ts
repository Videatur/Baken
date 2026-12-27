import type { ImpactFacts, IncidentDetails, ReportStage } from '../api/types';
import { formatMoment } from './dates';
import { categoryLabels } from './labels';

/**
 * A first draft of a report for the CSIRT, made from what is already known. It follows the content the law asks for
 * at each stage. The user completes it, sends it through the CCB's portal and records it here.
 */
export function draftReport(stage: ReportStage, incident: IncidentDetails): string {
  const sections = stage === 'EarlyWarning' ? earlyWarning(incident) : fullReport(stage, incident);
  return sections.join('\n');
}

function earlyWarning({ summary, impact, affectedServices, awareAt }: IncidentDetails): string[] {
  return [
    `Incident: ${summary.reference}, ${categoryLabels[summary.category].toLowerCase()}`,
    `Aware since: ${awareAt ? formatMoment(awareAt) : 'unknown'}`,
    `Affected services: ${affectedServices}`,
    `Suspected unlawful or malicious act: ${yesNo(impact.suspectedMalicious)}`,
    `Possible cross-border impact: ${yesNo(impact.crossBorderImpact)}`,
  ];
}

function fullReport(stage: ReportStage, incident: IncidentDetails): string[] {
  const lines = [
    ...earlyWarning(incident),
    '',
    `Description: ${incident.description}`,
    `Severity and impact: ${describeImpact(incident.impact)}`,
  ];
  if (stage === 'FinalReport') {
    return [
      ...lines,
      `Root cause: ${incident.rootCause ?? ''}`,
      `Resolved: ${incident.resolvedAt ? formatMoment(incident.resolvedAt) : ''}`,
      'Measures taken: ',
      'Measures still in progress: ',
    ];
  }
  return [...lines, 'Indicators of compromise: ', 'Measures taken so far: '];
}

function describeImpact(impact: ImpactFacts): string {
  const users = impact.usersAffectedPercent === null ? 'unknown share' : `${impact.usersAffectedPercent}%`;
  return [
    `${users} of users affected`,
    `service unavailable for ${impact.unavailableMinutes} minutes`,
    `estimated direct loss EUR ${impact.financialLossEur}`,
    `personal data involved: ${yesNo(impact.personalDataInvolved)}`,
  ].join(', ');
}

const yesNo = (value: boolean) => (value ? 'yes' : 'no');
