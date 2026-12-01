import { useCallback, useEffect, useState } from 'react';
import { api } from '../shared/apiClient';
import { ExternalProblemLink } from '../shared/ExternalProblemLink';
import { formatProblemStatus } from '../shared/types';
import type { ProblemSummary } from '../shared/types';
import { ProblemForm } from './ProblemForm';

interface ProblemsPageProps {
  onStartEarlyReview: (problem: ProblemSummary) => void;
}

export function ProblemsPage({ onStartEarlyReview }: ProblemsPageProps) {
  const [problems, setProblems] = useState<ProblemSummary[]>([]);
  const [loading, setLoading] = useState(true);
  const [busyId, setBusyId] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [showAddForm, setShowAddForm] = useState(false);
  const [editing, setEditing] = useState<ProblemSummary | null>(null);

  const loadProblems = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const items = await api.getActiveProblems();
      setProblems(items);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load problems.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void loadProblems();
  }, [loadProblems]);

  async function handleArchive(problem: ProblemSummary) {
    if (!window.confirm(`Archive "${problem.name}"? You can restore it later from Archived Problems.`)) {
      return;
    }

    setBusyId(problem.id);
    setError(null);
    try {
      await api.archiveProblem(problem.id);
      await loadProblems();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to archive problem.');
    } finally {
      setBusyId(null);
    }
  }

  async function handleUndo(problemId: number) {
    setBusyId(problemId);
    setError(null);
    try {
      await api.undoLastReview(problemId);
      await loadProblems();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to undo review.');
    } finally {
      setBusyId(null);
    }
  }

  return (
    <section className="stack">
      <div className="section-header">
        <h1>Problems</h1>
        {!showAddForm && !editing && (
          <button type="button" className="btn primary" onClick={() => setShowAddForm(true)}>
            + Add Problem
          </button>
        )}
      </div>

      {showAddForm && (
        <ProblemForm
          onSaved={() => {
            setShowAddForm(false);
            void loadProblems();
          }}
          onCancel={() => setShowAddForm(false)}
        />
      )}

      {editing && (
        <ProblemForm
          key={editing.id}
          existing={editing}
          onSaved={() => {
            setEditing(null);
            void loadProblems();
          }}
          onCancel={() => setEditing(null)}
        />
      )}

      {error && <p className="error-text" role="alert">{error}</p>}

      {loading ? (
        <p className="meta">Loading problems...</p>
      ) : problems.length === 0 ? (
        <div className="card">
          <p className="meta">No active problems yet. Add one to start your review schedule.</p>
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
                  onClick={() => onStartEarlyReview(problem)}
                >
                  Review Now
                </button>
                <button
                  type="button"
                  className="btn btn-sm"
                  disabled={busyId === problem.id}
                  onClick={() => {
                    setShowAddForm(false);
                    setEditing(problem);
                  }}
                >
                  Edit
                </button>
                {problem.canUndo && (
                  <button
                    type="button"
                    className="btn btn-sm"
                    disabled={busyId === problem.id}
                    onClick={() => void handleUndo(problem.id)}
                  >
                    Undo Last Review
                  </button>
                )}
                <button
                  type="button"
                  className="btn btn-sm danger"
                  disabled={busyId === problem.id}
                  onClick={() => void handleArchive(problem)}
                >
                  Archive
                </button>
              </div>
            </article>
          ))}
        </div>
      )}
    </section>
  );
}
