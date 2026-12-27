import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useMemo } from 'react';
import { useSession } from '../auth/SessionContext';
import { ApiClient } from './client';

/** The API client, signed in as the current user. */
export function useApi(): ApiClient {
  const session = useSession();
  return useMemo(() => new ApiClient(() => session.authHeaders()), [session]);
}

/**
 * A change on the server. Afterwards everything on the screen is loaded again: one change often shows up
 * in several places (an incident, the list, the dashboard, the audit trail) and the answers are small.
 */
export function useChange<TInput = void, TResult = unknown>(
  change: (api: ApiClient, input: TInput) => Promise<TResult>,
) {
  const api = useApi();
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (input: TInput) => change(api, input),
    onSuccess: () => queryClient.invalidateQueries(),
  });
}
