import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { apiRequest, formatDate } from '../lib/api.js'
import { useExamMonitoring } from '../hooks/useExamMonitoring.js'
import { Button, EmptyState, Notice, Panel } from './ui.jsx'
import ExamWebcam from './ExamWebcam.jsx'

function remainingLabel(milliseconds) {
  const seconds = Math.max(0, Math.floor(milliseconds / 1000))
  const hours = Math.floor(seconds / 3600)
  const minutes = Math.floor((seconds % 3600) / 60)
  const rest = seconds % 60
  return `${String(hours).padStart(2, '0')}:${String(minutes).padStart(2, '0')}:${String(rest).padStart(2, '0')}`
}

export default function ExamAttemptView({ token, attemptId, onExit, onSubmitted }) {
  const [attempt, setAttempt] = useState(null)
  const [receipt, setReceipt] = useState(null)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(true)
  const [savingQuestion, setSavingQuestion] = useState(null)
  const [clock, setClock] = useState({ serverAnchor: 0, clientAnchor: 0, now: 0 })
  const [fullscreenError, setFullscreenError] = useState('')
  const [monitoringNotice, setMonitoringNotice] = useState('')
  const expiryRefresh = useRef(false)

  const load = useCallback(async () => {
    const data = await apiRequest(`/attempts/${attemptId}`, { token })
    setAttempt(data)
    setClock({ serverAnchor: new Date(data.serverNowUtc).getTime(), clientAnchor: Date.now(), now: Date.now() })
    return data
  }, [attemptId, token])

  useEffect(() => {
    const controller = new AbortController()
    apiRequest(`/attempts/${attemptId}`, { token, signal: controller.signal })
      .then((data) => {
        setAttempt(data)
        setClock({ serverAnchor: new Date(data.serverNowUtc).getTime(), clientAnchor: Date.now(), now: Date.now() })
      })
      .catch((exception) => { if (exception.name !== 'AbortError') setError(exception.message) })
      .finally(() => setLoading(false))
    return () => controller.abort()
  }, [attemptId, token])

  useEffect(() => {
    const timer = window.setInterval(() => setClock((current) => ({ ...current, now: Date.now() })), 1000)
    return () => window.clearInterval(timer)
  }, [])

  const serverNow = clock.serverAnchor + (clock.now - clock.clientAnchor)
  const millisecondsLeft = attempt ? new Date(attempt.deadlineAtUtc).getTime() - serverNow : 0
  const isActive = attempt?.status === 'Active' && millisecondsLeft > 0 && !receipt
  const showMonitoringNotice = useCallback((eventType) => {
    const labels = {
      TabHidden: 'You switched away from the examination tab.',
      WindowBlurred: 'The examination window lost focus.',
      FullscreenExited: 'Fullscreen mode was exited.',
      CopyAttempted: 'A copy action was detected.',
      PasteAttempted: 'A paste action was detected.',
      ContextMenuOpened: 'The browser context menu was opened.',
    }
    setMonitoringNotice(`${labels[eventType] || 'Browser activity was detected'} This event was recorded for staff review.`)
  }, [])
  useExamMonitoring(attemptId, token, isActive, showMonitoringNotice)

  useEffect(() => {
    if (attempt?.status === 'Active' && millisecondsLeft <= 0 && !expiryRefresh.current) {
      expiryRefresh.current = true
      load().catch((exception) => setError(exception.message))
    }
  }, [attempt?.status, millisecondsLeft, load])

  const questionProgress = useMemo(() => attempt?.questions.filter((question) => question.selectedOptionId != null).length || 0, [attempt])

  async function saveAnswer(questionId, selectedOptionId) {
    setSavingQuestion(questionId); setError('')
    try {
      const saved = await apiRequest(`/attempts/${attemptId}/answers/${questionId}`, {
        token,
        method: 'PUT',
        body: { selectedOptionId },
      })
      setAttempt((current) => ({
        ...current,
        questions: current.questions.map((question) => question.questionId === questionId
          ? { ...question, selectedOptionId: saved.selectedOptionId, answerUpdatedAtUtc: saved.savedAtUtc }
          : question),
      }))
    } catch (exception) {
      setError(exception.message)
      if (exception.message.includes('deadline')) load().catch(() => {})
    } finally { setSavingQuestion(null) }
  }

  async function submit() {
    if (!window.confirm('Submit your examination now? You will not be able to change answers afterward.')) return
    setError('')
    try {
      const result = await apiRequest(`/attempts/${attemptId}/submit`, { token, method: 'POST', body: {} })
      setReceipt(result)
      setAttempt((current) => ({ ...current, status: result.status }))
      onSubmitted?.()
    } catch (exception) { setError(exception.message) }
  }

  async function requestFullscreen() {
    setFullscreenError('')
    try { await document.documentElement.requestFullscreen() } catch { setFullscreenError('Fullscreen was not allowed by this browser.') }
  }

  if (loading) return <p className="py-10 text-center text-sm text-slate-500">Loading attempt…</p>
  if (error && !attempt) return <div className="space-y-4"><Notice>{error}</Notice><Button variant="secondary" onClick={onExit}>Back to exams</Button></div>
  if (!attempt) return <EmptyState>Attempt details are unavailable.</EmptyState>

  return (
    <div className="space-y-5">
      {receipt ? <Notice tone="success">Attempt {receipt.status.toLowerCase()} at {formatDate(receipt.submittedAtUtc)}. Your score will appear after staff publish the result.</Notice> : null}
      {error && <Notice>{error}</Notice>}
      {fullscreenError && <Notice tone="info">{fullscreenError}</Notice>}
      {monitoringNotice && <Notice tone="info">{monitoringNotice}</Notice>}
      <Panel title={attempt.examTitle} description={`${attempt.subjectName} · ${attempt.questions.length} questions · ${attempt.totalMarks} marks`} action={<Button variant="secondary" onClick={onExit}>Close</Button>}>
        <div className="flex flex-wrap items-center justify-between gap-3 rounded-xl bg-indigo-50 px-4 py-3">
          <div><p className="text-xs font-semibold uppercase tracking-wide text-indigo-700">Time remaining</p><p className="font-mono text-2xl font-bold text-indigo-950">{remainingLabel(millisecondsLeft)}</p></div>
          <div className="text-sm text-indigo-900">Saved answers: {questionProgress}/{attempt.questions.length}<br />Deadline: {formatDate(attempt.deadlineAtUtc)}</div>
          {isActive && <Button variant="secondary" onClick={requestFullscreen}>Enter fullscreen</Button>}
        </div>
        <p className="mt-4 text-sm text-slate-600">{attempt.instructions}</p>
        <div className="mt-4"><Notice tone="info">During this attempt, tab changes, window focus, fullscreen exits, copy, paste and context-menu events are logged for human review. These signals do not trigger automatic penalties.</Notice></div>
      </Panel>

      {isActive && <ExamWebcam key={attemptId} attemptId={attemptId} token={token} />}

      {attempt.questions.map((question, index) => <Panel key={question.questionId} title={`Question ${index + 1}`} description={`${question.marks} marks`}>
        <p className="mb-4 font-medium leading-7">{question.text}</p>
        <div className="grid gap-2 sm:grid-cols-2">{question.options.map((option) => <label className={`flex min-h-12 cursor-pointer items-center gap-3 rounded-lg border p-3 text-sm ${question.selectedOptionId === option.id ? 'border-indigo-500 bg-indigo-50' : 'border-slate-200 hover:bg-slate-50'} ${!isActive ? 'cursor-not-allowed opacity-70' : ''}`} key={option.id}>
          <input type="radio" name={`question-${question.questionId}`} checked={question.selectedOptionId === option.id} disabled={!isActive || savingQuestion === question.questionId} onChange={() => saveAnswer(question.questionId, option.id)} />
          <span>{option.text}</span>
        </label>)}</div>
        <div className="mt-3 flex justify-between text-xs text-slate-500"><span>{savingQuestion === question.questionId ? 'Saving…' : question.selectedOptionId ? 'Answer saved' : 'Unanswered'}</span>{question.answerUpdatedAtUtc && <span>Saved {formatDate(question.answerUpdatedAtUtc)}</span>}</div>
      </Panel>)}

      <div className="flex flex-wrap justify-between gap-3"><Button variant="secondary" onClick={onExit}>Return to exam list</Button>{isActive && <Button onClick={submit}>Submit examination</Button>}</div>
    </div>
  )
}
