# ExamSphere frontend

This React/Vite client uses JavaScript, Tailwind CSS, and Lucide React. During the initial scaffold it calls the real API liveness endpoint (`/api/health`) and reports whether the API and PostgreSQL connection string are configured. The larger authentication and exam workflows are being added incrementally.

## Local commands

```powershell
npm ci
npm run dev
npm run build
```

Set `VITE_API_BASE_URL` in `.env.local` to point to a different API. The default is `http://localhost:5080/api`.
