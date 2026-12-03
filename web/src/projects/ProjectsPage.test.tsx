import { renderAt } from '@/test/renderAt'
import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import { afterEach, expect, test, vi } from 'vitest'
import { fakeGateway } from '@/test/fakeGateway'
import { me, workspaceId } from '@/test/signedIn'
import { aConnectionReaching, theDemo } from '@/test/projects'
import { choose } from '@/test/choose'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

afterEach(() => {
  vi.clearAllMocks()
})

const projects = `/api/workspaces/${workspaceId}/projects`
const summary = { id: 'p1', key: 'DEMO', name: 'The demo', requestRepository: 'acme/demo', requestLabel: 'sofa' }
const listed = (key: string, state: string) => ({
  key,
  title: `The work of ${key}`,
  projectKey: key.split('-')[0],
  requestId: `r-${key}`,
  request: { repository: 'acme/demo', number: 1, url: 'https://github.com/acme/demo/issues/1' },
  delegatedBy: null,
  openedAt: '2026-11-27T12:00:00Z',
  state,
  phase: null,
  track: null,
  rootKey: null,
  waiting: null,
  doneAt: null,
})
const workItems = [
  listed('DEMO-1', 'AwaitsApproval'),
  listed('DEMO-2', 'Running'),
  listed('DEMO-3', 'Done'),
  listed('DEMO-4', 'Done'),
  listed('WEB-1', 'Running'),
]

function theWorkspaceWithTheDemo(isAdmin: boolean) {
  return {
    'GET /api/me': { body: me(isAdmin) },
    [`GET ${projects}`]: { body: [summary] },
    [`GET ${projects}/DEMO`]: { body: { ...theDemo, code: { connectionId: 'c1', repositories: ['acme/demo', 'acme/web'] } } },
    [`GET /api/workspaces/${workspaceId}/work-items`]: { body: workItems },
  }
}

test('shows each Project with its key and name, where its Requests come from and its code lives, and its Work Items by how they stand', async () => {
  fakeGateway(theWorkspaceWithTheDemo(false))

  renderAt('/projects')

  const demo = await screen.findByRole('article', { name: 'DEMO' })
  expect(within(demo).getByRole('link', { name: 'DEMO The demo' }).getAttribute('href')).toBe('/projects/DEMO')
  expect(within(demo).getByRole('link', { name: 'DEMO’s settings' }).getAttribute('href')).toBe('/projects/DEMO/settings')
  const [requests, code] = within(demo).getAllByRole('definition')
  expect(requests.textContent).toBe('Issues in acme/demo labelled sofa')
  await within(code).findByText('acme/web')
  expect(
    within(code)
      .getAllByRole('listitem')
      .map((repository) => repository.textContent),
  ).toEqual(['acme/demo', 'acme/web'])
  const tally = await within(demo).findByRole('link', { name: '1 waiting for a User' })
  expect(tally.getAttribute('href')).toBe('/work-items?project=DEMO&state=waiting')
  expect(within(demo).getByRole('link', { name: '1 under way' }).getAttribute('href')).toBe('/work-items?project=DEMO&state=underWay')
  expect(within(demo).getByRole('link', { name: '2 done' }).getAttribute('href')).toBe('/work-items?project=DEMO&state=done')
})

test('a User who is no Admin is offered no New Project', async () => {
  fakeGateway(theWorkspaceWithTheDemo(false))

  renderAt('/projects')

  await screen.findByRole('article', { name: 'DEMO' })
  expect(screen.queryByRole('button', { name: 'New Project' })).toBeNull()
})

test('an Admin opens New Project from the sidebar, creates a Project bound to a Repository through a Connection, and lands on it', async () => {
  const { requests } = fakeGateway({
    ...theWorkspaceWithTheDemo(true),
    ...aConnectionReaching('acme/demo', 'acme/web'),
    [`POST ${projects}`]: { status: 201, body: { ...summary, requests: {}, code: {}, phases: [], agents: [] } },
  })
  const { router } = renderAt('/work-items')

  fireEvent.click(await within(await screen.findByRole('navigation', { name: 'Sofa' })).findByRole('button', { name: 'New Project' }))
  const dialog = await screen.findByRole('dialog', { name: 'New Project' })
  fireEvent.change(within(dialog).getByLabelText('Key'), { target: { value: 'demo' } })
  fireEvent.change(within(dialog).getByLabelText('Name'), { target: { value: 'The demo' } })
  await choose(within(dialog).getByLabelText('Connection'), 'GitHub acme')
  await choose(await within(dialog).findByLabelText('Requests come from issues in'), 'acme/demo')
  fireEvent.click(await within(dialog).findByLabelText('acme/demo'))
  fireEvent.click(within(dialog).getByRole('button', { name: 'Create' }))

  await waitFor(() => expect(router.state.location.pathname).toBe('/projects/DEMO'))
  await waitFor(() => expect(screen.queryByRole('dialog', { name: 'New Project' })).toBeNull())
  expect(await requests.find((request) => request.method === 'POST')!.json()).toEqual({
    key: 'DEMO',
    name: 'The demo',
    binding: { connectionId: 'c1', requestRepository: 'acme/demo', label: 'sofa', codeRepositories: ['acme/demo'], keepsIssueState: false },
  })
})

test('a key already taken is refused, saying so, and the dialog stays open', async () => {
  fakeGateway({
    ...theWorkspaceWithTheDemo(true),
    [`GET /api/workspaces/${workspaceId}/connections`]: { body: [] },
    [`POST ${projects}`]: { status: 409, body: { title: 'The Workspace already has a Project DEMO; a key is never used twice.' } },
  })
  const { router } = renderAt('/projects')

  fireEvent.click(await screen.findByRole('button', { name: 'New Project' }))
  const dialog = await screen.findByRole('dialog', { name: 'New Project' })
  fireEvent.change(within(dialog).getByLabelText('Key'), { target: { value: 'DEMO' } })
  fireEvent.click(within(dialog).getByRole('button', { name: 'Create' }))

  expect(await within(dialog).findByText('The Workspace already has a Project DEMO; a key is never used twice.')).toBeDefined()
  expect(router.state.location.pathname).toBe('/projects')
})
