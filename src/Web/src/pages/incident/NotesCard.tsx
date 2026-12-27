import { type FormEvent, useState } from 'react';
import type { IncidentDetails } from '../../api/types';
import { useChange } from '../../api/useApi';
import { ErrorMessage } from '../../components/ErrorMessage';
import { formatMoment } from '../../lib/dates';

/** The logbook of the incident: who did or saw what, and when. */
export function NotesCard({ incident, editable }: { incident: IncidentDetails; editable: boolean }) {
  const [message, setMessage] = useState('');
  const add = useChange((api, text: string) =>
    api.post(`/incidents/${incident.summary.id}/notes`, { message: text }),
  );

  function submit(event: FormEvent) {
    event.preventDefault();
    add.mutate(message, { onSuccess: () => setMessage('') });
  }

  return (
    <section className="card">
      <h2>Logbook</h2>
      {incident.notes.length === 0 && <p className="muted">No notes yet.</p>}
      <ol className="plain">
        {incident.notes.map((note) => (
          <li key={`${note.writtenAt}-${note.message}`} className="note">
            <div className="muted">
              {formatMoment(note.writtenAt)}, {note.author}
            </div>
            <div className="prose">{note.message}</div>
          </li>
        ))}
      </ol>
      {editable && (
        <form className="form" onSubmit={submit}>
          <textarea
            required
            rows={2}
            aria-label="New note"
            placeholder="What did you see or do?"
            value={message}
            onChange={(event) => setMessage(event.target.value)}
          />
          <ErrorMessage error={add.error} />
          <div className="buttons">
            <button disabled={add.isPending}>Add note</button>
          </div>
        </form>
      )}
    </section>
  );
}
