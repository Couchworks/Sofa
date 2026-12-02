import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, waitFor } from '@testing-library/react'
import type { ReactNode } from 'react'
import { expect, vi } from 'vitest'

type Answer = { status?: number; body?: unknown }
type Routes = Record<string, Answer | ((request: Request) => Answer | Promise<Answer>)>

export function fakeGateway(routes: Routes) {
  const requests: Request[] = []
  const fetch = vi.fn(async (input: Request | string, init?: RequestInit) => {
    const request = typeof input === 'string' ? new Request(new URL(input, window.location.origin), init) : input
    requests.push(request.clone())
    const route = routes[`${request.method} ${new URL(request.url).pathname}`]
    if (!route) return new Response(null, { status: 404 })
    const { status = 200, body } = typeof route === 'function' ? await route(request) : route
    return body === undefined ? new Response(null, { status }) : Response.json(body, { status })
  })
  vi.stubGlobal('fetch', fetch)
  return { requests }
}

export function renderWithQueries(ui: ReactNode) {
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  return render(<QueryClientProvider client={queryClient}>{ui}</QueryClientProvider>)
}

export async function sent(requests: Request[], method: string) {
  await waitFor(() => expect(requests.some((request) => request.method === method)).toBe(true))
  return requests.find((request) => request.method === method)!
}

export async function bodySent(requests: Request[], method: string) {
  return (await sent(requests, method)).json()
}
