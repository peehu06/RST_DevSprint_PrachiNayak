import { useEffect, useState } from 'react'
import { apiRequest, formatDate } from '../lib/api.js'
import { Button, EmptyState, Notice, Panel } from './ui.jsx'

const blankUser = { fullName: '', email: '', password: '', role: 'Student' }

export default function UsersView({ token }) {
  const [users, setUsers] = useState([])
  const [form, setForm] = useState(blankUser)
  const [editing, setEditing] = useState(null)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  async function load() {
    try { setUsers(await apiRequest('/users', { token })) } catch (exception) { setError(exception.message) }
  }

  useEffect(() => {
    const controller = new AbortController()
    apiRequest('/users', { token, signal: controller.signal })
      .then(setUsers)
      .catch((exception) => { if (exception.name !== 'AbortError') setError(exception.message) })
    return () => controller.abort()
  }, [token])

  async function createUser(event) {
    event.preventDefault()
    setBusy(true)
    setError('')
    try {
      await apiRequest('/users', { token, method: 'POST', body: form })
      setForm(blankUser)
      await load()
    } catch (exception) { setError(exception.message) } finally { setBusy(false) }
  }

  async function saveUser(event) {
    event.preventDefault()
    setBusy(true)
    setError('')
    const body = { fullName: editing.fullName, email: editing.email, role: editing.role, newPassword: editing.newPassword || null }
    try {
      await apiRequest(`/users/${editing.id}`, { token, method: 'PUT', body })
      setEditing(null)
      await load()
    } catch (exception) { setError(exception.message) } finally { setBusy(false) }
  }

  async function setActive(user) {
    setError('')
    try {
      await apiRequest(`/users/${user.id}/${user.isActive ? 'deactivate' : 'activate'}`, { token, method: 'POST' })
      await load()
    } catch (exception) { setError(exception.message) }
  }

  return (
    <div className="grid gap-5 xl:grid-cols-[0.85fr_1.15fr]">
      <Panel title="Create account" description="Only Administrators can assign account roles.">
        <form className="space-y-3" onSubmit={createUser}>
          {error && <Notice>{error}</Notice>}
          <label className="field-label">Full name<input className="form-input" required maxLength={120} value={form.fullName} onChange={(event) => setForm({ ...form, fullName: event.target.value })} /></label>
          <label className="field-label">Email<input className="form-input" type="email" required maxLength={256} value={form.email} onChange={(event) => setForm({ ...form, email: event.target.value })} /></label>
          <label className="field-label">Temporary password<input className="form-input" type="password" required minLength={8} maxLength={256} value={form.password} onChange={(event) => setForm({ ...form, password: event.target.value })} /></label>
          <label className="field-label">Role<select className="form-input" value={form.role} onChange={(event) => setForm({ ...form, role: event.target.value })}><option>Student</option><option>Examiner</option><option>Administrator</option></select></label>
          <Button disabled={busy}>{busy ? 'Creating…' : 'Create account'}</Button>
        </form>
      </Panel>

      <Panel title="User accounts" description={`${users.length} accounts in the database`}>
        {error && <Notice>{error}</Notice>}
        {users.length === 0 ? <EmptyState>No accounts found.</EmptyState> : (
          <div className="overflow-x-auto">
            <table className="data-table"><thead><tr><th>Name</th><th>Email</th><th>Role</th><th>Status</th><th>Created</th><th>Actions</th></tr></thead>
              <tbody>{users.map((user) => <tr key={user.id}>
                <td className="font-semibold">{user.fullName}</td><td>{user.email}</td><td>{user.role}</td><td>{user.isActive ? 'Active' : 'Inactive'}</td><td>{formatDate(user.createdAtUtc)}</td>
                <td><div className="flex gap-2"><Button variant="secondary" onClick={() => setEditing({ ...user, newPassword: '' })}>Edit</Button><Button variant={user.isActive ? 'danger' : 'secondary'} onClick={() => setActive(user)}>{user.isActive ? 'Deactivate' : 'Activate'}</Button></div></td>
              </tr>)}</tbody>
            </table>
          </div>
        )}
      </Panel>

      {editing && <div className="fixed inset-0 z-20 grid place-items-center bg-slate-950/40 p-4">
        <Panel title={`Edit ${editing.fullName}`} className="w-full max-w-lg">
          <form className="space-y-3" onSubmit={saveUser}>
            <label className="field-label">Full name<input className="form-input" required value={editing.fullName} onChange={(event) => setEditing({ ...editing, fullName: event.target.value })} /></label>
            <label className="field-label">Email<input className="form-input" type="email" required value={editing.email} onChange={(event) => setEditing({ ...editing, email: event.target.value })} /></label>
            <label className="field-label">Role<select className="form-input" value={editing.role} onChange={(event) => setEditing({ ...editing, role: event.target.value })}><option>Student</option><option>Examiner</option><option>Administrator</option></select></label>
            <label className="field-label">New password (optional)<input className="form-input" type="password" minLength={8} value={editing.newPassword} onChange={(event) => setEditing({ ...editing, newPassword: event.target.value })} /></label>
            <div className="flex gap-2"><Button disabled={busy}>Save changes</Button><Button type="button" variant="secondary" onClick={() => setEditing(null)}>Cancel</Button></div>
          </form>
        </Panel>
      </div>}
    </div>
  )
}
