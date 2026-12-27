import { useQuery } from '@tanstack/react-query';
import { type FormEvent, useState } from 'react';
import type { Language, OrganisationProfile } from '../api/types';
import { useApi, useChange } from '../api/useApi';
import { useSession } from '../auth/SessionContext';
import { can } from '../auth/session';
import { ErrorMessage } from '../components/ErrorMessage';
import { Checkbox, Field, Select } from '../components/Field';
import { Loaded } from '../components/Loaded';
import { PageHeader } from '../components/PageHeader';
import { entityCategoryLabels } from '../lib/labels';

const languageLabels: Record<Language, string> = {
  Dutch: 'Nederlands',
  French: 'Français',
  English: 'English',
};

const emptyProfile: OrganisationProfile = {
  name: '',
  enterpriseNumber: '',
  category: 'Important',
  isTrustServiceProvider: false,
  annualTurnoverEur: 0,
  securityContactEmail: '',
  language: 'Dutch',
};

/** The company profile. It decides the deadlines, the financial threshold and who gets the reminders. */
export function SettingsPage() {
  const api = useApi();
  const profile = useQuery({
    queryKey: ['organisation'],
    queryFn: () => api.find<OrganisationProfile>('/organisation'),
  });

  return (
    <>
      <PageHeader
        title="Company profile"
        intro="These facts decide which deadlines and thresholds apply to you."
      />
      <Loaded query={profile}>{(data) => <ProfileForm initial={data ?? emptyProfile} />}</Loaded>
    </>
  );
}

function ProfileForm({ initial }: { initial: OrganisationProfile }) {
  const editable = can.manageCompliance(useSession());
  const [profile, setProfile] = useState(initial);
  const save = useChange((api, input: OrganisationProfile) => api.put('/organisation', input));

  const change = (part: Partial<OrganisationProfile>) => setProfile({ ...profile, ...part });

  function submit(event: FormEvent) {
    event.preventDefault();
    save.mutate(profile);
  }

  return (
    <form className="card form" onSubmit={submit}>
      <fieldset disabled={!editable}>
        <div className="columns">
          <Field label="Company name">
            <input required value={profile.name} onChange={(event) => change({ name: event.target.value })} />
          </Field>
          <Field label="Enterprise number" hint="As in the CBE, for example 0123.456.749">
            <input
              required
              value={profile.enterpriseNumber}
              onChange={(event) => change({ enterpriseNumber: event.target.value })}
            />
          </Field>
          <Field label="NIS2 category">
            <Select
              value={profile.category}
              options={entityCategoryLabels}
              onChange={(category) => change({ category })}
            />
          </Field>
          <Field
            label="Annual turnover (EUR)"
            hint="The financial threshold is 5% of this, at most EUR 250,000"
          >
            <input
              type="number"
              min={0}
              required
              value={profile.annualTurnoverEur}
              onChange={(event) => change({ annualTurnoverEur: event.target.valueAsNumber || 0 })}
            />
          </Field>
          <Field label="Security contact" hint="Receives the deadline reminders">
            <input
              type="email"
              required
              value={profile.securityContactEmail}
              onChange={(event) => change({ securityContactEmail: event.target.value })}
            />
          </Field>
          <Field label="Language of the reminders">
            <Select
              value={profile.language}
              options={languageLabels}
              onChange={(language) => change({ language })}
            />
          </Field>
        </div>
        <Checkbox
          label="We are a trust service provider (the incident notification is then due within 24 hours)"
          checked={profile.isTrustServiceProvider}
          onChange={(isTrustServiceProvider) => change({ isTrustServiceProvider })}
        />
      </fieldset>
      <ErrorMessage error={save.error} />
      {editable && (
        <div className="buttons">
          <button className="primary" disabled={save.isPending}>
            Save
          </button>
          {save.isSuccess && <span role="status">Saved.</span>}
        </div>
      )}
    </form>
  );
}
