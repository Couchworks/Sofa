import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import { afterEach, beforeEach, expect, test, vi } from 'vitest'
import { choose, chosenIn, optionsOf } from '@/test/choose'
import { fakeGateway } from '@/test/fakeGateway'
import { renderAt } from '@/test/renderAt'
import { me } from '@/test/signedIn'
import { api } from '@/test/workItems'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

beforeEach(() => vi.useFakeTimers({ toFake: ['Date'], now: new Date('2026-12-07T12:00:00Z') }))
afterEach(() => vi.useRealTimers())

const figures = (runs: number, runsWithoutFigures: number, cost: number, more: Record<string, number> = {}) => ({
  runs,
  runsWithoutFigures,
  durationMs: 600_000,
  inputTokens: 10,
  outputTokens: 2_000,
  cacheReadTokens: 300_000,
  cacheWrittenTokens: 40_000,
  cost,
  screenshots: 0,
  previewsOpened: 0,
  ...more,
})

const byProject = {
  from: '2026-12-01',
  to: '2026-12-31',
  by: 'Project',
  rows: [
    { id: 'p1', name: 'WEB', figures: figures(12, 3, 4.5, { screenshots: 6, previewsOpened: 2 }) },
    { id: 'p2', name: 'DOTNET', figures: figures(5, 0, 1.25) },
  ],
  total: figures(17, 3, 5.75, { screenshots: 6, previewsOpened: 2 }),
}

const askedFor = (requests: Request[]) => {
  const asked = new URL(requests.filter((request) => new URL(request.url).pathname === `${api}/usage`).at(-1)!.url).searchParams
  return { from: asked.get('from'), to: asked.get('to'), by: asked.get('by') }
}

function showing(isAdmin = false) {
  return fakeGateway({ 'GET /api/me': { body: me(isAdmin) }, [`GET ${api}/usage`]: { body: byProject } })
}

test('the Usage page shows this month by Project, each row with its figures, and their total', async () => {
  const { requests } = showing()

  renderAt('/usage')

  const table = await screen.findByRole('table', { name: 'Usage by Project' })
  expect(askedFor(requests)).toEqual({ from: '2026-12-01', to: '2026-12-31', by: 'Project' })
  expect(within(table).getAllByRole('columnheader').map((header) => header.textContent)).toEqual(
    expect.arrayContaining(['Project', 'Runs', 'Duration', 'Input', 'Output', 'Cache read', 'Cache written', 'Cost', 'Screenshots', 'Previews opened']),
  )
  const web = within(table).getByRole('row', { name: /^WEB/ })
  expect(within(web).getByText('≈ $4.50')).toBeDefined()
  expect(within(web).getByText('12')).toBeDefined()
  expect(within(web).getByText('2')).toBeDefined()
  const total = within(table).getByRole('row', { name: /^Total/ })
  expect(within(total).getByText('≈ $5.75')).toBeDefined()
  expect(within(total).getByText('17')).toBeDefined()
})

test('Runs that kept no figures are said so, as those from before Usage was counted', async () => {
  showing()

  renderAt('/usage')

  expect(await screen.findByText(/3 of these 17 Runs kept no figures/)).toBeDefined()
  expect(screen.getByText(/ended before Sofa counted what Runs spend, or without their agent’s result/)).toBeDefined()
})

test('a breakdown and a month chosen go into the address and ask for them', async () => {
  const { requests } = showing()
  const { router } = renderAt('/usage')
  await screen.findByRole('table', { name: 'Usage by Project' })

  await choose(screen.getByLabelText('Breakdown'), 'Agent')
  await waitFor(() => expect(router.state.location.search).toEqual({ by: 'agent' }))
  await waitFor(() => expect(askedFor(requests).by).toBe('Agent'))

  await choose(screen.getByLabelText('Period'), 'November 2026')
  await waitFor(() => expect(router.state.location.search).toEqual({ by: 'agent', month: '2026-11' }))
  await waitFor(() => expect(askedFor(requests)).toEqual({ from: '2026-11-01', to: '2026-11-30', by: 'Agent' }))
})

