import { useEffect, useState } from 'react'
import { AlertCircle, CircleCheck, GraduationCap, LoaderCircle, Server } from 'lucide-react'

const apiBase = (import.meta.env.VITE_API_BASE_URL || 'http://localhost:5080/api').replace(/\/$/, '')

export default function App() {
  const [connection, setConnection] = useState({ state: 'checking', databaseConfigured: false })

  useEffect(() => {
    const controller = new AbortController()

    fetch(`${apiBase}/health`, { signal: controller.signal })
      .then(async (response) => {
        if (!response.ok) throw new Error('API returned an error')
        return response.json()
      })
      .then((health) => setConnection({ state: 'connected', databaseConfigured: health.databaseConfigured }))
      .catch((error) => {
        if (error.name !== 'AbortError') setConnection({ state: 'offline', databaseConfigured: false })
      })

    return () => controller.abort()
  }, [])

  const isConnected = connection.state === 'connected'
  const Icon = connection.state === 'checking' ? LoaderCircle : isConnected ? CircleCheck : AlertCircle

  return (
    <main className="min-h-screen bg-slate-50 text-slate-900">
      <header className="border-b border-slate-200 bg-white">
        <div className="mx-auto flex max-w-6xl items-center gap-3 px-6 py-5">
          <div className="grid size-11 place-items-center rounded-xl bg-indigo-600 text-white">
            <GraduationCap aria-hidden="true" size={25} />
          </div>
          <div>
            <p className="text-lg font-bold tracking-tight">ExamSphere</p>
            <p className="text-xs font-medium text-slate-500">Online examination platform</p>
          </div>
        </div>
      </header>

      <section className="mx-auto grid max-w-6xl gap-12 px-6 py-16 md:grid-cols-[1.2fr_0.8fr] md:items-center md:py-24">
        <div>
          <p className="mb-4 inline-flex items-center gap-2 rounded-full border border-indigo-100 bg-indigo-50 px-3 py-1.5 text-sm font-semibold text-indigo-700">
            <span className="size-2 rounded-full bg-indigo-500" /> RST DevSprint project
          </p>
          <h1 className="max-w-2xl text-4xl font-bold leading-tight tracking-tight md:text-5xl">
            Examinations that run on clear rules and reliable timing.
          </h1>
          <p className="mt-5 max-w-xl text-lg leading-8 text-slate-600">
            ExamSphere brings exam setup, student attempts, server-controlled deadlines, and results into one workspace.
          </p>
        </div>

        <aside className="rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
          <div className="mb-5 flex items-center gap-3">
            <div className="grid size-10 place-items-center rounded-xl bg-slate-100 text-slate-700">
              <Server aria-hidden="true" size={20} />
            </div>
            <div>
              <h2 className="font-semibold">Development services</h2>
              <p className="text-sm text-slate-500">Live connection check</p>
            </div>
          </div>

          <div className="space-y-3 text-sm">
            <div className="flex items-center justify-between rounded-xl bg-slate-50 px-4 py-3">
              <span className="text-slate-600">ASP.NET API</span>
              <span className={`inline-flex items-center gap-2 font-semibold ${isConnected ? 'text-emerald-700' : 'text-slate-500'}`}>
                <Icon className={connection.state === 'checking' ? 'animate-spin' : ''} size={16} aria-hidden="true" />
                {connection.state === 'checking' ? 'Checking' : isConnected ? 'Connected' : 'Not connected'}
              </span>
            </div>
            <div className="flex items-center justify-between rounded-xl bg-slate-50 px-4 py-3">
              <span className="text-slate-600">PostgreSQL configuration</span>
              <span className="font-semibold text-slate-700">
                {connection.databaseConfigured ? 'Configured' : 'Pending local credentials'}
              </span>
            </div>
          </div>

          <p className="mt-5 break-all text-xs text-slate-400">API: {apiBase}</p>
        </aside>
      </section>
    </main>
  )
}
