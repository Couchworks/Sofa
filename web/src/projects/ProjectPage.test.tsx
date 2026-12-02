import { act, fireEvent, screen, within } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { bodySent, fakeGateway, renderWithQueries, sent } from '@/test/fakeGateway'
import { liveServer } from '@/test/liveServer'
import { me, workspaceId } from '@/test/signedIn'
import { ProjectPage } from './ProjectPage'
import { aConnectionReaching, theDefaultFlowWithItsPlanBy, theDemo } from '@/test/projects'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

const registered = { registration: 'Registered', registrationRefusedBecause: null }
const triager = { id: 'a1', name: 'Triager', role: 'Triager', instructions: 'Triage it.', vendor: 'Anthropic', model: 'haiku', ...registered }
const lead = { id: 'a2', name: 'Lead', role: 'Lead', instructions: 'Spec and plan it.', vendor: 'Anthropic', model: 'opus', ...registered }
const builder = { id: 'a3', name: 'Builder', role: 'Builder', instructions: 'Build it.', vendor: 'Anthropic', model: 'opus', ...registered }
const simplest = { id: 'p1', name: 'Simplest Planner', role: 'Planner', instructions: 'Keep it simple.', vendor: 'Anthropic', model: 'sonnet', ...registered }
const robust = { id: 'p2', name: 'Robust Planner', role: 'Planner', instructions: 'Make it hold.', vendor: 'Anthropic', model: 'opus', ...registered }
const demo = {
  id: 'p1',
  ...theDemo,
  phases: theDefaultFlowWithItsPlanBy(['p1', 'p2'], 0),
  agents: [triager, lead, builder, simplest, robust],
  packageHosts: [],
}
const project = `/api/workspaces/${workspaceId}/projects/DEMO`

test('shows the Project’s bindings, its Flow in order with each Phase’s cast and limits, linking to its page, and its Agents', async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${project}`]: { body: demo } })

  renderWithQueries(<ProjectPage projectKey="DEMO" />)

  expect(await screen.findByText('The demo')).toBeDefined()
  expect(screen.getByText(/issues in acme\/demo labelled/)).toBeDefined()
  const flow = screen.getByRole('list', { name: 'Flow' })
  const phases = within(flow).getAllByRole('link')
  expect(phases.map((phase) => phase.textContent)).toEqual(['Triage', 'Spec', 'Plan', 'Implement'])
  expect(phases[2].getAttribute('href')).toBe('/projects/DEMO/phases/Plan')
  const plan = within(flow).getAllByRole('listitem')[2]
  expect(plan.textContent).toContain('Lead, with Simplest Planner and Robust Planner')
  expect(plan.textContent).toContain('no Discussion rounds')
  expect(within(flow).getAllByRole('listitem')[3].textContent).toContain('Pushes to its own branch')
  expect(screen.getAllByRole('form', { name: /Agent$/ })).toHaveLength(5)
})

test('a User with Write changes the Lead’s model', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${project}`]: { body: demo },
    [`PUT ${project}/agents/a2`]: { body: { ...demo, agents: [triager, { ...lead, model: 'sonnet' }, builder] } },
  })
  renderWithQueries(<ProjectPage projectKey="DEMO" />)

  const leadForm = await screen.findByRole('form', { name: 'Lead Agent' })
  fireEvent.change(within(leadForm).getByLabelText('Model'), { target: { value: 'sonnet' } })
  fireEvent.click(within(leadForm).getByRole('button', { name: 'Save Lead' }))

  const put = (await sent(requests, 'PUT'))
  expect(await put.json()).toEqual({ role: 'Lead', instructions: 'Spec and plan it.', vendor: 'Anthropic', model: 'sonnet' })
})

test('only an Admin is offered to change the binding', async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${project}`]: { body: demo } })
  renderWithQueries(<ProjectPage projectKey="DEMO" />)

  await screen.findByText('The demo')

  expect(screen.queryByRole('button', { name: 'Change binding' })).toBeNull()
})

test('an Admin changes the binding to more Repositories the Connection reaches', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(true) },
    [`GET ${project}`]: { body: demo },
    ...aConnectionReaching('acme/demo', 'acme/web'),
    [`PUT ${project}/binding`]: { body: demo },
  })
  renderWithQueries(<ProjectPage projectKey="DEMO" />)

  fireEvent.click(await screen.findByRole('button', { name: 'Change binding' }))
  fireEvent.click(await screen.findByLabelText('acme/web'))
  fireEvent.click(screen.getByRole('button', { name: 'Save binding' }))

  expect(await bodySent(requests, 'PUT')).toEqual({
    connectionId: 'c1', requestRepository: 'acme/demo', label: 'sofa', codeRepositories: ['acme/demo', 'acme/web'], keepsIssueState: false,
  })
})

test('an Agent Identity refused shows as not registered with the reason, and Retry asks Identity again', async () => {
  const refusedLead = { ...lead, registration: 'Refused', registrationRefusedBecause: 'Another Agent already has that id.' }
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${project}`]: { body: { ...demo, agents: [triager, refusedLead, builder] } },
    [`POST ${project}/agents/a2/registration`]: { body: { ...demo, agents: [triager, { ...lead, registration: 'Pending' }, builder] } },
  })
  renderWithQueries(<ProjectPage projectKey="DEMO" />)

  const leadForm = await screen.findByRole('form', { name: 'Lead Agent' })
  expect(within(leadForm).getByText('Not registered')).toBeDefined()
  expect(within(leadForm).getByText('Another Agent already has that id.')).toBeDefined()
  expect(within(screen.getByRole('form', { name: 'Builder Agent' })).queryByText('Not registered')).toBeNull()
  fireEvent.click(within(leadForm).getByRole('button', { name: 'Retry' }))

  expect((await sent(requests, 'POST')).url).toContain('/projects/DEMO/agents/a2/registration')
})

