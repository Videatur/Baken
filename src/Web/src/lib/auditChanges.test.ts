import { expect, it } from 'vitest';
import { describeChange } from './auditChanges';

it.each([
  [{ New: 'Open' }, 'Open'],
  [{ Old: 'Open', New: 'Done' }, 'Open → Done'],
  [{ Old: false, New: true }, 'false → true'],
  [{ Old: 'An', New: null }, 'An → (empty)'],
  [{ New: { amount: 5 } }, '{"amount":5}'],
])('describes %j as "%s"', (change, expected) => {
  expect(describeChange(change)).toBe(expected);
});
