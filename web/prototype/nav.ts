import { useSyncExternalStore } from 'react'

const listeners = new Set<() => void>()

export function go(params: Record<string, string | undefined>, keep: string[] = ['theme', 'width']) {
  const current = new URLSearchParams(location.search)
  const next = new URLSearchParams()
  for (const key of keep) if (current.get(key)) next.set(key, current.get(key)!)
  for (const [key, value] of Object.entries(params)) if (value) next.set(key, value)
  history.pushState(null, '', `?${next}`)
  listeners.forEach((l) => l())
  window.scrollTo(0, 0)
}

export function set(params: Record<string, string | undefined>) {
  const next = new URLSearchParams(location.search)
  for (const [key, value] of Object.entries(params)) value ? next.set(key, value) : next.delete(key)
  history.replaceState(null, '', `?${next}`)
  listeners.forEach((l) => l())
}

window.addEventListener('popstate', () => listeners.forEach((l) => l()))

export function useParams() {
  const search = useSyncExternalStore(
    (l) => (listeners.add(l), () => listeners.delete(l)),
    () => location.search,
  )
  return new URLSearchParams(search)
}

export const href = (params: Record<string, string>) => `?${new URLSearchParams(params)}`
