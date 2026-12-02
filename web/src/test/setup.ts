import { cleanup } from '@testing-library/react'
import { afterEach, vi } from 'vitest'

vi.mock('@microsoft/signalr', async () => (await import('./liveServer')).fakeSignalR)

afterEach(() => {
  cleanup()
  vi.unstubAllGlobals()
})
