import { cleanup } from '@testing-library/react'
import { afterEach, vi } from 'vitest'

vi.mock('@microsoft/signalr', async () => (await import('./liveServer')).fakeSignalR)

afterEach(() => {
  cleanup()
  vi.unstubAllGlobals()
})

Object.defineProperty(window, 'matchMedia', {
  writable: true,
  value: (query: string) => ({
    matches: false,
    media: query,
    onchange: null,
    addEventListener: () => {},
    removeEventListener: () => {},
    addListener: () => {},
    removeListener: () => {},
    dispatchEvent: () => false,
  }),
})
