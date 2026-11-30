import { useState } from 'react';
import type { FormEvent } from 'react';
import { api } from '../shared/apiClient';
import { FIELD_LIMITS, getLocalDateString, isValidHttpUrl } from '../shared/types';
import type { ProblemSummary } from '../shared/types';

interface ProblemFormProps {
  existing?: ProblemSummary;
  onSaved: () => void;
  onCancel: () => void;
}

export function ProblemForm({ existing, onSaved, onCancel }: ProblemFormProps) {
  const [name, setName] = useState(existing?.name ?? '');
  const [source, setSource] = useState(existing?.source ?? '');
  const [url, setUrl] = useState(existing?.url ?? '');
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    setError(null);

    const trimmedName = name.trim();
    const trimmedSource = source.trim();
    const trimmedUrl = url.trim();

    if (!trimmedName) {
      setError('Problem name is required.');
      return;
    }
    if (trimmedName.length > FIELD_LIMITS.nameMax) {
      setError(`Problem name must not exceed ${FIELD_LIMITS.nameMax} characters.`);
      return;
    }
    if (!trimmedSource) {
      setError('Source is required.');
      return;
    }
    if (trimmedSource.length > FIELD_LIMITS.sourceMax) {
      setError(`Source must not exceed ${FIELD_LIMITS.sourceMax} characters.`);
      return;
    }
    if (trimmedUrl.length > FIELD_LIMITS.urlMax) {
      setError(`URL must not exceed ${FIELD_LIMITS.urlMax} characters.`);
      return;
    }
    if (trimmedUrl && !isValidHttpUrl(trimmedUrl)) {
      setError('URL must start with http:// or https://.');
      return;
    }

    setSubmitting(true);
    try {
      const normalizedUrl = trimmedUrl || null;
      if (existing) {
        await api.updateProblem(existing.id, {
          name: trimmedName,
          source: trimmedSource,
          url: normalizedUrl,
        });
      } else {
        await api.createProblem({
          name: trimmedName,
          source: trimmedSource,
          url: normalizedUrl,
          localDate: getLocalDateString(),
        });
      }
      onSaved();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save problem.');
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <form onSubmit={handleSubmit} className="card stack">
      <h2>{existing ? 'Edit Problem' : 'Add Problem'}</h2>

      <label className="field">
        <span>Name *</span>
        <input
          type="text"
          value={name}
          onChange={(e) => setName(e.target.value)}
          maxLength={FIELD_LIMITS.nameMax}
          placeholder="e.g., Two Sum"
          required
        />
      </label>

      <label className="field">
        <span>Source *</span>
        <input
          type="text"
          value={source}
          onChange={(e) => setSource(e.target.value)}
          maxLength={FIELD_LIMITS.sourceMax}
          placeholder="e.g., LeetCode, Codeforces"
          required
        />
      </label>

      <label className="field">
        <span>URL (optional)</span>
        <input
          type="url"
          value={url}
          onChange={(e) => setUrl(e.target.value)}
          maxLength={FIELD_LIMITS.urlMax}
          placeholder="https://leetcode.com/problems/..."
        />
      </label>

      {error && <p className="error-text" role="alert">{error}</p>}

      <div className="row-actions">
        <button type="submit" className="btn primary" disabled={submitting}>
          {submitting ? 'Saving...' : existing ? 'Save Changes' : 'Add Problem'}
        </button>
        <button type="button" className="btn" onClick={onCancel} disabled={submitting}>
          Cancel
        </button>
      </div>
    </form>
  );
}
