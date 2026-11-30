import { cleanup, fireEvent, screen, waitFor, within } from '@testing-library/react'
import { afterEach, expect, test, vi } from 'vitest'
import { fakeGateway, renderWithQueries } from '@/test/fakeGateway'
import { me, workspaceId } from '@/test/signedIn'
import { PhasePage } from './PhasePage'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

afterEach(() => {
  cleanup()
  vi.unstubAllGlobals()
})

const registered = { registration: 'Registered', registrationRefusedBecause: null, vendor: 'Anthropic' }
const agent = (id: string, name: string, role: string, model = 'opus') => ({ id, name, role, model, instructions: `${name}'s brief.`, ...registered })
const agents = [
  agent('a1', 'Triager', 'Triager', 'haiku'),
  agent('a2', 'Lead', 'Lead'),
  agent('a3', 'Builder', 'Builder'),
  agent('p1', 'Simplest Planner', 'Planner', 'sonnet'),
  agent('p2', 'Robust Planner', 'Planner'),
  agent('p3', 'Experience Planner', 'Planner'),
  agent('r1', 'Correctness Reviewer', 'Reviewer'),
  agent('r2', 'Standards Reviewer', 'Reviewer', 'sonnet'),
  agent('r3', 'Security Reviewer', 'Reviewer'),
]
const solo = { pattern: 'Solo', panel: [], discussionRounds: null, fixRounds: null }
const demo = {
  id: 'pr1',
  key: 'DEMO',
  name: 'The demo',
  requests: { connectionId: 'c1', repository: 'acme/demo', label: 'sofa', keepsIssueState: false },
  code: { connectionId: 'c1', repositories: ['acme/demo'] },
  phases: [
    { ...solo, name: 'Triage', instructions: 'Pick its Track.', position: 0, castAgentId: 'a1', gate: 'Auto', sandbox: 'ReadOnly' },
    { ...solo, name: 'Spec', instructions: 'Write the spec.', position: 1, castAgentId: 'a2', gate: 'Approve', sandbox: 'ReadOnly' },
    {
      name: 'Plan', instructions: 'Write the plan.', position: 2, pattern: 'Panel', castAgentId: 'a2', gate: 'Approve', sandbox: 'ReadOnly',
      panel: ['p1', 'p2', 'p3'], discussionRounds: 2, fixRounds: null,
    },
    { ...solo, name: 'Implement', instructions: 'Build it.', position: 3, castAgentId: 'a3', gate: 'Auto', sandbox: 'OwnBranch' },
    {
      name: 'Review', instructions: 'Review it.', position: 4, pattern: 'ReviewAndTriage', castAgentId: 'a2', gate: 'Auto',
      sandbox: 'ReadOnlyOnItsBranch', panel: ['r1', 'r2'], discussionRounds: null, fixRounds: 2,
    },
  ],
  agents,
  packageHosts: [],
}
const project = `/api/workspaces/${workspaceId}/projects/DEMO`

function slotNames(form: HTMLElement) {
  return within(within(form).getByRole('list', { name: 'Panel' }))
    .getAllByRole('combobox')
    .map((slot) => (slot as HTMLSelectElement).selectedOptions[0].textContent)
}

async function putBody(requests: Request[]) {
  await waitFor(() => expect(requests.some((request) => request.method === 'PUT')).toBe(true))
  return requests.find((request) => request.method === 'PUT')!.json()
}

test('shows Plan’s cast as slots: the Lead synthesising, each Planner of its Panel, and its Discussion rounds', async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${project}`]: { body: demo } })

  renderWithQueries(<PhasePage projectKey="DEMO" phase="Plan" />)

  const plan = await screen.findByRole('form', { name: 'Plan Phase' })
  expect((within(plan).getByLabelText('Synthesises and revises the plan') as HTMLSelectElement).value).toBe('a2')
  expect(slotNames(plan)).toEqual(['Simplest Planner', 'Robust Planner', 'Experience Planner'])
  expect((within(plan).getByLabelText('Discussion rounds') as HTMLSelectElement).value).toBe('2')
  expect(within(plan).queryByLabelText('Fix rounds')).toBeNull()
  expect(screen.getByRole('link', { name: 'Project DEMO' }).getAttribute('href')).toBe('/projects/DEMO')
})

test('a User lowers Plan’s Planners to two and its Discussion rounds to none', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${project}`]: { body: demo },
    [`PUT ${project}/phases/Plan`]: { body: demo },
  })
  renderWithQueries(<PhasePage projectKey="DEMO" phase="Plan" />)

  const plan = await screen.findByRole('form', { name: 'Plan Phase' })
  fireEvent.click(within(plan).getByRole('button', { name: 'Remove Experience Planner' }))
  fireEvent.change(within(plan).getByLabelText('Discussion rounds'), { target: { value: '0' } })
  fireEvent.click(within(plan).getByRole('button', { name: 'Save Plan' }))

  expect(await putBody(requests)).toEqual({
    castAgentId: 'a2', gate: 'Approve', sandbox: 'ReadOnly', instructions: 'Write the plan.', panel: ['p1', 'p2'], discussionRounds: 0,
  })
})

