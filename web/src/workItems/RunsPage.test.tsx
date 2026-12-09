import { act, screen, waitFor, within } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { fakeGateway } from '@/test/fakeGateway'
import { liveServer } from '@/test/liveServer'
import { renderAt } from '@/test/renderAt'
import { choose } from '@/test/choose'
import { me } from '@/test/signedIn'
import { api, runDetails } from '@/test/workItems'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

const named = (id: string, run: Record<string, unknown>, workItemKey: string | null, runnerName: string | null) => ({
  run: runDetails(id, run),
  workItemKey,
  projectKey: workItemKey?.split('-')[0] ?? null,
  agentName: 'Builder',
  runnerName,
})

const runs = [
  named('r1', { state: 'Waiting', why: 'Every Runner it may spend is at its limit.', outcome: null, startedAt: null }, 'WEB-11', null),
  named('r2', { state: 'Finished', phase: 'Implement' }, 'DOTNET-2', "Ada's subscription"),
]

async function runsTableListing(listed: unknown[]) {
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${api}/runs`]: { body: listed } })
  renderAt('/runs')
  const table = await screen.findByRole('table', { name: 'Runs' })
  return { table, headers: within(table).getAllByRole('columnheader').map((header) => header.textContent) }
}

const statesAskedFor = (requests: Request[]) => new URL(requests.filter((request) => new URL(request.url).pathname === `${api}/runs`).at(-1)!.url).searchParams.getAll('state')

test('the Runs list shows each Run with its Work Item, state and why, and Runner, each linking to its page', async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${api}/runs`]: { body: runs } })

  renderAt('/runs')

  const table = await screen.findByRole('table', { name: 'Runs' })
  const [waiting, finished] = within(table).getAllByRole('row').slice(1)
  expect(within(waiting).getByRole('link', { name: 'Builder in Spec' }).getAttribute('href')).toBe('/runs/r1')
  expect(within(waiting).getByRole('link', { name: 'WEB-11' }).getAttribute('href')).toBe('/work-items/WEB-11')
  expect(within(waiting).getByText('Every Runner it may spend is at its limit.')).toBeDefined()
  expect(within(finished).getByText("Ada's subscription")).toBeDefined()
})

test('the Runs list names the model each Run started on and its vendor', async () => {
  const onOpenAi = named('r3', { state: 'Finished', vendor: 'OpenAI', model: 'gpt-6-astra', reasoningEffort: 'High' }, 'WEB-12', 'Engines’ OpenAI key')
  const { table, headers } = await runsTableListing([{ ...runs[0], run: { ...runs[0].run, vendor: null, model: null } }, onOpenAi])

  expect(headers).toContain('Model')
  const [waiting, started] = within(table).getAllByRole('row').slice(1)
  expect(within(started).getByText('gpt-6-astra')).toBeDefined()
  expect(within(started).getByText('OpenAI')).toBeDefined()
  expect(within(waiting).getByText('Not started')).toBeDefined()
})

test('the Runs list shows what each ended Run cost and its tokens, and nothing for a Run with no figures', async () => {
  const spent = { turns: 9, durationMs: 60_000, cost: 0.4492, atApiPrices: true, models: [{ model: 'claude-opus-5-5', input: 10, output: 2_000, cacheRead: 300_000, cacheWritten: 40_000 }] }
  const { table, headers } = await runsTableListing([runs[0], named('r2', { state: 'Finished', phase: 'Plan', figures: spent }, 'DOTNET-2', "Ada's subscription")])

  expect(headers).toContain('Cost')
  const [waiting, finished] = within(table).getAllByRole('row').slice(1)
  expect(within(finished).getByText('≈ $0.45')).toBeDefined()
  expect(within(finished).getByText('at API prices')).toBeDefined()
  expect(within(finished).getByText('342K')).toBeDefined()
  expect(within(waiting).queryByText(/≈/)).toBeNull()
})

test('the Runs list says a Run of a model missing from the price table has no price, and keeps its tokens', async () => {
  const unpriced = { turns: 3, durationMs: 9_000, cost: 0, atApiPrices: false, unpriced: true, models: [{ model: 'gpt-6.9-nova', input: 400, output: 300, cacheRead: 800, cacheWritten: 0 }] }
  const { table } = await runsTableListing([named('r4', { state: 'Finished', vendor: 'OpenAI', model: 'gpt-6.9-nova', figures: unpriced }, 'WEB-13', 'Engines’ OpenAI key')])

  const run = within(table).getAllByRole('row')[1]
  expect(within(run).getByText('No price')).toBeDefined()
  expect(within(run).queryByText(/≈/)).toBeNull()
  expect(within(run).getByText('1.5K')).toBeDefined()
})

test('a state chosen goes into the address and asks for only those Runs; a Project keeps only its Runs', async () => {
  const { requests } = fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${api}/runs`]: { body: runs } })
  const { router } = renderAt('/runs')
  await screen.findByRole('table', { name: 'Runs' })

  await choose(screen.getByLabelText('State'), 'Waiting or running')
  await waitFor(() => expect(router.state.location.search).toEqual({ state: 'underWay' }))
  await waitFor(() => expect(statesAskedFor(requests)).toEqual(['Waiting', 'Running']))

  await choose(screen.getByLabelText('Project'), 'DOTNET')
  await waitFor(() => expect(within(screen.getByRole('table', { name: 'Runs' })).getAllByRole('row')).toHaveLength(2))
  expect(screen.getByRole('link', { name: 'DOTNET-2' })).toBeDefined()
})

test('the Runs list changes as Runs do, over the live connection', async () => {
  let reads = 0
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${api}/runs`]: () => ({ body: ++reads === 1 ? runs : [named('r1', { state: 'Running', outcome: null }, 'WEB-11', null), runs[1]] }) })
  renderAt('/runs')
  await screen.findByText('Every Runner it may spend is at its limit.')

  act(() => liveServer.say('runChanged', { runId: 'r1', workItemId: 'w1', state: 'Running' }))

  await waitFor(() => expect(screen.queryByText('Every Runner it may spend is at its limit.')).toBeNull())
})
