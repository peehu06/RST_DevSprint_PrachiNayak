import { useEffect, useState } from 'react'
import { apiRequest } from '../lib/api.js'
import { Loading, Notice, Panel, StatCard } from './ui.jsx'

const endpoints = {
  Administrator: '/dashboards/admin',
  Examiner: '/dashboards/examiner',
  Student: '/dashboards/student',
}

const labels = {
  Administrator: [
    ['Total users', 'totalUsers'], ['Active students', 'activeStudents'], ['Active examiners', 'activeExaminers'],
    ['Subjects', 'totalSubjects'], ['Questions', 'totalQuestions'], ['Examinations', 'totalExaminations'],
    ['Published exams', 'publishedExaminations'], ['Active attempts', 'activeAttempts'], ['Results to publish', 'resultsPendingPublication'],
  ],
  Examiner: [
    ['Owned subjects', 'ownedSubjects'], ['Questions', 'questionCount'], ['Examinations', 'totalExaminations'],
    ['Published exams', 'publishedExaminations'], ['Active attempts', 'activeAttempts'], ['Results to publish', 'resultsPendingPublication'],
  ],
  Student: [
    ['Assigned exams', 'assignedExaminations'], ['Upcoming exams', 'upcomingExaminations'],
    ['Active attempts', 'activeAttempts'], ['Completed attempts', 'completedAttempts'], ['Published results', 'publishedResults'],
  ],
}

export default function DashboardView({ user, token }) {
  const [data, setData] = useState(null)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    const controller = new AbortController()
    apiRequest(endpoints[user.role], { token, signal: controller.signal })
      .then(setData)
      .catch((exception) => { if (exception.name !== 'AbortError') setError(exception.message) })
      .finally(() => setLoading(false))
    return () => controller.abort()
  }, [token, user.role])

  if (loading) return <Loading label="Loading live dashboard data…" />
  if (error) return <Notice>{error}</Notice>

  return (
    <div className="space-y-5">
      <Panel title={`Hello, ${user.fullName}`} description="These figures are loaded from the ExamSphere database.">
        <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
          {labels[user.role].map(([label, key]) => <StatCard key={key} label={label} value={data?.[key]} />)}
        </div>
      </Panel>
      {user.role === 'Student' && <Notice tone="info">Exam activity events are review signals. They do not cause automatic penalties.</Notice>}
    </div>
  )
}
