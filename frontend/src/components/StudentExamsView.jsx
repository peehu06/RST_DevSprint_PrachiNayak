import { useEffect, useState } from 'react'
import { apiRequest, formatDate } from '../lib/api.js'
import { Button, EmptyState, Notice, Panel } from './ui.jsx'

export default function StudentExamsView({ token, onOpenAttempt }) {
  const [exams, setExams] = useState([])
  const [error, setError] = useState('')
  const [busyId, setBusyId] = useState(null)

  useEffect(() => {
    const controller = new AbortController()
    apiRequest('/student/exams', { token, signal: controller.signal })
      .then(setExams)
      .catch((exception) => { if (exception.name !== 'AbortError') setError(exception.message) })
    return () => controller.abort()
  }, [token])

  async function start(examId) {
    setBusyId(examId); setError('')
    try {
      const response = await apiRequest(`/exams/${examId}/attempts/start`, { token, method: 'POST' })
      onOpenAttempt(response)
    } catch (exception) { setError(exception.message) } finally { setBusyId(null) }
  }

  return (
    <Panel title="My examinations" description="Only published exams assigned to your active account are listed.">
      {error && <div className="mb-4"><Notice>{error}</Notice></div>}
      {exams.length === 0 ? <EmptyState>No published examinations are assigned to you.</EmptyState> : (
        <div className="space-y-3">{exams.map((exam) => {
          const canStart = !exam.attemptId
          const canResume = exam.attemptStatus === 'Active'
          return <article className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-slate-200 p-4" key={exam.examId}>
            <div><h3 className="font-bold">{exam.title}</h3><p className="text-sm text-slate-500">{exam.subjectName} · {exam.questionCount} questions · {exam.totalMarks} marks</p>
              <p className="mt-1 text-xs text-slate-500">{formatDate(exam.startsAtUtc)} — {formatDate(exam.endsAtUtc)}{exam.durationMinutes ? ` · ${exam.durationMinutes} minute timer` : ''}</p>
              {exam.attemptStatus && <p className="mt-1 text-xs font-semibold text-indigo-700">Attempt status: {exam.attemptStatus}</p>}
            </div>
            {(canStart || canResume) && <Button disabled={busyId === exam.examId} onClick={() => start(exam.examId)}>{busyId === exam.examId ? 'Opening…' : canResume ? 'Resume attempt' : 'Start exam'}</Button>}
          </article>
        })}</div>
      )}
    </Panel>
  )
}
