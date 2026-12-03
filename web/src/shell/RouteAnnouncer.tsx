import { useRouterState } from '@tanstack/react-router'
import { useEffect, useRef, useState } from 'react'

export function RouteAnnouncer() {
  const pathname = useRouterState({ select: (state) => state.location.pathname })
  const [announcement, setAnnouncement] = useState('')
  const first = useRef(true)

  useEffect(() => {
    if (first.current) {
      first.current = false
      return
    }
    const frame = requestAnimationFrame(() => {
      const heading = document.querySelector<HTMLElement>('main h1')
      heading?.focus()
      setAnnouncement(heading?.textContent ?? document.title)
    })
    return () => cancelAnimationFrame(frame)
  }, [pathname])

  return (
    <p aria-live="polite" aria-atomic="true" className="sr-only">
      {announcement}
    </p>
  )
}
