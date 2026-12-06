import { renderAt } from '@/test/renderAt'
import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { fakeGateway } from '@/test/fakeGateway'
import { me } from '@/test/signedIn'
import { aProposal, decision } from '@/test/proposals'
import { api, awaitingASplitPlan, demoProject, project, theSpec, userNames, workItemApi } from '@/test/workItems'
import type { components } from '@/api/schema'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

type Proposal = components['schemas']['ProposalDetails']

const inTheBrowser = aProposal('p1', { waitsAtTheGate: true })
const named = aProposal('p2', { place: 2, decision: decision('A saved filter is named by the User'), waitsAtTheGate: true })
const approval = `${workItemApi}/phases/Plan/approval`

function gateway(proposalsOfTheWorkItem: Proposal[]) {
  return fakeGateway({
    [`GET ${workItemApi}/proposals`]: { body: proposalsOfTheWorkItem },
    [`GET ${workItemApi}`]: { body: awaitingASplitPlan },
    [`GET ${api}/user-names`]: { body: userNames },
    [`GET ${project}`]: { body: demoProject },
    'GET /api/me': { body: me(false) },
    [`GET ${api}/runs/run-synthesis/contribution`]: { body: { ...theSpec, attachments: [] } },
    [`GET ${api}/runs/run-synthesis/proposals`]: { body: proposalsOfTheWorkItem },
    [`POST ${approval}`]: { body: { ...awaitingASplitPlan, state: 'Running', waiting: null } },
    [`POST ${api}/proposals/p2/acceptance`]: { body: { ...named, state: 'Accepted', edited: true } },
  })
}

async function postedTo(requests: Request[], path: string) {
  await waitFor(() => expect(requests.some((request) => request.method === 'POST' && new URL(request.url).pathname === path)).toBe(true))
  return requests.find((request) => request.method === 'POST' && new URL(request.url).pathname === path)!
}

async function theGate() {
  return screen.findByRole('list', { name: 'Proposals at the Gate' })
}

async function atTheGate(proposalsOfTheWorkItem: Proposal[]) {
  const { requests } = gateway(proposalsOfTheWorkItem)
  renderAt('/work-items/DEMO-1')
  await theGate()
  return requests
}

async function approvingThePlan(requests: Request[]) {
  fireEvent.click(screen.getByRole('button', { name: 'Approve the Plan' }))
  return postedTo(requests, approval)
}

async function editing(heading: string) {
  fireEvent.click(screen.getByRole('button', { name: `Edit ${heading}` }))
  return screen.findByRole('form', { name: `Edit ${heading}` })
}

test('the plan’s Gate lists the proposals waiting at it, each ticked, and the plan beneath doesn’t list them again', async () => {
  const accepted = aProposal('p3', { place: 3, decision: decision('Filters show their count'), state: 'Accepted', edited: true })
  gateway([aProposal('p0', { runId: 'run-spec-2', phase: 'Spec', decision: null, term: { name: 'Filter', definition: 'A choice.', avoid: null, section: 'Language' } }), inTheBrowser, named, accepted])

  renderAt('/work-items/DEMO-1/plan')
  const gate = await theGate()
  const items = within(gate).getAllByRole('listitem').filter((item) => item.parentElement === gate)

  expect(items).toHaveLength(3)
  expect((screen.getByRole('checkbox', { name: 'Decision: Saved filters live in the browser’s storage' }) as HTMLInputElement).checked).toBe(true)
  expect((screen.getByRole('checkbox', { name: 'Decision: A saved filter is named by the User' }) as HTMLInputElement).checked).toBe(true)
  expect(within(items[0]).getByText('A User saves a filter to pick it again.')).toBeDefined()
  expect(within(items[2]).queryByRole('checkbox')).toBeNull()
  expect(within(items[2]).getByText('Accepted, edited')).toBeDefined()
  expect(screen.getByText(/Any you untick wait in the Inbox/)).toBeDefined()
  await screen.findByText('Outcome: specified')
  expect(screen.queryAllByRole('list', { name: 'Proposed for the Project’s Knowledge' })).toHaveLength(0)
})

test('approving the plan with every proposal ticked holds none back', async () => {
  const requests = await atTheGate([inTheBrowser, named])

  const approved = await approvingThePlan(requests)

  expect(approved.headers.get('content-type')).toBe('application/json')
  expect(await approved.json()).toEqual({ heldBack: [] })
})

test('a proposal unticked is held back when the plan is approved', async () => {
  const requests = await atTheGate([inTheBrowser, named])

  fireEvent.click(screen.getByRole('checkbox', { name: 'Decision: A saved filter is named by the User' }))

  expect(await (await approvingThePlan(requests)).json()).toEqual({ heldBack: ['p2'] })
})

test('a proposal edited at the Gate is accepted on its own, as edited, and held back from the plan’s approval', async () => {
  const requests = await atTheGate([inTheBrowser, named])

  const editor = await editing('Decision: A saved filter is named by the User')
  fireEvent.change(within(editor).getByLabelText('Decision'), { target: { value: 'Saving a filter names it after its values; the User may rename it.' } })
  fireEvent.click(within(editor).getByRole('button', { name: 'Accept as edited' }))

  expect(await (await postedTo(requests, `${api}/proposals/p2/acceptance`)).json()).toEqual({
    decision: { ...decision('A saved filter is named by the User'), decision: 'Saving a filter names it after its values; the User may rename it.', supersedes: null },
    term: null,
  })
  await waitFor(() => expect(screen.queryByRole('form', { name: /^Edit / })).toBeNull())
  expect(await (await approvingThePlan(requests)).json()).toEqual({ heldBack: ['p2'] })
})

test('an edit missing a field is not sent', async () => {
  const requests = await atTheGate([inTheBrowser])

  const editor = await editing('Decision: Saved filters live in the browser’s storage')
  fireEvent.change(within(editor).getByLabelText('Title'), { target: { value: ' ' } })
  fireEvent.click(within(editor).getByRole('button', { name: 'Accept as edited' }))

  expect(await within(editor).findByText('Give it its title.')).toBeDefined()
  expect(requests.some((request) => request.method === 'POST')).toBe(false)
})
