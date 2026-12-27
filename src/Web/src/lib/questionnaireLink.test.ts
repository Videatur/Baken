import { expect, it } from 'vitest';
import { parseQuestionnaireLink } from './questionnaireLink';

it('reads the tenant and the token', () => {
  expect(parseQuestionnaireLink('#tenant-1/secret')).toEqual({ tenantId: 'tenant-1', token: 'secret' });
});

it.each(['', '#', '#tenant-1', '#tenant-1/', '#/secret'])('refuses the incomplete link "%s"', (hash) => {
  expect(parseQuestionnaireLink(hash)).toBeNull();
});
