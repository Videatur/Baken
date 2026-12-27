import { describe, expect, it } from 'vitest';
import { formatDuration, formatMoment, fromInputValue, toInputValue } from './dates';

const minute = 60_000;
const hour = 60 * minute;

describe('formatDuration', () => {
  it.each([
    [0, '0 min'],
    [59 * minute, '59 min'],
    [3 * hour + 20 * minute, '3 h 20 min'],
    [24 * hour, '1 day 0 h'],
    [52 * hour, '2 days 4 h'],
  ])('shows %i ms as %s', (duration, expected) => {
    expect(formatDuration(duration)).toBe(expected);
  });
});

describe('moments', () => {
  it('are shown in Belgian time', () => {
    expect(formatMoment('2026-07-01T10:00:00Z')).toBe('1 Jul 2026, 12:00');
  });

  it('survive a round trip through an input field', () => {
    expect(fromInputValue(toInputValue(new Date('2026-01-15T08:30:00Z')))).toBe('2026-01-15T08:30:00.000Z');
  });
});
