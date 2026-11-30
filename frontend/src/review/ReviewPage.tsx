import { useCallback, useEffect, useState } from 'react';
import { api } from '../shared/apiClient';
import { getLocalDateString } from '../shared/types';
import type { ProblemSummary, ReviewResult } from '../shared/types';
import { ReviewActionCard } from './ReviewActionCard';

interface ReviewPageProps {
  earlyReviewProblem: ProblemSummary | null;
  onClearEarlyReview: () => void;
}

export function ReviewPage({ earlyReviewProblem, onClearEarlyReview }: ReviewPageProps) {
  const [queue, setQueue] = useState<ProblemSummary[]>([]);
  const [loading, setLoading] = useState(true);
  const [busyId, setBusyId] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [lastUpdated, setLastUpdated] = useState<ProblemSummary | null>(null);

  const loadQueue = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const items = await api.getReviewQueue(getLocalDateString());
      setQueue(items);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load review queue.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    if (!earlyReviewProblem) {
      void loadQueue();
    } else {
      setLoading(false);
    }
  }, [earlyReviewProblem, loadQueue]);

  async function handleSubmitResult(problemId: number, result: ReviewResult) {
    setBusyId(problemId);
    setError(null);
    try {
      const updated = await api.submitReview(problemId, result, getLocalDateString());
      setLastUpdated(updated);
      if (earlyReviewProblem?.id === problemId) {
        onClearEarlyReview();
      } else {
        await loadQueue();
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to submit review.');
    } finally {
      setBusyId(null);
    }
  }

  async function handleSnooze(problemId: number, days: number) {
    setBusyId(problemId);
    setError(null);
    try {
      await api.snoozeProblem(problemId, days, getLocalDateString());
      setLastUpdated(null);
      await loadQueue();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to snooze problem.');
    } finally {
      setBusyId(null);
    }
  }

  async function handleUndo(problemId: number) {
    setBusyId(problemId);
    setError(null);
    try {
      await api.undoLastReview(problemId);
      setLastUpdated(null);
      await loadQueue();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to undo review.');
    } finally {
      setBusyId(null);
    }
  }

  const today = getLocalDateString();

  return (
    <section className="stack">
      <div className="section-header">
        <h1>{earlyReviewProblem ? 'Early Review' : 'Review Queue'}</h1>
        {earlyReviewProblem && (
          <button type="button" className="btn" onClick={onClearEarlyReview}>
            Back to Due Queue
          </button>
        )}
      </div>

      {lastUpdated && (
        <div className="banner success-banner">
          <span>
            Saved review for <strong>{lastUpdated.name}</strong>. Next review:{' '}
            <strong>{lastUpdated.nextReviewDate}</strong>
          </span>
          {lastUpdated.canUndo && (
            <button
              type="button"
              className="btn btn-sm"
              disabled={busyId === lastUpdated.id}
              onClick={() => void handleUndo(lastUpdated.id)}
            >
              Undo Last Review
            </button>
          )}
        </div>
      )}

      {error && <p className="error-text" role="alert">{error}</p>}

      {earlyReviewProblem ? (
        <ReviewActionCard
          problem={earlyReviewProblem}
          allowSnooze={earlyReviewProblem.nextReviewDate <= today}
          busy={busyId === earlyReviewProblem.id}
          onSubmitResult={(id, res) => void handleSubmitResult(id, res)}
          onSnooze={(id, days) => void handleSnooze(id, days)}
        />
      ) : loading ? (
        <p className="meta">Loading due problems...</p>
      ) : queue.length === 0 ? (
        <div className="card">
          <p className="meta">No problems are due for review today.</p>
        </div>
      ) : (
        <div className="stack">
          {queue.map((problem) => (
            <ReviewActionCard
              key={problem.id}
              problem={problem}
              allowSnooze={true}
              busy={busyId === problem.id}
              onSubmitResult={(id, res) => void handleSubmitResult(id, res)}
              onSnooze={(id, days) => void handleSnooze(id, days)}
            />
          ))}
        </div>
      )}
    </section>
  );
}
