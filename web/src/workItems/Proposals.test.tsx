import { renderAt } from '@/test/renderAt'
import { screen, within } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { fakeGateway } from '@/test/fakeGateway'
import { me } from '@/test/signedIn'
import { api, awaitingASplitPlan, demoProject, project, theSpec, userNames, workItemApi } from '@/test/workItems'
import type { components } from '@/api/schema'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

type Proposal = components['schemas']['ProposalDetails']

const proposed = {
  workItemId: 'w1',
  workItemKey: 'DEMO-1',
  runId: 'run-synthesis',
  phase: 'Plan',
  term: null,
  reason: null,
  pullRequestUrl: null,
  proposedAt: '2026-11-28T09:30:00Z',
} as const

const decision = (title: string) => ({
  title,
  context: 'A User saves a filter to pick it again.',
  decision: `${title}.`,
  consideredOptions: '- A table on the server',
  consequences: '- It stays on its device',
})

const proposals: Proposal[] = [
  { ...proposed, id: 'p1', place: 1, decision: decision('Saved filters live in the browser’s storage'), state: 'Proposed' },
  {
    ...proposed,
    id: 'p2',
    place: 2,
    decision: decision('A saved filter is named by the User'),
    state: 'Rejected',
    reason: 'A name is asked only once two are saved.',
  },
  {
    ...proposed,
    id: 'p3',
    place: 3,
    decision: null,
    term: { name: 'Saved filter', definition: 'A Filter a User named to pick again.', avoid: ['bookmark', 'preset'], section: 'Language' },
    state: 'Published',
    pullRequestUrl: 'https://github.com/acme/demo/pull/41',
  },
]

function gateway(proposalsOfThePlan: unknown) {
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${project}`]: { body: demoProject },
    [`GET ${api}/user-names`]: { body: userNames },
    [`GET ${workItemApi}`]: { body: awaitingASplitPlan },
    [`GET ${api}/runs/run-synthesis/contribution`]: { body: { ...theSpec, attachments: [] } },
    ...(proposalsOfThePlan === undefined ? {} : { [`GET ${api}/runs/run-synthesis/proposals`]: { body: proposalsOfThePlan } }),
  })
}

test('the plan shows the decisions and Terms it proposed under its Contribution, each with its state, any reason and its pull request', async () => {
  gateway(proposals)

  renderAt('/work-items/DEMO-1/plan')
  const plan = await screen.findByRole('region', { name: 'The plan' })
  const list = await within(plan).findByRole('list', { name: 'Proposed for the Project’s Knowledge' })
  const items = within(list).getAllByRole('listitem')

  expect(items.map((item) => within(item).getByRole('heading').textContent)).toEqual([
    'Decision: Saved filters live in the browser’s storage',
    'Decision: A saved filter is named by the User',
    'Term: Saved filter',
  ])
  expect(within(items[0]).getByText('Proposed')).toBeDefined()
  expect(within(items[0]).getByText('Saved filters live in the browser’s storage.')).toBeDefined()
  expect(within(items[1]).getByText('Rejected')).toBeDefined()
  expect(within(items[1]).getByText('A name is asked only once two are saved.')).toBeDefined()
  expect(within(items[2]).getByText('Published')).toBeDefined()
  expect(within(items[2]).getByText('A Filter a User named to pick again.')).toBeDefined()
  expect(within(items[2]).getByText('Avoid: bookmark, preset')).toBeDefined()
  expect(within(items[2]).getByRole('link', { name: 'acme/demo#41' }).getAttribute('href')).toBe('https://github.com/acme/demo/pull/41')
})

test('a Contribution that proposed nothing, or whose proposals Sofa couldn’t read, shows no proposals', async () => {
  gateway([])

  renderAt('/work-items/DEMO-1/plan')
  const plan = await screen.findByRole('region', { name: 'The plan' })
  await within(plan).findByText('Outcome: specified')

  expect(within(plan).queryByRole('list', { name: 'Proposed for the Project’s Knowledge' })).toBeNull()
})
