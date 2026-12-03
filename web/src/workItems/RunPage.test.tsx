import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { fakeGateway, sent } from '@/test/fakeGateway'
import { renderAt } from '@/test/renderAt'
import { me } from '@/test/signedIn'
import { api, runDetails, theSpec } from '@/test/workItems'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

const named = (run: Record<string, unknown>) => ({ run, workItemKey: 'DEMO-1', projectKey: 'DEMO', agentName: 'Lead', runnerName: "Ada's subscription" })
const entry = (line: number, text: string) => ({
  line,
  part: 1,
  role: 'Assistant',
  text,
  toolName: null,
  toolInput: null,
  toolInputCut: false,
  toolResult: null,
  toolResultCut: false,
  toolResultLine: null,
  at: '2026-11-28T09:10:00Z',
})

test("a Run's address shows its Contribution with its screenshot, its Brief and its Transcript, and what it ran on", async () => {
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${api}/runs/run-spec-2`]: { body: named(runDetails('run-spec-2')) },
    [`GET ${api}/runs/run-spec-2/contribution`]: { body: theSpec },
    [`GET ${api}/runs/run-spec-2/contribution/attachments/att1`]: { body: 'png' },
    [`GET ${api}/runs/run-spec-2/transcript`]: { body: { runId: 'run-spec-2', readUpToLine: 1, entries: [entry(1, 'I read the Work Item first.')] } },
  })

  renderAt('/runs/run-spec-2')

  expect(await screen.findByRole('heading', { level: 1, name: 'Lead Run in Spec' })).toBeDefined()
  expect(within(screen.getByRole('navigation', { name: 'breadcrumb' })).getByRole('link', { name: 'DEMO-1' }).getAttribute('href')).toBe('/work-items/DEMO-1')
  expect(await screen.findByRole('heading', { name: 'The spec' })).toBeDefined()
  expect((await screen.findByRole('img', { name: 'mock-up.png' })).getAttribute('src')).toMatch(/^data:image\/png;base64,/)
  expect(within(screen.getByLabelText('About the Run')).getByText("Ada's subscription")).toBeDefined()

  fireEvent.click(screen.getByRole('tab', { name: 'Brief' }))
  expect(await screen.findByText('Lead', { selector: 'strong' })).toBeDefined()

  fireEvent.click(screen.getByRole('tab', { name: 'Transcript' }))
  expect(await screen.findByText('I read the Work Item first.')).toBeDefined()
})

test("a running Run's Transcript grows as it goes, and it can be stopped", async () => {
  let reads = 0
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${api}/runs/run-1`]: { body: named(runDetails('run-1', { state: 'Running', outcome: null, endedAt: null })) },
    [`GET ${api}/runs/run-1/transcript`]: () => ({
      body: { runId: 'run-1', readUpToLine: 1, entries: ++reads === 1 ? [entry(1, 'Reading.')] : [entry(1, 'Reading.'), entry(2, 'Writing the spec.')] },
    }),
    [`POST ${api}/runs/run-1/stop`]: { body: runDetails('run-1', { state: 'Stopped' }) },
  })

  renderAt('/runs/run-1')

  expect(await screen.findByText('Reading.')).toBeDefined()
  await waitFor(() => expect(screen.getByText('Writing the spec.')).toBeDefined(), { timeout: 4500 })
  fireEvent.click(screen.getByRole('button', { name: 'Stop' }))
  expect((await sent(requests, 'POST')).url).toContain('/runs/run-1/stop')
})

test('a Run Sofa has no such of says so', async () => {
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${api}/runs/nope`]: { status: 404, body: { title: 'The Workspace has no such Run.', status: 404 } },
  })

  renderAt('/runs/nope')

  expect(await screen.findByText('The Workspace has no such Run.')).toBeDefined()
  expect(screen.getByRole('link', { name: 'Go to Home' })).toBeDefined()
})
