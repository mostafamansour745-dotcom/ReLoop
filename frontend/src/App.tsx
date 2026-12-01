import { useState } from 'react'
import { useAuth } from './auth/AuthContext'
import { AuthPage } from './auth/AuthPage'
import { ProblemsPage } from './problems/ProblemsPage'
import { ArchivedProblemsPage } from './problems/ArchivedProblemsPage'
import { ReviewPage } from './review/ReviewPage'
import type { ProblemSummary } from './shared/types'

type Tab = 'problems' | 'review' | 'archived'

export default function App() {
  const { isAuthenticated, logout } = useAuth()
  const [activeTab, setActiveTab] = useState<Tab>('problems')
  const [earlyReviewProblem, setEarlyReviewProblem] = useState<ProblemSummary | null>(null)

  if (!isAuthenticated) {
    return <AuthPage />
  }

  function handleStartEarlyReview(problem: ProblemSummary) {
    setEarlyReviewProblem(problem)
    setActiveTab('review')
  }

  function handleClearEarlyReview() {
    setEarlyReviewProblem(null)
  }

  return (
    <div className="app-layout">
      <header className="app-header">
        <span className="app-title">ReLoop</span>
        <nav className="app-nav">
          <button
            className={`btn btn-link nav-link${activeTab === 'problems' ? ' active' : ''}`}
            onClick={() => setActiveTab('problems')}
          >
            Problems
          </button>
          <button
            className={`btn btn-link nav-link${activeTab === 'review' ? ' active' : ''}`}
            onClick={() => {
              setEarlyReviewProblem(null)
              setActiveTab('review')
            }}
          >
            Review Queue
          </button>
          <button
            className={`btn btn-link nav-link${activeTab === 'archived' ? ' active' : ''}`}
            onClick={() => setActiveTab('archived')}
          >
            Archived
          </button>
        </nav>
        <button className="btn btn-sm" onClick={logout}>
          Logout
        </button>
      </header>

      <main className="app-main">
        {activeTab === 'problems' && (
          <ProblemsPage onStartEarlyReview={handleStartEarlyReview} />
        )}
        {activeTab === 'review' && (
          <ReviewPage
            earlyReviewProblem={earlyReviewProblem}
            onClearEarlyReview={handleClearEarlyReview}
          />
        )}
        {activeTab === 'archived' && <ArchivedProblemsPage />}
      </main>
    </div>
  )
}
