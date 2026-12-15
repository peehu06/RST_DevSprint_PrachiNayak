import { useEffect, useState } from 'react'
import { apiRequest } from '../lib/api.js'
import { Button, EmptyState, Notice, Panel } from './ui.jsx'

const emptyOptions = [
  { text: '', isCorrect: true }, { text: '', isCorrect: false },
  { text: '', isCorrect: false }, { text: '', isCorrect: false },
]

export default function ContentView({ token }) {
  const [subjects, setSubjects] = useState([])
  const [questions, setQuestions] = useState([])
  const [selectedSubject, setSelectedSubject] = useState('')
  const [subjectForm, setSubjectForm] = useState({ name: '', description: '' })
  const [questionForm, setQuestionForm] = useState({ subjectId: '', text: '', marks: '1', difficulty: 'Easy', options: emptyOptions })
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  async function loadSubjects() {
    const data = await apiRequest('/subjects', { token })
    setSubjects(data)
    if (!selectedSubject && data.length) setSelectedSubject(String(data[0].id))
    if (!questionForm.subjectId && data.length) setQuestionForm((current) => ({ ...current, subjectId: String(data[0].id) }))
  }

  async function loadQuestions(subjectId = selectedSubject) {
    if (!subjectId) return
    setQuestions(await apiRequest(`/questions?subjectId=${encodeURIComponent(subjectId)}`, { token }))
  }

  useEffect(() => {
    const controller = new AbortController()
    apiRequest('/subjects', { token, signal: controller.signal })
      .then((data) => {
        setSubjects(data)
        if (data.length) {
          setSelectedSubject((current) => current || String(data[0].id))
          setQuestionForm((current) => current.subjectId ? current : { ...current, subjectId: String(data[0].id) })
        }
      })
      .catch((exception) => { if (exception.name !== 'AbortError') setError(exception.message) })
    return () => controller.abort()
  }, [token])

  useEffect(() => {
    if (!selectedSubject) return undefined
    const controller = new AbortController()
    apiRequest(`/questions?subjectId=${encodeURIComponent(selectedSubject)}`, { token, signal: controller.signal })
      .then(setQuestions)
      .catch((exception) => { if (exception.name !== 'AbortError') setError(exception.message) })
    return () => controller.abort()
  }, [token, selectedSubject])

  async function createSubject(event) {
    event.preventDefault(); setBusy(true); setError('')
    try {
      const created = await apiRequest('/subjects', { token, method: 'POST', body: subjectForm })
      setSubjectForm({ name: '', description: '' })
      await loadSubjects()
      setSelectedSubject(String(created.id))
      setQuestionForm((current) => ({ ...current, subjectId: String(created.id) }))
    } catch (exception) { setError(exception.message) } finally { setBusy(false) }
  }

  async function createQuestion(event) {
    event.preventDefault(); setBusy(true); setError('')
    const normalized = questionForm.options.map((option) => option.text.trim().toLocaleLowerCase())
    if (normalized.some((value) => !value) || new Set(normalized).size !== 4) {
      setError('Enter four non-empty, distinct options.')
      setBusy(false)
      return
    }
    try {
      await apiRequest('/questions', {
        token,
        method: 'POST',
        body: { ...questionForm, subjectId: Number(questionForm.subjectId), marks: Number(questionForm.marks), options: questionForm.options },
      })
      setQuestionForm((current) => ({ ...current, text: '', options: emptyOptions }))
      await loadQuestions(questionForm.subjectId)
    } catch (exception) { setError(exception.message) } finally { setBusy(false) }
  }

  function updateOption(index, changes) {
    setQuestionForm((current) => ({
      ...current,
      options: current.options.map((option, optionIndex) => ({
        ...option,
        ...(optionIndex === index ? changes : {}),
        ...(changes.isCorrect && optionIndex !== index ? { isCorrect: false } : {}),
      })),
    }))
  }

  return (
    <div className="space-y-5">
      {error && <Notice>{error}</Notice>}
      <div className="grid gap-5 xl:grid-cols-2">
        <Panel title="Subjects" description="Administrators and Examiners can manage their authorized subject scope.">
          <form className="mb-5 grid gap-3 sm:grid-cols-2" onSubmit={createSubject}>
            <label className="field-label">Name<input className="form-input" required maxLength={120} value={subjectForm.name} onChange={(event) => setSubjectForm({ ...subjectForm, name: event.target.value })} /></label>
            <label className="field-label">Description<input className="form-input" maxLength={1000} value={subjectForm.description} onChange={(event) => setSubjectForm({ ...subjectForm, description: event.target.value })} /></label>
            <Button className="sm:col-span-2" disabled={busy}>Add subject</Button>
          </form>
          {subjects.length === 0 ? <EmptyState>Create a subject to start building the question bank.</EmptyState> : (
            <div className="space-y-2">{subjects.map((subject) => <div className="flex items-center justify-between rounded-lg bg-slate-50 px-3 py-2" key={subject.id}>
              <div><p className="font-semibold">{subject.name}</p><p className="text-xs text-slate-500">{subject.description}</p></div>
              <span className="text-xs text-slate-500">{subject.isActive ? 'Active' : 'Inactive'}</span>
            </div>)}</div>
          )}
        </Panel>

        <Panel title="Add a four-option question" description="Exactly four distinct options and one correct answer are required.">
          <form className="space-y-3" onSubmit={createQuestion}>
            <label className="field-label">Subject<select className="form-input" required value={questionForm.subjectId} onChange={(event) => setQuestionForm({ ...questionForm, subjectId: event.target.value })}><option value="">Choose a subject</option>{subjects.map((subject) => <option key={subject.id} value={subject.id}>{subject.name}</option>)}</select></label>
            <label className="field-label">Question<input className="form-input" required maxLength={2000} value={questionForm.text} onChange={(event) => setQuestionForm({ ...questionForm, text: event.target.value })} /></label>
            <div className="grid gap-3 sm:grid-cols-2">
              <label className="field-label">Marks<input className="form-input" type="number" min="0.01" step="0.01" required value={questionForm.marks} onChange={(event) => setQuestionForm({ ...questionForm, marks: event.target.value })} /></label>
              <label className="field-label">Difficulty<select className="form-input" value={questionForm.difficulty} onChange={(event) => setQuestionForm({ ...questionForm, difficulty: event.target.value })}><option>Easy</option><option>Medium</option><option>Hard</option></select></label>
            </div>
            {questionForm.options.map((option, index) => <div className="flex items-center gap-2" key={index}>
              <input aria-label={`Option ${index + 1} is correct`} type="radio" name="correctOption" checked={option.isCorrect} onChange={() => updateOption(index, { isCorrect: true })} />
              <input className="form-input" required maxLength={500} placeholder={`Option ${index + 1}`} value={option.text} onChange={(event) => updateOption(index, { text: event.target.value })} />
            </div>)}
            <Button disabled={busy || subjects.length === 0}>Add question</Button>
          </form>
        </Panel>
      </div>

      <Panel title="Question bank">
        <label className="field-label mb-4 max-w-sm">Filter by subject<select className="form-input" value={selectedSubject} onChange={(event) => setSelectedSubject(event.target.value)}><option value="">Choose a subject</option>{subjects.map((subject) => <option key={subject.id} value={subject.id}>{subject.name}</option>)}</select></label>
        {!selectedSubject || questions.length === 0 ? <EmptyState>No questions for this subject yet.</EmptyState> : (
          <div className="space-y-3">{questions.map((question) => <article className="rounded-lg border border-slate-200 p-4" key={question.id}>
            <div className="flex flex-wrap justify-between gap-2"><h3 className="font-semibold">{question.text}</h3><span className="text-sm text-slate-500">{question.marks} marks · {question.difficulty}</span></div>
            <ul className="mt-3 grid gap-2 sm:grid-cols-2">{question.options.map((option) => <li className={`rounded-md px-3 py-2 text-sm ${option.isCorrect ? 'bg-emerald-50 text-emerald-800' : 'bg-slate-50 text-slate-700'}`} key={option.id}>{option.text}{option.isCorrect ? ' · Correct answer' : ''}</li>)}</ul>
          </article>)}</div>
        )}
      </Panel>
    </div>
  )
}
