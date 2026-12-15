import { useEffect } from 'react'
import { apiRequest } from '../lib/api.js'

export function useExamMonitoring(attemptId, token, active, onActivity) {
  useEffect(() => {
    if (!attemptId || !token || !active) return undefined

    const record = (eventType) => {
      onActivity?.(eventType)
      apiRequest(`/attempts/${attemptId}/activity`, {
        token,
        method: 'POST',
        body: { eventType, warningShown: true },
      }).catch(() => {})
    }

    const onVisibilityChange = () => {
      if (document.visibilityState === 'hidden') record('TabHidden')
    }
    const onBlur = () => record('WindowBlurred')
    const onCopy = () => record('CopyAttempted')
    const onPaste = () => record('PasteAttempted')
    const onContextMenu = () => record('ContextMenuOpened')
    let wasFullscreen = Boolean(document.fullscreenElement)
    const onFullscreenChange = () => {
      const isFullscreen = Boolean(document.fullscreenElement)
      if (wasFullscreen && !isFullscreen) record('FullscreenExited')
      wasFullscreen = isFullscreen
    }

    document.addEventListener('visibilitychange', onVisibilityChange)
    document.addEventListener('copy', onCopy)
    document.addEventListener('paste', onPaste)
    document.addEventListener('contextmenu', onContextMenu)
    document.addEventListener('fullscreenchange', onFullscreenChange)
    window.addEventListener('blur', onBlur)
    return () => {
      document.removeEventListener('visibilitychange', onVisibilityChange)
      document.removeEventListener('copy', onCopy)
      document.removeEventListener('paste', onPaste)
      document.removeEventListener('contextmenu', onContextMenu)
      document.removeEventListener('fullscreenchange', onFullscreenChange)
      window.removeEventListener('blur', onBlur)
    }
  }, [attemptId, token, active, onActivity])
}