test('at no Discussion rounds the page says the plan is the Synthesis', async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${project}`]: { body: demo } })
  renderWithQueries(<PhasePage projectKey="DEMO" phase="Plan" />)

  const plan = await screen.findByRole('form', { name: 'Plan Phase' })
  fireEvent.change(within(plan).getByLabelText('Discussion rounds'), { target: { value: '0' } })

  expect(within(plan).getByText('No Discussion: the plan is the Synthesis.')).toBeDefined()
})

test('a Panel keeps at least two Agents, so its last two can’t be removed', async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${project}`]: { body: demo } })
  renderWithQueries(<PhasePage projectKey="DEMO" phase="Plan" />)

  const plan = await screen.findByRole('form', { name: 'Plan Phase' })
  fireEvent.click(within(plan).getByRole('button', { name: 'Remove Robust Planner' }))

  expect(slotNames(plan)).toEqual(['Simplest Planner', 'Experience Planner'])
  expect(within(plan).queryByRole('button', { name: /^Remove/ })).toBeNull()
  expect(within(plan).getByText('A Panel keeps at least two Agents.')).toBeDefined()
})

test('a User swaps a Planner for another of the Project’s Agents', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${project}`]: { body: demo },
    [`PUT ${project}/phases/Plan`]: { body: demo },
  })
  renderWithQueries(<PhasePage projectKey="DEMO" phase="Plan" />)

  const plan = await screen.findByRole('form', { name: 'Plan Phase' })
  fireEvent.click(within(plan).getByRole('button', { name: 'Remove Experience Planner' }))
  fireEvent.change(within(plan).getByLabelText('Planner 2'), { target: { value: 'p3' } })
  fireEvent.click(within(plan).getByRole('button', { name: 'Save Plan' }))

  expect((await putBody(requests)).panel).toEqual(['p1', 'p3'])
})

test('a User adds the Security Reviewer to Review’s Panel and gives it three fix rounds', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${project}`]: { body: demo },
    [`PUT ${project}/phases/Review`]: { body: demo },
  })
  renderWithQueries(<PhasePage projectKey="DEMO" phase="Review" />)

  const review = await screen.findByRole('form', { name: 'Review Phase' })
  expect((within(review).getByLabelText('Triages the Findings') as HTMLSelectElement).value).toBe('a2')
  expect(within(review).queryByLabelText('Discussion rounds')).toBeNull()
  const adding = within(review).getByLabelText('Add to the Panel') as HTMLSelectElement
  expect(Array.from(adding.options).map((option) => option.textContent)).toEqual(['Security Reviewer'])
  fireEvent.click(within(review).getByRole('button', { name: 'Add' }))
  fireEvent.change(within(review).getByLabelText('Fix rounds'), { target: { value: '3' } })
  fireEvent.click(within(review).getByRole('button', { name: 'Save Review' }))

  expect(await putBody(requests)).toEqual({
    castAgentId: 'a2', gate: 'Auto', sandbox: 'ReadOnlyOnItsBranch', instructions: 'Review it.', panel: ['r1', 'r2', 'r3'], fixRounds: 3,
  })
})

test('a User recasts a Solo Phase and changes its Gate', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${project}`]: { body: demo },
    [`PUT ${project}/phases/Spec`]: { body: demo },
  })
  renderWithQueries(<PhasePage projectKey="DEMO" phase="Spec" />)

  const spec = await screen.findByRole('form', { name: 'Spec Phase' })
  expect(within(spec).queryByRole('list', { name: 'Panel' })).toBeNull()
  fireEvent.change(within(spec).getByLabelText('Agent'), { target: { value: 'a3' } })
  fireEvent.change(within(spec).getByLabelText('Gate'), { target: { value: 'ReviewAfterwards' } })
  fireEvent.change(within(spec).getByLabelText('Instructions'), { target: { value: 'Write the spec, with a mock-up.' } })
  fireEvent.click(within(spec).getByRole('button', { name: 'Save Spec' }))

  expect(await putBody(requests)).toEqual({
    castAgentId: 'a3', gate: 'ReviewAfterwards', sandbox: 'ReadOnly', instructions: 'Write the spec, with a mock-up.',
  })
})

test('a change Sofa refuses shows why', async () => {
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${project}`]: { body: demo },
    [`PUT ${project}/phases/Plan`]: { status: 400, body: { title: 'A Panel keeps at least two Agents.' } },
  })
  renderWithQueries(<PhasePage projectKey="DEMO" phase="Plan" />)

  const plan = await screen.findByRole('form', { name: 'Plan Phase' })
  fireEvent.change(within(plan).getByLabelText('Discussion rounds'), { target: { value: '1' } })
  fireEvent.click(within(plan).getByRole('button', { name: 'Save Plan' }))

  expect((await within(plan).findByRole('alert')).textContent).toBe('A Panel keeps at least two Agents.')
})

test('a Phase the Project hasn’t says so', async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${project}`]: { body: demo } })
  renderWithQueries(<PhasePage projectKey="DEMO" phase="Integrate" />)

  expect(await screen.findByText('Project DEMO’s Flow has no Integrate Phase.')).toBeDefined()
})
