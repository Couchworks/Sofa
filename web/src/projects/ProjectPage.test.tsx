import { renderAt } from '@/test/renderAt'
import { choose, optionsOf } from '@/test/choose'
import { fireEvent, screen, within } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { bodySent, fakeGateway, sent } from '@/test/fakeGateway'
import { me, workspaceId } from '@/test/signedIn'
import { aConnectionReaching, theDefaultFlowWithItsPlanBy, theDemo } from '@/test/projects'
import { aProposal, decision, proposals } from '@/test/proposals'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

const registered = { registration: 'Registered', registrationRefusedBecause: null }
const triager = { id: 'a1', name: 'Triager', role: 'Triager', instructions: 'Triage it.', level: 'Easy', pinnedVendor: null, ...registered }
const lead = { id: 'a2', name: 'Lead', role: 'Lead', instructions: 'Spec and plan it.', level: 'Hard', pinnedVendor: null, ...registered }
const builder = { id: 'a3', name: 'Builder', role: 'Builder', instructions: 'Build it.', level: 'Hard', pinnedVendor: null, ...registered }
const simplest = { id: 'p1', name: 'Simplest Planner', role: 'Planner', instructions: 'Keep it simple.', level: 'Medium', pinnedVendor: null, ...registered }
const robust = { id: 'p2', name: 'Robust Planner', role: 'Planner', instructions: 'Make it hold.', level: 'Hard', pinnedVendor: 'OpenAI', ...registered }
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

  renderAt('/projects/DEMO/settings')

  expect(await screen.findByText('The demo')).toBeDefined()
  expect(screen.getByText(/issues in acme\/demo labelled/)).toBeDefined()
  const flow = screen.getByRole('list', { name: 'Flow' })
  const phases = within(flow).getAllByRole('link')
  expect(phases.map((phase) => phase.textContent)).toEqual(['Triage', 'Spec', 'Plan', 'Implement'])
  expect(phases[2].getAttribute('href')).toBe('/projects/DEMO/settings/phases/Plan')
  const plan = within(flow).getAllByRole('listitem')[2]
  expect(plan.textContent).toContain('Lead, with Simplest Planner and Robust Planner')
  expect(plan.textContent).toContain('no Discussion rounds')
  expect(within(flow).getAllByRole('listitem')[3].textContent).toContain('Pushes to its own branch')
  const agents = screen.getByRole('table', { name: 'Agents' })
  expect(within(agents).getAllByRole('row').slice(1).map((row) => within(row).getAllByRole('cell').slice(0, 4).map((cell) => cell.textContent))).toEqual([
    ['Triager', 'Triager', 'Easy', 'Any'],
    ['Lead', 'Lead', 'Hard', 'Any'],
    ['Builder', 'Builder', 'Hard', 'Any'],
    ['Simplest Planner', 'Planner', 'Medium', 'Any'],
    ['Robust Planner', 'Planner', 'Hard', 'OpenAI'],
  ])
  expect(screen.queryByRole('form', { name: /Agent$/ })).toBeNull()
})

test('a User with Write changes the Lead’s Level and pins it to a vendor of the Project’s order', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${project}`]: { body: demo },
    [`PUT ${project}/agents/a2`]: { body: { ...demo, agents: [triager, { ...lead, level: 'Medium', pinnedVendor: 'OpenAI' }, builder] } },
  })
  renderAt('/projects/DEMO/settings')

  fireEvent.click(await screen.findByRole('button', { name: 'Lead' }))
  const leadForm = await screen.findByRole('form', { name: 'Lead Agent' })
  expect(await optionsOf(within(leadForm).getByLabelText('Vendor'))).toEqual(['Any, in the Project’s order', 'Anthropic', 'OpenAI'])
  await choose(within(leadForm).getByLabelText('Level'), 'Medium')
  await choose(within(leadForm).getByLabelText('Vendor'), 'OpenAI')
  fireEvent.click(within(leadForm).getByRole('button', { name: 'Save Lead' }))

  const put = (await sent(requests, 'PUT'))
  expect(await put.json()).toEqual({ role: 'Lead', instructions: 'Spec and plan it.', level: 'Medium', pinnedVendor: 'OpenAI' })
})

test('an Agent pinned to a vendor is unpinned to follow the Project’s order again', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${project}`]: { body: demo },
    [`PUT ${project}/agents/p2`]: { body: demo },
  })
  renderAt('/projects/DEMO/settings')

  fireEvent.click(await screen.findByRole('button', { name: 'Robust Planner' }))
  const form = await screen.findByRole('form', { name: 'Robust Planner Agent' })
  await choose(within(form).getByLabelText('Vendor'), 'Any, in the Project’s order')
  fireEvent.click(within(form).getByRole('button', { name: 'Save Robust Planner' }))

  expect(await bodySent(requests, 'PUT')).toEqual({ role: 'Planner', instructions: 'Make it hold.', level: 'Hard', pinnedVendor: null })
})

