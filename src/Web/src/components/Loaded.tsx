import type { UseQueryResult } from '@tanstack/react-query';
import type { ReactNode } from 'react';
import { ErrorMessage } from './ErrorMessage';

/** Shows the data of a query once it is there, and until then that it is loading or what went wrong. */
export function Loaded<T>({
  query,
  children,
}: {
  query: UseQueryResult<T>;
  children: (data: T) => ReactNode;
}) {
  if (query.data !== undefined) return <>{children(query.data)}</>;
  return query.isError ? <ErrorMessage error={query.error} /> : <p className="muted">Loading…</p>;
}
