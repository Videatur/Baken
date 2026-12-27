import { useEffect, useState } from 'react';
import { formatDuration } from '../lib/dates';

const refreshInterval = 30_000;

/** Time left until a legal deadline, or how long ago it passed. */
export function Countdown({ dueAt }: { dueAt: string }) {
  const now = useNow();
  const left = new Date(dueAt).getTime() - now;
  return left >= 0 ? (
    <span>{formatDuration(left)} left</span>
  ) : (
    <span className="text-bad">{formatDuration(-left)} overdue</span>
  );
}

function useNow() {
  const [now, setNow] = useState(() => Date.now());
  useEffect(() => {
    const timer = setInterval(() => setNow(Date.now()), refreshInterval);
    return () => clearInterval(timer);
  }, []);
  return now;
}
