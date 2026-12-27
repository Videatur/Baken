import { useMutation, useQuery } from '@tanstack/react-query';
import { type FormEvent, type ReactNode, useMemo, useState } from 'react';
import { useLocation } from 'react-router';
import { ApiClient } from '../api/client';
import type { Questionnaire, SupplierAnswer } from '../api/types';
import { ErrorMessage } from '../components/ErrorMessage';
import { Field } from '../components/Field';
import { formatDay } from '../lib/dates';
import { type QuestionnaireLink, parseQuestionnaireLink } from '../lib/questionnaireLink';

const answerOptions: SupplierAnswer[] = ['Yes', 'Partially', 'No'];

interface Submission {
  answers: Record<string, SupplierAnswer>;
  respondentName: string;
  remarks: string;
}

/** The only page without a sign-in: a supplier answers the questions with the link it received. */
export function QuestionnairePage() {
  const link = parseQuestionnaireLink(useLocation().hash);
  return (
    <main className="public">
      <div className="brand">
        <img src="/baken.svg" alt="" width="32" height="32" /> Baken
      </div>
      {link ? <LinkedQuestionnaire link={link} /> : <LinkUnusable />}
    </main>
  );
}

function LinkedQuestionnaire({ link }: { link: QuestionnaireLink }) {
  const path = `/questionnaires/${encodeURIComponent(link.tenantId)}`;
  const api = useMemo(
    () => new ApiClient(() => Promise.resolve({ 'X-Questionnaire-Token': link.token })),
    [link.token],
  );
  const questionnaire = useQuery({
    queryKey: ['questionnaire', link.tenantId, link.token],
    queryFn: () => api.find<Questionnaire>(path),
    // The supplier is typing: don't replace the questions meanwhile.
    staleTime: Infinity,
  });
  const submit = useMutation({ mutationFn: (submission: Submission) => api.post(path, submission) });

  if (submit.isSuccess)
    return <Message title="Thank you">Your answers were sent. You can close this page.</Message>;
  if (questionnaire.isPending) return <p className="muted">Loading…</p>;
  if (questionnaire.isError) return <ErrorMessage error={questionnaire.error} />;
  if (!questionnaire.data) return <LinkUnusable />;
  return (
    <QuestionnaireForm
      questionnaire={questionnaire.data}
      error={submit.error}
      isSending={submit.isPending}
      onSubmit={submit.mutate}
    />
  );
}

interface FormProps {
  questionnaire: Questionnaire;
  error: Error | null;
  isSending: boolean;
  onSubmit: (submission: Submission) => void;
}

function QuestionnaireForm({ questionnaire, error, isSending, onSubmit }: FormProps) {
  const [answers, setAnswers] = useState<Record<string, SupplierAnswer>>({});
  const [respondentName, setRespondentName] = useState('');
  const [remarks, setRemarks] = useState('');

  function submit(event: FormEvent) {
    event.preventDefault();
    onSubmit({ answers, respondentName, remarks });
  }

  return (
    <form className="card form" onSubmit={submit}>
      <h1>Security questionnaire</h1>
      <p>
        {questionnaire.askedBy} asks {questionnaire.supplierName} how it protects itself. The questionnaire is
        open until {formatDay(questionnaire.expiresAt)} and can be sent once.
      </p>
      {questionnaire.questions.map((question) => (
        <fieldset key={question.code} className="question">
          <legend>{question.text}</legend>
          <div className="choices">
            {answerOptions.map((option) => (
              <label key={option}>
                <input
                  type="radio"
                  name={question.code}
                  required
                  checked={answers[question.code] === option}
                  onChange={() => setAnswers({ ...answers, [question.code]: option })}
                />
                {option}
              </label>
            ))}
          </div>
        </fieldset>
      ))}
      <Field label="Your name">
        <input required value={respondentName} onChange={(event) => setRespondentName(event.target.value)} />
      </Field>
      <Field label="Remarks (optional)">
        <textarea rows={3} value={remarks} onChange={(event) => setRemarks(event.target.value)} />
      </Field>
      <ErrorMessage error={error} />
      <div className="buttons">
        <button className="primary" disabled={isSending}>
          Send answers
        </button>
      </div>
    </form>
  );
}

/** Deliberately vague: the page doesn't say whether a link ever existed. */
function LinkUnusable() {
  return (
    <Message title="This link can't be used">
      It may have expired or have been answered already. Ask the company that sent it for a new one.
    </Message>
  );
}

function Message({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="card">
      <h1>{title}</h1>
      <p>{children}</p>
    </section>
  );
}
