import { act, fireEvent, screen, waitFor, within } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { fakeGateway } from '@/test/fakeGateway'
import { liveServer } from '@/test/liveServer'
import { renderAt } from '@/test/renderAt'
import { choose, chosenIn } from '@/test/choose'
import { me, workspaceId } from '@/test/signedIn'
import { demoProject } from '@/test/workItems'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

const list = `/api/workspaces/${workspaceId}/work-items`
const listed = (key: string, overrides: Record<string, unknown> = {}) => ({
  key,
  title: `The work of ${key}`,
  projectKey: key.split('-')[0],
  requestId: `r-${key}`,
  request: { repository: 'acme/demo', number: 1, url: 'https://github.com/acme/demo/issues/1' },
  delegatedBy: { userId: 'u1', name: 'Ada Lovelace' },
  openedAt: '2026-11-27T12:00:00Z',
  state: 'Running',
  phase: 'Plan',
  track: 'Full',
  rootKey: null,
  waiting: null,
  doneAt: null,
  previewAddress: null,
  ...overrides,
})

const theWorkspace = [
  listed('WEB-11', { state: 'AwaitsApproval', openedAt: '2026-12-02T20:00:00Z' }),
  listed('WEB-8', { rootKey: 'WEB-7', title: 'WEB-7: The Settings panel', state: 'Done', phase: 'Review', openedAt: '2026-12-01T12:52:00Z' }),
  listed('WEB-7', { state: 'AwaitsChildren', openedAt: '2026-12-01T12:42:00Z' }),
  listed('DOTNET-2', { state: 'AwaitsUser', phase: 'Triage', delegatedBy: null, openedAt: '2026-11-30T15:37:00Z' }),
]

function rowKeys() {
  return within(screen.getByRole('table', { name: 'Work Items' }))
    .getAllByRole('row')
    .slice(1)
    .map((row) => within(row).getAllByRole('link')[0].textContent)
}

const queryOf = (requests: Request[]) => new URL(requests.filter((request) => new URL(request.url).pathname === list).at(-1)!.url).searchParams

test('lists the Work Items of every Project not done yet, newest first, each child under its root', async () => {
  const { requests } = fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${list}`]: { body: theWorkspace } })

  renderAt('/work-items')

  await screen.findByRole('table', { name: 'Work Items' })
  expect(rowKeys()).toEqual(['WEB-11', 'WEB-7', 'WEB-8', 'DOTNET-2'])
  expect(queryOf(requests).getAll('state')).not.toContain('Done')
  expect(queryOf(requests).getAll('state')).toContain('AwaitsApproval')
  const web7 = screen.getByRole('row', { name: /WEB-7 The work of WEB-7/ })
  expect(within(web7).getByText('1 children')).toBeDefined()
  expect(within(web7).getByRole('link', { name: 'WEB-7' }).getAttribute('href')).toBe('/work-items/WEB-7')
  expect(screen.getByRole('row', { name: /WEB-8/ }).textContent).toContain('The Settings panel')
  expect(screen.getByRole('row', { name: /DOTNET-2/ }).textContent).toContain('Waiting for a User')
})

test('a root with a Preview links to it from the list', async () => {
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${list}`]: { body: [listed('WEB-11', { previewAddress: 'https://sofa-web-11.web.pages.dev' }), listed('DOTNET-2')] },
  })
  renderAt('/work-items')

  const web11 = await screen.findByRole('row', { name: /WEB-11/ })
  expect(within(web11).getByRole('link', { name: 'Preview of WEB-11' }).getAttribute('href')).toBe('https://sofa-web-11.web.pages.dev')
  expect(within(screen.getByRole('row', { name: /DOTNET-2/ })).queryByRole('link', { name: /Preview/ })).toBeNull()
})

