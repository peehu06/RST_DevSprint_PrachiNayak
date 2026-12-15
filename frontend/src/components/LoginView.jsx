import { useState } from 'react'
import { GraduationCap } from 'lucide-react'
import { apiRequest } from '../lib/api.js'
import { Button, Notice, Panel } from './ui.jsx'

export default function LoginView({ onLogin }) {
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  async function submit(event) {
    event.preventDefault()
    setError('')
    setBusy(true)
    try {
      const response = await apiRequest('/auth/login', { method: 'POST', body: { email, password } })
      onLogin(response)
    } catch (exception) {
      setError(exception.message)
    } finally {
      setBusy(false)
    }
  }

  return (
    <main className="grid min-h-screen place-items-center bg-slate-100 px-4 py-10">
      <div className="w-full max-w-md">
        <div className="mb-6 flex items-center justify-center gap-3">
          <div className="grid size-12 place-items-center rounded-2xl bg-indigo-600 text-white"><GraduationCap size={26} /></div>
          <div><h1 className="text-2xl font-bold">ExamSphere</h1><p className="text-sm text-slate-500">Sign in to your exam workspace</p></div>
        </div>
        <Panel title="Welcome back" description="Use the account created by your Administrator.">
          <form className="space-y-4" onSubmit={submit}>
            {error && <Notice>{error}</Notice>}
            <label className="block text-sm font-medium text-slate-700">Email
              <input autoComplete="username" className="form-input mt-1" type="email" required maxLength={256} value={email} onChange={(event) => setEmail(event.target.value)} />
            </label>
            <label className="block text-sm font-medium text-slate-700">Password
              <input autoComplete="current-password" className="form-input mt-1" type="password" required maxLength={256} value={password} onChange={(event) => setPassword(event.target.value)} />
            </label>
            <Button className="w-full" disabled={busy}>{busy ? 'Signing in…' : 'Sign in'}</Button>
          </form>
        </Panel>
      </div>
    </main>
  )
}
