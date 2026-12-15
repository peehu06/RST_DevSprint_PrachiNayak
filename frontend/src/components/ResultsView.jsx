import { useEffect, useState } from 'react'
import { apiRequest, formatDate } from '../lib/api.js'
import { Button, EmptyState, Loading, Notice, Panel } from './ui.jsx'

export default function ResultsView({ token, role }) {
  const [results, setResults] = useState([])
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(true)
  const [publishingId, setPublishingId] = useState(null)

  useEffect(() => {
    const controller = new AbortController()
    apiRequest('/results', { token, signal: controller.signal })
      .then(setResults)
      .catch((exception) => { if (exception.name !== 'AbortError') setError(exception.message) })
      .finally(() => setLoading(false))
    return () => controller.abort()
  }, [token])

  async function publish(resultId) {
    setPublishingId(resultId)
    setError('')
    try {
      const published = await apiRequest(`/results/${resultId}/publish`, { token, method: 'POST' })
      setResults((current) => current.map((result) => result.id === resultId ? published : result))
    } catch (exception) {
      setError(exception.message)
    } finally {
      setPublishingId(null)
    }
  }

  if (loading) return <Loading label="Loading examination results…" />

  return (
    <Panel title={role === 'Student' ? 'My results' : 'Examination results'} description={role === 'Student' ? 'Only results released by examination staff are shown.' : 'Review calculated results and publish them when ready.'}>
      {error && <div className="mb-4"><Notice>{error}</Notice></div>}
      {results.length === 0 ? <EmptyState>{role === 'Student' ? 'No published results are available yet.' : 'No examination results have been calculated yet.'}</EmptyState> : (
        <div className="overflow-x-auto">
          <table className="data-table">
            <thead><tr><th>Examination</th>{role !== 'Student' && <th>Student</th>}<th>Score</th><th>Correct / incorrect / blank</th><th>Outcome</th><th>Submitted</th>{role !== 'Student' && <th>Release</th>}</tr></thead>
            <tbody>{results.map((result) => <tr key={result.id}>
              <td className="font-semibold">{result.examTitle}<span className="block text-xs font-normal text-slate-500">Attempt #{result.examAttemptId}</span></td>
              {role !== 'Student' && <td>{result.studentFullName}</td>}
              <td>{result.obtainedMarks} / {result.totalMarks}<span className="block text-xs text-slate-500">{result.percentage}%</span></td>
              <td>{result.correctAnswers} / {result.incorrectAnswers} / {result.unansweredQuestions}</td>
              <td><span className={result.isPassed ? 'font-semibold text-emerald-700' : 'font-semibold text-rose-700'}>{result.isPassed ? 'Passed' : 'Not passed'}</span></td>
              <td>{formatDate(result.submittedAtUtc)}<span className="block text-xs text-slate-500">{result.submissionMode}</span></td>
              {role !== 'Student' && <td>{result.isPublished ? <span className="font-semibold text-emerald-700">Published</span> : <Button disabled={publishingId === result.id} onClick={() => publish(result.id)}>{publishingId === result.id ? 'Publishing…' : 'Publish result'}</Button>}</td>}
            </tr>)}</tbody>
          </table>
        </div>
      )}
    </Panel>
  )
}
