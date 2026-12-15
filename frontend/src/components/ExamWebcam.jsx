import { useEffect, useRef, useState } from 'react'
import { apiRequest } from '../lib/api.js'
import { Button, Panel } from './ui.jsx'

const sampleEveryMs = 4000
const lostAfterMs = 8000
const labels = {
  WebcamFacePresent: 'One face detected.',
  WebcamNoFace: 'No face detected. Please move into view.',
  WebcamMultipleFaces: 'Multiple faces detected. Please keep only yourself in view.',
}

export default function ExamWebcam({ attemptId, token }) {
  const [available, setAvailable] = useState(false)
  const [phase, setPhase] = useState('off')
  const [message, setMessage] = useState('')
  const video = useRef(null)
  const session = useRef(null)
  const basePath = `/attempts/${attemptId}/webcam`

  function stopCamera() {
    const current = session.current
    session.current = null
    if (!current) return
    current.controller.abort()
    window.clearTimeout(current.timer)
    current.stream?.getTracks().forEach((track) => track.stop())
    if (video.current) video.current.srcObject = null
  }

  useEffect(() => {
    const controller = new AbortController()
    apiRequest('/webcam-monitoring', { token, signal: controller.signal })
      .then(({ enabled }) => setAvailable(enabled))
      .catch(() => {})
    return () => {
      controller.abort()
      stopCamera()
    }
  }, [token])

  async function enableCamera() {
    if (!navigator.mediaDevices?.getUserMedia) {
      setMessage('Camera access requires HTTPS or localhost and a supported browser. You can continue your exam.')
      return
    }

    const current = { controller: new AbortController(), lost: false }
    session.current = current
    const signal = current.controller.signal
    setPhase('starting')
    setMessage('Allow camera access in your browser to turn on monitoring.')

    try {
      const stream = await navigator.mediaDevices.getUserMedia({
        video: { width: { ideal: 640 }, height: { ideal: 480 }, facingMode: 'user' },
        audio: false,
      })
      if (signal.aborted) {
        stream.getTracks().forEach((track) => track.stop())
        return
      }

      current.stream = stream
      const track = stream.getVideoTracks()[0]
      const preview = video.current
      const canvas = document.createElement('canvas')
      canvas.width = 320
      canvas.height = 240
      const context = canvas.getContext('2d', { alpha: false })
      if (!track || !context) throw new Error('Camera preview unavailable')

      let lastVideoTime = -1
      let lastVideoUpdate = performance.now()

      async function disconnect() {
        if (signal.aborted || current.lost) return
        current.lost = true
        window.clearTimeout(current.timer)
        stream.getTracks().forEach((item) => item.stop())
        preview.srcObject = null
        setPhase('reporting')
        setMessage('Camera disconnected. You can continue your exam or reconnect it.')

        // Let any in-flight inference finish before recording the disconnected state.
        await current.pending
        if (signal.aborted) return
        try {
          await apiRequest(`${basePath}/disconnected`, {
            token,
            method: 'POST',
            signal: AbortSignal.any([signal, AbortSignal.timeout(8000)]),
          })
        } catch {
          if (!signal.aborted) setMessage('Camera disconnected. The event could not be sent. You can continue your exam.')
        } finally {
          if (!signal.aborted) {
            stopCamera()
            setPhase('off')
          }
        }
      }

      async function checkFrame() {
        if (signal.aborted || current.lost) return
        const now = performance.now()
        const hasNewFrame = track.readyState === 'live' && !track.muted &&
          preview.readyState >= 2 && preview.currentTime !== lastVideoTime
        if (hasNewFrame) {
          lastVideoTime = preview.currentTime
          lastVideoUpdate = now
          current.pending = sendFrame()
          await current.pending
        } else if (track.readyState === 'ended' || now - lastVideoUpdate >= lostAfterMs) {
          void disconnect()
          return
        }

        if (!signal.aborted && !current.lost) {
          current.timer = window.setTimeout(checkFrame, sampleEveryMs)
        }
      }

      async function sendFrame() {
        try {
          const scale = Math.min(canvas.width / preview.videoWidth, canvas.height / preview.videoHeight)
          const width = Math.round(preview.videoWidth * scale)
          const height = Math.round(preview.videoHeight * scale)
          context.fillStyle = '#000'
          context.fillRect(0, 0, canvas.width, canvas.height)
          context.drawImage(preview, (canvas.width - width) / 2, (canvas.height - height) / 2, width, height)
          const jpeg = await new Promise((resolve) => canvas.toBlob(resolve, 'image/jpeg', 0.72))
          if (signal.aborted || current.lost) return
          if (jpeg?.type !== 'image/jpeg') throw new Error('Cannot encode webcam frame')

          const { state } = await apiRequest(`${basePath}/frame`, {
            token,
            method: 'POST',
            body: jpeg,
            signal: AbortSignal.any([signal, AbortSignal.timeout(8000)]),
          })
          if (!signal.aborted && !current.lost) setMessage(labels[state])
        } catch {
          if (!signal.aborted && !current.lost) {
            setMessage('Face detection is temporarily unavailable. You can continue your exam.')
          }
        }
      }

      track.addEventListener('ended', disconnect, { once: true, signal })
      preview.srcObject = stream
      await preview.play()
      if (signal.aborted || current.lost) return
      setPhase('running')
      setMessage('Camera on. Checking for faces…')
      void checkFrame()
    } catch (error) {
      if (signal.aborted || current.lost) return
      stopCamera()
      setPhase('off')
      setMessage(error.name === 'NotAllowedError'
        ? 'Camera permission was denied. You can continue your exam.'
        : 'The camera is unavailable. You can continue your exam or try again.')
    }
  }

  if (!available) return null

  return (
    <Panel title="Optional webcam monitoring" action={phase === 'running' || phase === 'starting'
      ? <Button variant="secondary" onClick={() => { stopCamera(); setPhase('off'); setMessage('Camera off.') }}>Turn off camera</Button>
      : <Button variant="secondary" disabled={phase === 'reporting'} onClick={enableCamera}>Enable camera</Button>}>
      <p className="mb-3 text-sm text-slate-600">
        If you enable your camera, ExamSphere sends occasional frames for face counting. Staff can review
        changes in detection status. ExamSphere stores activity events only. Webcam monitoring has no effect on your score.
      </p>
      <video ref={video} autoPlay playsInline muted aria-label="Live webcam preview"
        hidden={phase !== 'running'} className="w-full max-w-xs rounded-lg bg-slate-950" />
      <p role="status" className="mt-2 text-sm font-medium text-slate-700">{message}</p>
    </Panel>
  )
}
