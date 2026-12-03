import { vi } from 'vitest'
import { installationAnswerOf } from '../../fixtures/installationAnswers'

export function installationGateway() {
  vi.stubGlobal('fetch', async (input: Request | string, init?: RequestInit) => {
    const request = typeof input === 'string' ? new Request(new URL(input, window.location.origin), init) : input
    const { status, body } = installationAnswerOf(new URL(request.url))
    return Response.json(body, { status })
  })
}
