import { ExternalProblemLink } from '../shared/ExternalProblemLink';
import { ReviewResult, SNOOZE_OPTIONS, formatProblemStatus } from '../shared/types';
import type { ProblemSummary } from '../shared/types';

interface ReviewActionCardProps {
  problem: ProblemSummary;
  allowSnooze: boolean;
  busy: boolean;
  onSubmitResult: (problemId: number, result: ReviewResult) => void;
  onSnooze?: (problemId: number, days: number) => void;
}

export function ReviewActionCard({
  problem,
  allowSnooze,
  busy,
  onSubmitResult,
  onSnooze,
}: ReviewActionCardProps) {
  return (
    <article className="card stack-sm">
      <div className="card-header">
        <div>
          <h3>{problem.name}</h3>
          <p className="meta">
            <span>{problem.source}</span>
            <span> · </span>
            <span>Status: {formatProblemStatus(problem.status)}</span>
            <span> · </span>
            <span>Due: {problem.nextReviewDate}</span>
          </p>
        </div>
        <ExternalProblemLink url={problem.url} />
      </div>

      <div className="row-actions">
        <button
          type="button"
          className="btn success"
          disabled={busy}
          onClick={() => onSubmitResult(problem.id, ReviewResult.SolvedIndependently)}
        >
          Solved independently
        </button>
        <button
          type="button"
          className="btn warning"
          disabled={busy}
          onClick={() => onSubmitResult(problem.id, ReviewResult.SolvedWithHelp)}
        >
          Solved with help
        </button>
        <button
          type="button"
          className="btn danger"
          disabled={busy}
          onClick={() => onSubmitResult(problem.id, ReviewResult.CouldntSolve)}
        >
          Couldn&apos;t solve
        </button>
      </div>

      {allowSnooze && onSnooze && (
        <div className="row-actions snooze-row">
          <span className="meta">Snooze:</span>
          {SNOOZE_OPTIONS.map((days) => (
            <button
              key={days}
              type="button"
              className="btn btn-sm"
              disabled={busy}
              onClick={() => onSnooze(problem.id, days)}
            >
              +{days} days
            </button>
          ))}
        </div>
      )}
    </article>
  );
}
