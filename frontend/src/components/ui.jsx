export function Button({ children, variant = 'primary', className = '', ...props }) {
  const style = variant === 'secondary'
    ? 'border border-slate-300 bg-white text-slate-700 hover:bg-slate-50'
    : variant === 'danger'
      ? 'bg-rose-600 text-white hover:bg-rose-700'
      : 'bg-indigo-600 text-white hover:bg-indigo-700'
  return (
    <button
      className={`inline-flex min-h-10 items-center justify-center rounded-lg px-4 py-2 text-sm font-semibold transition disabled:cursor-not-allowed disabled:opacity-50 ${style} ${className}`}
      {...props}
    >
      {children}
    </button>
  )
}

export function Panel({ title, description, action, children, className = '' }) {
  return (
    <section className={`rounded-2xl border border-slate-200 bg-white p-5 shadow-sm ${className}`}>
      {(title || action) && (
        <div className="mb-5 flex flex-wrap items-start justify-between gap-3">
          <div>
            {title && <h2 className="text-lg font-bold text-slate-900">{title}</h2>}
            {description && <p className="mt-1 text-sm text-slate-500">{description}</p>}
          </div>
          {action}
        </div>
      )}
      {children}
    </section>
  )
}

export function Notice({ children, tone = 'error' }) {
  const style = tone === 'success'
    ? 'border-emerald-200 bg-emerald-50 text-emerald-800'
    : tone === 'info'
      ? 'border-indigo-200 bg-indigo-50 text-indigo-800'
      : 'border-rose-200 bg-rose-50 text-rose-800'
  return <div role="status" className={`rounded-lg border px-4 py-3 text-sm ${style}`}>{children}</div>
}

export function Loading({ label = 'Loading…' }) {
  return <p className="py-8 text-center text-sm text-slate-500">{label}</p>
}

export function EmptyState({ children }) {
  return <p className="rounded-lg border border-dashed border-slate-300 px-4 py-8 text-center text-sm text-slate-500">{children}</p>
}

export function StatCard({ label, value }) {
  return (
    <div className="rounded-xl border border-slate-200 bg-white p-4 shadow-sm">
      <p className="text-sm font-medium text-slate-500">{label}</p>
      <p className="mt-2 text-3xl font-bold tracking-tight text-slate-900">{value ?? '—'}</p>
    </div>
  )
}