test('an Admin turns on keeping the issue’s state', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(true) },
    [`GET ${project}`]: { body: demo },
    ...aConnectionReaching('acme/demo'),
    [`PUT ${project}/binding`]: { body: { ...demo, requests: { ...demo.requests, keepsIssueState: true } } },
  })
  renderWithQueries(<ProjectPage projectKey="DEMO" />)

  expect(await screen.findByText('left alone')).toBeDefined()
  fireEvent.click(await screen.findByRole('button', { name: 'Change binding' }))
  fireEvent.click(await screen.findByRole('checkbox', { name: /Keep the issue's state/ }))
  fireEvent.click(screen.getByRole('button', { name: 'Save binding' }))

  expect((await bodySent(requests, 'PUT')).keepsIssueState).toBe(true)
})

test('an Admin lists the hosts Implement may download packages from beside npm’s, NuGet’s and PyPI’s', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(true) },
    [`GET ${project}`]: { body: demo },
    [`PUT ${project}/package-hosts`]: { body: { ...demo, packageHosts: ['npm.pkg.github.com', 'pkgs.example.com'] } },
  })
  renderWithQueries(<ProjectPage projectKey="DEMO" />)

  const card = await screen.findByRole('region', { name: 'Package hosts' })
  expect(within(card).getByText(/registry\.npmjs\.org/)).toBeDefined()
  fireEvent.click(within(card).getByRole('button', { name: 'Change package hosts' }))
  fireEvent.change(within(card).getByLabelText('Hosts, one a line'), { target: { value: ' npm.pkg.github.com \n\npkgs.example.com\n' } })
  fireEvent.click(within(card).getByRole('button', { name: 'Save package hosts' }))

  expect((await bodySent(requests, 'PUT')).hosts).toEqual(['npm.pkg.github.com', 'pkgs.example.com'])
})

test('a User who is no Admin sees the package hosts but can’t change them', async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${project}`]: { body: { ...demo, packageHosts: ['pkgs.example.com'] } } })
  renderWithQueries(<ProjectPage projectKey="DEMO" />)

  const card = await screen.findByRole('region', { name: 'Package hosts' })
  expect(within(card).getByText('pkgs.example.com')).toBeDefined()
  expect(within(card).queryByRole('button', { name: 'Change package hosts' })).toBeNull()
})

const workItems = [
  {
    key: 'DEMO-2',
    title: 'Something from outside',
    requestId: 'r2',
    request: { repository: 'acme/demo', number: 20, url: 'https://github.com/acme/demo/issues/20' },
    delegatedBy: null,
    openedAt: '2026-11-27T13:00:00Z',
    state: 'AwaitsDelegation',
    phase: null,
    track: null,
  },
  {
    key: 'DEMO-1',
    title: 'Add a dark mode toggle',
    requestId: 'r1',
    request: { repository: 'acme/demo', number: 12, url: 'https://github.com/acme/demo/issues/12' },
    delegatedBy: { userId: 'u1', name: 'Ada Lovelace' },
    openedAt: '2026-11-27T12:00:00Z',
    state: 'AwaitsApproval',
    phase: 'Spec',
    track: 'Full',
  },
]

test('lists the Project’s Work Items with their key, title, state, Request and delegating User, each linking to its page', async () => {
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${project}`]: { body: demo },
    [`GET ${project}/work-items`]: { body: workItems },
  })
  renderWithQueries(<ProjectPage projectKey="DEMO" />)

  const list = await screen.findByRole('list', { name: 'Work Items' })
  const [outside, demo1] = within(list).getAllByRole('listitem')
  expect(within(demo1).getByText('DEMO-1')).toBeDefined()
  expect(within(demo1).getByText('Add a dark mode toggle')).toBeDefined()
  expect(within(demo1).getByRole('link', { name: 'acme/demo#12' }).getAttribute('href')).toBe('https://github.com/acme/demo/issues/12')
  expect(within(demo1).getByText('delegated by Ada Lovelace')).toBeDefined()
  expect(within(demo1).getByText('Waiting for approval')).toBeDefined()
  expect(within(demo1).getByText('Spec')).toBeDefined()
  expect(within(demo1).getByRole('link', { name: 'DEMO-1' }).getAttribute('href')).toBe('/projects/DEMO/work-items/DEMO-1')
  expect(within(outside).getByText('Waiting for a delegating User')).toBeDefined()
})

test('a Work Item changing shows in the list as it happens', async () => {
  let reads = 0
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${project}`]: { body: demo },
    [`GET ${project}/work-items`]: () => {
      reads++
      return { body: reads === 1 ? workItems : [workItems[0], { ...workItems[1], state: 'Running', phase: 'Plan' }] }
    },
  })
  renderWithQueries(<ProjectPage projectKey="DEMO" />)
  await screen.findByText('Waiting for approval')

  act(() => liveServer.say('workItemChanged', { projectKey: 'DEMO', workItemKey: 'DEMO-1' }))

  expect(await screen.findByText('Plan')).toBeDefined()
})

test('a Project with no Work Items says how to bring one in', async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${project}`]: { body: demo }, [`GET ${project}/work-items`]: { body: [] } })
  renderWithQueries(<ProjectPage projectKey="DEMO" />)

  expect(await screen.findByText(/label an issue to bring a Request in/)).toBeDefined()
})
