import { useCallback, useEffect, useState } from 'react';
import { api } from '../shared/apiClient';
import { ExternalProblemLink } from '../shared/ExternalProblemLink';
import { formatProblemStatus } from '../shared/types';
import type { ProblemSummary } from '../shared/types';

export function ArchivedProblemsPage() {
  const [problems, setProblems] = useState<ProblemSummary[]>([]);
  const [loading, setLoading] = useState(true);
  const [busyId, setBusyId] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);

  const loadArchived = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const items = await api.getArchivedProblems();
      setProblems(items);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load archived problems.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void loadArchived();
  }, [loadArchived]);

  async function handleRestore(problemId: number) {
    setBusyId(problemId);
    setError(null);
    try {
      await api.restoreProblem(problemId);
      await loadArchived();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to restore problem.');
    } finally {
      setBusyId(null);
    }
  }

  return (
    <section className="stack">
      <div className="section-header">
        <h1>Archived Problems</h1>
      </div>

      {error && <p className="error-text" role="alert">{error}</p>}

      {loading ? (
        <p className="meta">Loading archived problems...</p>
      ) : problems.length === 0 ? (
        <div className="card">
          <p className="meta">No archived problems.</p>
        </div>
      ) : (
        <div className="stack">
          {problems.map((problem) => (
            <article key={problem.id} className="card stack-sm">
              <div className="card-header">
                <div>
                  <h3>{problem.name}</h3>
                  <p className="meta">
                    <span>{problem.source}</span>
                    <span> · </span>
                    <span>Status: {formatProblemStatus(problem.status)}</span>
                    <span> · </span>
                    <span>Next review: {problem.nextReviewDate}</span>
                  </p>
                </div>
                <ExternalProblemLink url={problem.url} />
              </div>

              <div className="row-actions">
                <button
                  type="button"
                  className="btn primary btn-sm"
                  disabled={busyId === problem.id}
                  onClick={() => void handleRestore(problem.id)}
                >
                  {busyId === problem.id ? 'Restoring...' : 'Restore'}
                </button>
              </div>
            </article>
          ))}
        </div>
      )}
    </section>
  );
}
