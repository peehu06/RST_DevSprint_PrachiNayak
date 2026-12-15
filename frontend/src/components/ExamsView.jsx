import { useEffect, useRef, useState } from 'react'
import { apiRequest, formatDate, localDateTimeToUtc } from '../lib/api.js'
import { Button, EmptyState, Notice, Panel } from './ui.jsx'

function localInput(offsetHours) {
  const date = new Date(Date.now() + offsetHours * 60 * 60 * 1000)
  const local = new Date(date.getTime() - date.getTimezoneOffset() * 60 * 1000)
  return local.toISOString().slice(0, 16)
}

const webcamActivityLabels = {
  WebcamFacePresent: 'Webcam · One face detected',
  WebcamNoFace: 'Webcam · No face detected',
  WebcamMultipleFaces: 'Webcam · Multiple faces detected',
  WebcamDisconnected: 'Webcam · Camera disconnected (browser reported)',
}

const blankExam = {
  title: '', description: '', instructions: '', subjectId: '', questionIds: '', passingMarks: '0',
  startsAtUtc: localInput(1), endsAtUtc: localInput(2), durationMinutes: '',
}

export default function ExamsView({ token }) {
  const [subjects, setSubjects] = useState([])
  const [questions, setQuestions] = useState([])
  const [exams, setExams] = useState([])
  const [form, setForm] = useState(blankExam)
  const [assignmentInputs, setAssignmentInputs] = useState({})
  const [activity, setActivity] = useState(null)
  const activityRequest = useRef(null)
  useEffect(() => () => activityRequest.current?.abort(), [])
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  async function load() {
    try {
      const [subjectData, questionData, examData] = await Promise.all([
        apiRequest('/subjects', { token }),
        apiRequest('/questions', { token }),
        apiRequest('/exams', { token }),
      ])
      setSubjects(subjectData)
      setQuestions(questionData)
      setExams(examData)
      setForm((current) => ({ ...current, subjectId: current.subjectId || String(subjectData[0]?.id || '') }))
    } catch (exception) { setError(exception.message) }
  }

  useEffect(() => {
    const controller = new AbortController()
    Promise.all([
      apiRequest('/subjects', { token, signal: controller.signal }),
      apiRequest('/questions', { token, signal: controller.signal }),
      apiRequest('/exams', { token, signal: controller.signal }),
    ]).then(([subjectData, questionData, examData]) => {
      setSubjects(subjectData)
      setQuestions(questionData)
      setExams(examData)
      setForm((current) => ({ ...current, subjectId: current.subjectId || String(subjectData[0]?.id || '') }))
    }).catch((exception) => { if (exception.name !== 'AbortError') setError(exception.message) })
    return () => controller.abort()
  }, [token])

  async function createExam(event) {
    event.preventDefault(); setBusy(true); setError('')
    const questionIds = form.questionIds.split(',').map((value) => Number(value.trim())).filter((value) => Number.isInteger(value) && value > 0)
    if (!form.subjectId || questionIds.length === 0 || new Set(questionIds).size !== questionIds.length) {
      setError('Choose a subject and enter unique positive question IDs separated by commas.')
      setBusy(false)
      return
    }
    try {
      await apiRequest('/exams', {
        token,
        method: 'POST',
        body: {
          title: form.title,
          description: form.description,
          instructions: form.instructions,
          subjectId: Number(form.subjectId),
          questionIds,
          passingMarks: Number(form.passingMarks),
          startsAtUtc: localDateTimeToUtc(form.startsAtUtc),
          endsAtUtc: localDateTimeToUtc(form.endsAtUtc),
          durationMinutes: form.durationMinutes ? Number(form.durationMinutes) : null,
        },
      })
      setForm({ ...blankExam, subjectId: form.subjectId })
      await load()
    } catch (exception) { setError(exception.message) } finally { setBusy(false) }
  }

  async function saveAssignments(examId) {
    setError('')
    const studentIds = (assignmentInputs[examId] || '').split(',').map((value) => Number(value.trim())).filter((value) => Number.isInteger(value) && value > 0)
    if (new Set(studentIds).size !== studentIds.length) { setError('Student IDs must be unique.'); return }
    try {
      await apiRequest(`/exams/${examId}/assignments`, { token, method: 'PUT', body: { studentIds } })
      await load()
    } catch (exception) { setError(exception.message) }
  }

  async function setPublished(exam) {
    setError('')
    try {
      await apiRequest(`/exams/${exam.id}/${exam.isPublished ? 'unpublish' : 'publish'}`, { token, method: 'POST' })
      await load()
    } catch (exception) { setError(exception.message) }
  }

  async function viewActivity(exam) {
    activityRequest.current?.abort()
    const controller = new AbortController()
    activityRequest.current = controller
    setActivity({ exam, rows: null })
    setError('')
    try {
      const rows = await apiRequest(`/exams/${exam.id}/activity`, { token, signal: controller.signal })
      if (!controller.signal.aborted) setActivity({ exam, rows })
    } catch (exception) {
      if (!controller.signal.aborted) { setError(exception.message); setActivity(null) }
    }
  }

  const questionsForSubject = questions.filter((question) => question.subjectId === Number(form.subjectId) && !question.isArchived)

  return (
    <div className="space-y-5">
      {error && <Notice>{error}</Notice>}
      <Panel title="Create examination" description="Total marks are calculated from the selected questions by the API.">
        <form className="grid gap-3 md:grid-cols-2" onSubmit={createExam}>
          <label className="field-label">Title<input className="form-input" required minLength={3} maxLength={160} value={form.title} onChange={(event) => setForm({ ...form, title: event.target.value })} /></label>
          <label className="field-label">Subject<select className="form-input" required value={form.subjectId} onChange={(event) => setForm({ ...form, subjectId: event.target.value })}><option value="">Choose a subject</option>{subjects.map((subject) => <option value={subject.id} key={subject.id}>{subject.name}</option>)}</select></label>
          <label className="field-label">Description<input className="form-input" maxLength={3000} value={form.description} onChange={(event) => setForm({ ...form, description: event.target.value })} /></label>
          <label className="field-label">Instructions<input className="form-input" maxLength={3000} value={form.instructions} onChange={(event) => setForm({ ...form, instructions: event.target.value })} /></label>
          <label className="field-label">Question IDs (comma separated)<input className="form-input" required placeholder={questionsForSubject.map((question) => question.id).slice(0, 4).join(', ')} value={form.questionIds} onChange={(event) => setForm({ ...form, questionIds: event.target.value })} /><span className="mt-1 text-xs font-normal text-slate-500">Available IDs: {questionsForSubject.map((question) => question.id).join(', ') || 'none for this subject'}</span></label>
          <label className="field-label">Passing marks<input className="form-input" type="number" min="0" step="0.01" required value={form.passingMarks} onChange={(event) => setForm({ ...form, passingMarks: event.target.value })} /></label>
          <label className="field-label">Starts at<input className="form-input" type="datetime-local" required value={form.startsAtUtc} onChange={(event) => setForm({ ...form, startsAtUtc: event.target.value })} /></label>
          <label className="field-label">Ends at<input className="form-input" type="datetime-local" required value={form.endsAtUtc} onChange={(event) => setForm({ ...form, endsAtUtc: event.target.value })} /></label>
          <label className="field-label">Individual duration in minutes (optional)<input className="form-input" type="number" min="1" step="1" value={form.durationMinutes} onChange={(event) => setForm({ ...form, durationMinutes: event.target.value })} /></label>
          <div className="flex items-end"><Button disabled={busy || questionsForSubject.length === 0}>{busy ? 'Creating…' : 'Create draft'}</Button></div>
        </form>
      </Panel>

      <Panel title="Examinations" description="Assign active Student account IDs before publishing a draft.">
        {exams.length === 0 ? <EmptyState>No examinations have been created.</EmptyState> : (
          <div className="space-y-4">{exams.map((exam) => <article className="rounded-xl border border-slate-200 p-4" key={exam.id}>
            <div className="flex flex-wrap items-start justify-between gap-3">
              <div><div className="flex flex-wrap items-center gap-2"><h3 className="text-lg font-bold">{exam.title}</h3><span className={`rounded-full px-2 py-1 text-xs font-semibold ${exam.isPublished ? 'bg-emerald-100 text-emerald-800' : 'bg-slate-100 text-slate-700'}`}>{exam.isPublished ? 'Published' : 'Draft'}</span></div>
                <p className="mt-1 text-sm text-slate-500">{exam.subjectName} · {exam.questions.length} questions · {exam.totalMarks} marks · {exam.activeAssignmentCount} assigned students</p>
                <p className="mt-1 text-xs text-slate-500">{formatDate(exam.startsAtUtc)} — {formatDate(exam.endsAtUtc)}{exam.durationMinutes ? ` · ${exam.durationMinutes} minute individual timer` : ''}</p>
              </div>
              <div className="flex flex-wrap gap-2"><Button variant="secondary" onClick={() => viewActivity(exam)}>Activity</Button><Button disabled={!exam.isPublished && exam.activeAssignmentCount === 0} variant={exam.isPublished ? 'secondary' : 'primary'} onClick={() => setPublished(exam)}>{exam.isPublished ? 'Unpublish' : 'Publish'}</Button></div>
            </div>
            <div className="mt-4 flex flex-wrap gap-2 border-t border-slate-100 pt-4">
              <input className="form-input max-w-lg" disabled={Boolean(exam.publishedAtUtc)} aria-label={`Student IDs for ${exam.title}`} placeholder="Student IDs, comma separated" value={assignmentInputs[exam.id] ?? ''} onChange={(event) => setAssignmentInputs({ ...assignmentInputs, [exam.id]: event.target.value })} />
              <Button variant="secondary" disabled={Boolean(exam.publishedAtUtc)} onClick={() => saveAssignments(exam.id)}>Save assignments</Button>
              {exam.publishedAtUtc && <span className="self-center text-xs text-slate-500">Assignments are locked after first publication.</span>}
            </div>
          </article>)}</div>
        )}
      </Panel>

      {activity && <div className="fixed inset-0 z-20 grid place-items-center bg-slate-950/40 p-4">
        <Panel title={`Activity review · ${activity.exam.title}`} description="Review browser activity and webcam observations here. These events have no automatic effect on scores." className="max-h-[85vh] w-full max-w-4xl overflow-auto" action={<div className="flex gap-2">
          <Button variant="secondary" onClick={() => viewActivity(activity.exam)}>Refresh</Button>
          <Button variant="secondary" onClick={() => { activityRequest.current?.abort(); setActivity(null) }}>Close</Button>
        </div>}>
          {activity.rows === null ? <p className="text-sm text-slate-500">Loading activity…</p> : activity.rows.length === 0 ? <EmptyState>No activity events for this examination.</EmptyState> : (
            <div className="overflow-x-auto"><table className="data-table"><thead><tr><th>Student</th><th>Event</th><th>Received</th><th>Warning shown</th></tr></thead><tbody>{activity.rows.map((row) => <tr key={row.id}><td>{row.studentFullName} (#{row.studentId})</td><td>{webcamActivityLabels[row.eventType] || row.eventType}</td><td>{formatDate(row.receivedAtUtc)}</td><td>{webcamActivityLabels[row.eventType] ? '—' : row.warningShown ? 'Yes' : 'No'}</td></tr>)}</tbody></table></div>
          )}
        </Panel>
      </div>}
    </div>
  )
}
