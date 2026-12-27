/** Shows an audited change as text: the new value, or "old → new" when there was a value before. */
export function describeChange(change: { Old?: unknown; New?: unknown }): string {
  if (change.Old === undefined || change.Old === null) return asText(change.New);
  return `${asText(change.Old)} → ${asText(change.New)}`;
}

function asText(value: unknown): string {
  if (value === undefined || value === null || value === '') return '(empty)';
  return typeof value === 'object' ? JSON.stringify(value) : String(value as string | number | boolean);
}