test("a split root's children fold away and back", async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${list}`]: { body: theWorkspace } })
  renderAt('/work-items')

  fireEvent.click(await screen.findByRole('button', { name: 'Hide the children of WEB-7' }))
  expect(rowKeys()).toEqual(['WEB-11', 'WEB-7', 'DOTNET-2'])

  fireEvent.click(screen.getByRole('button', { name: 'Show the children of WEB-7' }))
  expect(rowKeys()).toEqual(['WEB-11', 'WEB-7', 'WEB-8', 'DOTNET-2'])
})

test('a filter chosen goes into the address and asks Sofa for only those Work Items', async () => {
  const { requests } = fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${list}`]: { body: theWorkspace } })
  const { router } = renderAt('/work-items')
  await screen.findByRole('table', { name: 'Work Items' })

  await choose(screen.getByLabelText('State'), 'Waiting for a User')
  await choose(screen.getByLabelText('Phase'), 'Plan')

  await waitFor(() => expect(router.state.location.search).toEqual({ state: 'waiting', phase: 'Plan' }))
  await waitFor(() => expect(queryOf(requests).getAll('phase')).toEqual(['Plan']))
  expect(queryOf(requests).getAll('state')).toEqual(['AwaitsDelegation', 'AwaitsAnswer', 'AwaitsApproval', 'AwaitsUser', 'AwaitsValidation'])
})

test('filters in an address opened again are applied as they were', async () => {
  const { requests } = fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${list}`]: { body: [listed('WEB-8', { state: 'Done' })] } })

  renderAt('/work-items?state=done&project=WEB&delegatedBy=u1')

  await screen.findByRole('table', { name: 'Work Items' })
  expect(queryOf(requests).getAll('state')).toEqual(['Done'])
  expect(queryOf(requests).getAll('project')).toEqual(['WEB'])
  expect(queryOf(requests).get('delegatingUser')).toBe('u1')
  expect(chosenIn(screen.getByLabelText('State'))).toBe('Done')
})

test('sorting by a column puts it in the address and orders the rows by it', async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${list}`]: { body: theWorkspace } })
  const { router } = renderAt('/work-items')
  await screen.findByRole('table', { name: 'Work Items' })

  fireEvent.click(screen.getByRole('button', { name: 'Key' }))

  await waitFor(() => expect(router.state.location.search).toEqual({ sort: 'key', ascending: true }))
  expect(rowKeys()).toEqual(['DOTNET-2', 'WEB-7', 'WEB-8', 'WEB-11'])
  expect(screen.getByRole('columnheader', { name: 'Key' }).getAttribute('aria-sort')).toBe('ascending')
})

test('no Work Item under way says how to bring one in, and no match says how to see them all', async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${list}`]: { body: [] } })
  const { router } = renderAt('/work-items')

  expect(await screen.findByText(/Label an issue for Sofa to bring a Request in/)).toBeDefined()

  await router.navigate({ to: '/work-items', search: { phase: 'Review' } })
  fireEvent.click(await screen.findByRole('link', { name: 'Show every Work Item not done yet' }))
  await waitFor(() => expect(router.state.location.search).toEqual({}))
})

test('a Work Item changing shows in the list as it happens', async () => {
  let reads = 0
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${list}`]: () => ({ body: ++reads === 1 ? theWorkspace : [{ ...theWorkspace[0], state: 'Running' }, ...theWorkspace.slice(1)] }),
  })
  renderAt('/work-items')
  expect(within(await screen.findByRole('row', { name: /WEB-11/ })).getByText('Waiting for approval')).toBeDefined()

  act(() => liveServer.say('workItemChanged', { projectKey: 'WEB', workItemKey: 'WEB-11' }))

  await waitFor(() => expect(within(screen.getByRole('row', { name: /WEB-11/ })).getByText('Running')).toBeDefined())
})

test("a Project's page lists only its own Work Items, without a Project column, beside its settings", async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET /api/workspaces/${workspaceId}/projects/DEMO`]: { body: demoProject },
    [`GET ${list}`]: { body: [listed('DEMO-1')] },
  })

  renderAt('/projects/DEMO')

  await screen.findByRole('table', { name: 'Work Items' })
  expect(queryOf(requests).getAll('project')).toEqual(['DEMO'])
  expect(screen.queryByRole('columnheader', { name: 'Project' })).toBeNull()
  expect(screen.queryByLabelText('Project')).toBeNull()
  expect(screen.getByRole('link', { name: 'Settings' }).getAttribute('href')).toBe('/projects/DEMO/settings')
})
