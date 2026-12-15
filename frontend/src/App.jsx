import { useEffect, useState } from 'react'
import {
  Activity, BookOpenCheck, ChartNoAxesCombined, ClipboardList, FileCheck2,
  GraduationCap, LogOut, Server, Users,
} from 'lucide-react'
import { apiBase } from './lib/api.js'
import DashboardView from './components/DashboardView.jsx'
import ContentView from './components/ContentView.jsx'
import ExamAttemptView from './components/ExamAttemptView.jsx'
import ExamsView from './components/ExamsView.jsx'
import LoginView from './components/LoginView.jsx'
import ResultsView from './components/ResultsView.jsx'
import StudentExamsView from './components/StudentExamsView.jsx'
import UsersView from './components/UsersView.jsx'
import { Button } from './components/ui.jsx'

const sessionKey = 'examsphere.session'

function readSession() {
  try {
    const session = JSON.parse(window.sessionStorage.getItem(sessionKey) || 'null')
    if (!session?.accessToken || !session?.user || new Date(session.expiresAtUtc) <= new Date()) return null
    return session
  } catch {
    return null
  }
}

const navigation = {
  Administrator: [
    ['overview', 'Overview', ChartNoAxesCombined],
    ['users', 'Users', Users],
    ['content', 'Subjects & questions', BookOpenCheck],
    ['exams', 'Examinations', ClipboardList],
    ['results', 'Results', FileCheck2],
  ],
  Examiner: [
    ['overview', 'Overview', ChartNoAxesCombined],
    ['content', 'Subjects & questions', BookOpenCheck],
    ['exams', 'Examinations', ClipboardList],
    ['results', 'Results', FileCheck2],
  ],
  Student: [
    ['overview', 'Overview', ChartNoAxesCombined],
    ['exams', 'My examinations', ClipboardList],
    ['results', 'My results', FileCheck2],
  ],
}

export default function App() {
  const [session, setSession] = useState(readSession)
  const [page, setPage] = useState('overview')
  const [attemptId, setAttemptId] = useState(null)
  const [health, setHealth] = useState('checking')
  const [databaseConfigured, setDatabaseConfigured] = useState(false)

  useEffect(() => {
    const controller = new AbortController()
    fetch(`${apiBase}/health`, { signal: controller.signal })
      .then(async (response) => {
        if (!response.ok) throw new Error('Health check failed')
        return response.json()
      })
      .then((status) => {
        setHealth('online')
        setDatabaseConfigured(status.databaseConfigured)
      })
      .catch((error) => {
        if (error.name !== 'AbortError') setHealth('offline')
      })
    return () => controller.abort()
  }, [])

  function acceptLogin(authResponse) {
    const nextSession = {
      accessToken: authResponse.accessToken,
      expiresAtUtc: authResponse.expiresAtUtc,
      user: authResponse.user,
    }
    window.sessionStorage.setItem(sessionKey, JSON.stringify(nextSession))
    setSession(nextSession)
    setPage('overview')
  }

  function logout() {
    window.sessionStorage.removeItem(sessionKey)
    setSession(null)
    setAttemptId(null)
  }

  function openAttempt(startResponse) {
    const attempt = startResponse.attempt || startResponse
    setAttemptId(attempt.attemptId)
    setPage('exams')
  }

  if (!session) return <LoginView onLogin={acceptLogin} />

  const user = session.user
  const menu = navigation[user.role] || []
  const currentPage = menu.some(([key]) => key === page) ? page : 'overview'

  return (
    <div className="min-h-screen bg-slate-50 text-slate-900">
      <header className="border-b border-slate-200 bg-white">
        <div className="mx-auto flex max-w-7xl items-center justify-between gap-4 px-4 py-4 sm:px-6">
          <div className="flex items-center gap-3">
            <div className="grid size-10 place-items-center rounded-xl bg-indigo-600 text-white"><GraduationCap aria-hidden="true" size={24} /></div>
            <div><p className="font-bold">ExamSphere</p><p className="text-xs text-slate-500">Examination workspace</p></div>
          </div>
          <div className="flex items-center gap-3">
            <div className="hidden text-right sm:block"><p className="text-sm font-semibold">{user.fullName}</p><p className="text-xs text-slate-500">{user.role}</p></div>
            <Button variant="secondary" onClick={logout}><LogOut aria-hidden="true" className="mr-2" size={16} />Sign out</Button>
          </div>
        </div>
      </header>

      <div className="mx-auto grid max-w-7xl gap-6 px-4 py-6 sm:px-6 lg:grid-cols-[220px_minmax(0,1fr)]">
        <aside className="space-y-4">
          <nav aria-label="Main navigation" className="flex gap-2 overflow-x-auto rounded-2xl border border-slate-200 bg-white p-2 lg:flex-col">
            {menu.map(([key, label, Icon]) => <button
              key={key}
              type="button"
              onClick={() => { setAttemptId(null); setPage(key) }}
              className={`flex shrink-0 items-center gap-3 rounded-xl px-3 py-2.5 text-left text-sm font-semibold transition ${currentPage === key ? 'bg-indigo-50 text-indigo-700' : 'text-slate-600 hover:bg-slate-50'}`}
            ><Icon aria-hidden="true" size={18} />{label}</button>)}
          </nav>
          <div className="hidden rounded-2xl border border-slate-200 bg-white p-4 text-xs lg:block">
            <div className="flex items-center gap-2 font-semibold"><Server aria-hidden="true" size={15} />Development services</div>
            <p className="mt-2 text-slate-600"><Activity className="mr-1 inline" size={13} />API: {health}</p>
            <p className="mt-1 text-slate-600">PostgreSQL: {databaseConfigured ? 'configured' : 'not configured'}</p>
          </div>
        </aside>

        <main className="min-w-0 space-y-5">
          {attemptId && user.role === 'Student' && page === 'exams' ? (
            <ExamAttemptView
              key={`${session.accessToken}-${attemptId}`}
              token={session.accessToken}
              attemptId={attemptId}
              onExit={() => setAttemptId(null)}
              onSubmitted={() => {}}
            />
          ) : currentPage === 'overview' ? <DashboardView key={session.accessToken} user={user} token={session.accessToken} />
            : currentPage === 'users' && user.role === 'Administrator' ? <UsersView key={session.accessToken} token={session.accessToken} />
              : currentPage === 'content' && user.role !== 'Student' ? <ContentView key={session.accessToken} token={session.accessToken} />
                : currentPage === 'exams' && user.role === 'Student' ? <StudentExamsView key={session.accessToken} token={session.accessToken} onOpenAttempt={openAttempt} />
                  : currentPage === 'exams' ? <ExamsView key={session.accessToken} token={session.accessToken} />
                    : currentPage === 'results' ? <ResultsView key={session.accessToken} token={session.accessToken} role={user.role} />
                      : <DashboardView key={session.accessToken} user={user} token={session.accessToken} />}
        </main>
      </div>
    </div>
  )
}