test('an Admin moves OpenAI before Anthropic in the Project’s vendor order', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(true) },
    [`GET ${project}`]: { body: demo },
    [`PUT ${project}/vendor-order`]: { body: { ...demo, vendorOrder: ['OpenAI', 'Anthropic'] } },
  })
  renderAt('/projects/DEMO/settings')

  const order = await screen.findByRole('list', { name: 'Vendor order' })
  expect(within(order).getAllByRole('listitem').map((item) => item.textContent)).toEqual([expect.stringContaining('Anthropic'), expect.stringContaining('OpenAI')])
  fireEvent.click(within(order).getByRole('button', { name: 'Move OpenAI up' }))

  expect(await bodySent(requests, 'PUT')).toEqual({ order: ['OpenAI', 'Anthropic'] })
})

test('a User who isn’t an Admin sees the vendor order and can’t change it', async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${project}`]: { body: demo } })
  renderAt('/projects/DEMO/settings')

  const order = await screen.findByRole('list', { name: 'Vendor order' })

  expect(within(order).getAllByRole('listitem')).toHaveLength(2)
  expect(within(order).queryByRole('button')).toBeNull()
})

test('a User with Write changes the Lead’s role from its sheet', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${project}`]: { body: demo },
    [`PUT ${project}/agents/a2`]: { body: demo },
  })
  renderAt('/projects/DEMO/settings')

  fireEvent.click(await screen.findByRole('button', { name: 'Lead' }))
  const leadForm = await screen.findByRole('form', { name: 'Lead Agent' })
  await choose(within(leadForm).getByLabelText('Role'), 'Planner')
  fireEvent.click(within(leadForm).getByRole('button', { name: 'Save Lead' }))

  expect(await (await sent(requests, 'PUT')).json()).toEqual({ role: 'Planner', instructions: 'Spec and plan it.', level: 'Hard', pinnedVendor: null })
})

test('only an Admin is offered to change the binding', async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${project}`]: { body: demo } })
  renderAt('/projects/DEMO/settings')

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
  renderAt('/projects/DEMO/settings')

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
  renderAt('/projects/DEMO/settings')

  const agents = await screen.findByRole('table', { name: 'Agents' })
  expect(within(within(agents).getByRole('row', { name: /^Lead/ })).getByText('Not registered')).toBeDefined()
  expect(within(within(agents).getByRole('row', { name: /^Builder/ })).queryByText('Not registered')).toBeNull()
  fireEvent.click(within(agents).getByRole('button', { name: 'Lead' }))
  const leadForm = await screen.findByRole('form', { name: 'Lead Agent' })
  expect(within(leadForm).getByText('Another Agent already has that id.')).toBeDefined()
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
  renderAt('/projects/DEMO/settings')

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
  renderAt('/projects/DEMO/settings')

  const card = await screen.findByRole('region', { name: 'Package hosts' })
  expect(within(card).getByText(/registry\.npmjs\.org/)).toBeDefined()
  fireEvent.click(within(card).getByRole('button', { name: 'Change package hosts' }))
  fireEvent.change(within(card).getByLabelText('Hosts, one a line'), { target: { value: ' npm.pkg.github.com \n\npkgs.example.com\n' } })
  fireEvent.click(within(card).getByRole('button', { name: 'Save package hosts' }))

  expect((await bodySent(requests, 'PUT')).hosts).toEqual(['npm.pkg.github.com', 'pkgs.example.com'])
})

test('a User who is no Admin sees the package hosts but can’t change them', async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${project}`]: { body: { ...demo, packageHosts: ['pkgs.example.com'] } } })
  renderAt('/projects/DEMO/settings')

  const card = await screen.findByRole('region', { name: 'Package hosts' })
  expect(within(card).getByText('pkgs.example.com')).toBeDefined()
  expect(within(card).queryByRole('button', { name: 'Change package hosts' })).toBeNull()
})

function theProjectPageProposing(proposed: unknown[]) {
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${project}`]: { body: demo },
    [`GET /api/workspaces/${workspaceId}/work-items`]: { body: [] },
    [`GET ${project}/proposals`]: { body: proposed },
  })
  renderAt('/projects/DEMO')
}

test('a Project’s page lists its proposals by state, open ones first, each with its Work Item and any reason or pull request', async () => {
  theProjectPageProposing([
    aProposal('p1'),
    aProposal('p4', { decision: decision('Filters show their count'), state: 'Accepted', edited: true }),
    ...proposals.filter(({ state }) => state !== 'Proposed'),
  ])

  const list = await screen.findByRole('list', { name: 'Proposals' })
  const items = within(list).getAllByRole('listitem')

  expect(items.map((item) => item.firstElementChild?.firstElementChild?.textContent)).toEqual(['Proposed', 'Accepted, edited', 'Rejected', 'Published'])
  expect(within(items[0]).getByText('Decision: Saved filters live in the browser’s storage')).toBeDefined()
  expect(within(items[0]).getByRole('link', { name: 'DEMO-1' }).getAttribute('href')).toBe('/work-items/DEMO-1')
  expect(within(items[2]).getByText('A name is asked only once two are saved.')).toBeDefined()
  expect(within(items[3]).getByRole('link', { name: 'acme/demo#41' }).getAttribute('href')).toBe('https://github.com/acme/demo/pull/41')
})

test('a Project with nothing proposed says so', async () => {
  theProjectPageProposing([])

  expect(await screen.findByText(/No decision or Term proposed/)).toBeDefined()
})
