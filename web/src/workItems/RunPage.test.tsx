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

const figures = {
  turns: 42,
  durationMs: 252_000,
  cost: 0.9896,
  atApiPrices: true,
  models: [{ model: 'claude-opus-5-5', input: 20, output: 8_000, cacheRead: 900_000, cacheWritten: 60_000 }],
}

test("a finished Run on a subscription shows its turns, duration, tokens by kind and cost at API prices", async () => {
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${api}/runs/run-spec-2`]: { body: named(runDetails('run-spec-2', { figures })) },
    [`GET ${api}/runs/run-spec-2/contribution`]: { body: theSpec },
    [`GET ${api}/runs/run-spec-2/transcript`]: { body: { runId: 'run-spec-2', readUpToLine: 0, entries: [] } },
  })

  renderAt('/runs/run-spec-2')

  const spent = await screen.findByRole('region', { name: 'What the Run spent' })
  expect(within(spent).getByText('≈ $0.99 at API prices')).toBeDefined()
  expect(within(spent).getByText('42')).toBeDefined()
  expect(within(spent).getByText('4 min 12 s')).toBeDefined()
  const opus = within(spent).getByRole('table', { name: 'Tokens of claude-opus-5-5' })
  expect(within(opus).getAllByRole('row').map((row) => row.textContent)).toEqual(['Input20', 'Output8,000', 'Cache read900,000', 'Cache written60,000'])
})

test('a stopped Run says it kept no figures', async () => {
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${api}/runs/run-1`]: { body: named(runDetails('run-1', { state: 'Stopped', outcome: null, why: 'Stopped by a User.', figures: null })) },
    [`GET ${api}/runs/run-1/transcript`]: { body: { runId: 'run-1', readUpToLine: 0, entries: [] } },
  })

  renderAt('/runs/run-1')

  const spent = await screen.findByRole('region', { name: 'What the Run spent' })
  expect(within(spent).getByText('No figures: Claude Code ended this Run without its result.')).toBeDefined()
  expect(within(spent).queryByText(/≈/)).toBeNull()
})

test('a Run’s page names its Level, the vendor and model it started on and its effort, and a waiting one that its model comes when it starts', async () => {
  const started = runDetails('run-openai', { level: 'Easy', pinnedVendor: 'OpenAI', vendor: 'OpenAI', model: 'gpt-6.1-terra', reasoningEffort: 'Low' })
  const waiting = runDetails('run-waiting', { state: 'Waiting', why: 'Every Runner it may spend is at its limit.', vendor: null, model: null, startedAt: null, endedAt: null, outcome: null })
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${api}/runs/run-openai`]: { body: named(started) },
    [`GET ${api}/runs/run-openai/transcript`]: { body: { runId: 'run-openai', readUpToLine: 0, entries: [] } },
    [`GET ${api}/runs/run-waiting`]: { body: named(waiting) },
    [`GET ${api}/runs/run-waiting/transcript`]: { body: { runId: 'run-waiting', readUpToLine: 0, entries: [] } },
  })

  const { unmount } = renderAt('/runs/run-openai')
  const about = await screen.findByLabelText('About the Run')
  expect(within(about).getByText('Easy, pinned to OpenAI')).toBeDefined()
  expect(within(about).getByText('gpt-6.1-terra from OpenAI, at low effort')).toBeDefined()
  unmount()

  renderAt('/runs/run-waiting')
  const aboutWaiting = await screen.findByLabelText('About the Run')
  expect(within(aboutWaiting).getByText('Hard')).toBeDefined()
  expect(within(aboutWaiting).getByText('Chosen when it starts')).toBeDefined()
})

test('a Codex Run’s figures name its vendor and model, and say the cost is Sofa’s estimate from its price table', async () => {
  const onCodex = { turns: 7, durationMs: 95_000, cost: 0.0194, atApiPrices: false, unpriced: false, models: [{ model: 'gpt-6.1-sol', input: 4_000, output: 3_000, cacheRead: 80_000, cacheWritten: 0 }] }
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${api}/runs/run-codex`]: { body: named(runDetails('run-codex', { vendor: 'OpenAI', model: 'gpt-6.1-sol', reasoningEffort: 'Medium', figures: onCodex })) },
    [`GET ${api}/runs/run-codex/contribution`]: { body: theSpec },
    [`GET ${api}/runs/run-codex/transcript`]: { body: { runId: 'run-codex', readUpToLine: 0, entries: [] } },
  })

  renderAt('/runs/run-codex')

  const spent = await screen.findByRole('region', { name: 'What the Run spent' })
  expect(within(spent).getByText('gpt-6.1-sol from OpenAI')).toBeDefined()
  expect(within(spent).getByText('≈ $0.02')).toBeDefined()
  expect(within(spent).getByText('Sofa’s estimate, at the prices of its price table for gpt-6.1-sol; Codex reports only tokens.')).toBeDefined()
})

test('a Run of a model missing from the price table keeps its tokens and says it has no cost', async () => {
  const unpriced = { turns: 3, durationMs: 9_000, cost: 0, atApiPrices: true, unpriced: true, models: [{ model: 'gpt-6.9-nova', input: 400, output: 300, cacheRead: 800, cacheWritten: 0 }] }
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${api}/runs/run-nova`]: { body: named(runDetails('run-nova', { vendor: 'OpenAI', model: 'gpt-6.9-nova', figures: unpriced })) },
    [`GET ${api}/runs/run-nova/contribution`]: { body: theSpec },
    [`GET ${api}/runs/run-nova/transcript`]: { body: { runId: 'run-nova', readUpToLine: 0, entries: [] } },
  })

  renderAt('/runs/run-nova')

  const spent = await screen.findByRole('region', { name: 'What the Run spent' })
  expect(within(spent).getByText('No cost: Sofa’s price table has no price for gpt-6.9-nova, so only its tokens are counted.')).toBeDefined()
  expect(within(spent).queryByText(/≈/)).toBeNull()
  expect(within(spent).getByRole('table', { name: 'Tokens of gpt-6.9-nova' })).toBeDefined()
})