test('a range in the address asks for that range, and its days change it', async () => {
  const { requests } = showing()
  const { router } = renderAt('/usage?from=2026-12-01&to=2026-12-07&by=runner')
  await screen.findByRole('table', { name: 'Usage by Project' })

  expect(askedFor(requests)).toEqual({ from: '2026-12-01', to: '2026-12-07', by: 'Runner' })
  expect(chosenIn(screen.getByLabelText('Period'))).toBe('A range of days')
  fireEvent.change(screen.getByLabelText('To'), { target: { value: '2026-12-05' } })

  await waitFor(() => expect(router.state.location.search).toEqual({ from: '2026-12-01', to: '2026-12-05', by: 'runner' }))
})

test('choosing a range starts it from the month shown', async () => {
  showing()
  const { router } = renderAt('/usage?month=2026-11')
  await screen.findByRole('table', { name: 'Usage by Project' })

  await choose(screen.getByLabelText('Period'), 'A range of days')

  await waitFor(() => expect(router.state.location.search).toEqual({ from: '2026-11-01', to: '2026-11-30' }))
})

test('only an Admin is offered a breakdown by Team', async () => {
  showing(false)
  const { unmount } = renderAt('/usage')
  await screen.findByRole('table', { name: 'Usage by Project' })
  expect(await optionsOf(screen.getByLabelText('Breakdown'))).toEqual(['Project', 'Agent', 'Runner', 'Vendor', 'Model'])
  unmount()

  showing(true)
  renderAt('/usage')
  await screen.findByRole('table', { name: 'Usage by Project' })
  expect(await optionsOf(screen.getByLabelText('Breakdown'))).toEqual(['Project', 'Agent', 'Runner', 'Team', 'Vendor', 'Model'])
})

test('a period with no Usage says so', async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${api}/usage`]: { body: { ...byProject, rows: [], total: figures(0, 0, 0) } } })

  renderAt('/usage')

  expect(await screen.findByText('Nothing was counted in this period.')).toBeDefined()
})

test('the sidebar links to the Usage page', async () => {
  showing()

  renderAt('/usage')

  const sofa = await screen.findByRole('navigation', { name: 'Sofa' })
  expect(within(sofa).getByRole('link', { name: 'Usage' }).getAttribute('href')).toBe('/usage')
})

test('by model each row is a model a Run started on, and Runs of a model with no price are said so', async () => {
  const byModel = {
    from: '2026-12-01',
    to: '2026-12-31',
    by: 'Model',
    rows: [
      { id: null, name: 'opus', figures: figures(9, 0, 4.5) },
      { id: null, name: 'gpt-6.9-nova', figures: figures(2, 0, 0, { runsWithoutPrice: 2 }) },
    ],
    total: figures(11, 0, 4.5, { runsWithoutPrice: 2 }),
  }
  const { requests } = fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${api}/usage`]: { body: byModel } })

  renderAt('/usage?by=model')

  const table = await screen.findByRole('table', { name: 'Usage by Model' })
  expect(askedFor(requests).by).toBe('Model')
  expect(within(within(table).getByRole('row', { name: /^gpt-6\.9-nova/ })).getByText('No price')).toBeDefined()
  expect(within(within(table).getByRole('row', { name: /^opus/ })).getByText('≈ $4.50')).toBeDefined()
  expect(screen.getByText(/2 of these 11 Runs counted no cost: Sofa’s price table has no price for their model/)).toBeDefined()
})

test('costs are said to be the agent’s own estimates or Sofa’s from its price table', async () => {
  showing()

  renderAt('/usage?by=vendor')

  expect(await screen.findByText(/estimates of each Run’s agent, or of Sofa from its price table where the agent gives none/)).toBeDefined()
})
