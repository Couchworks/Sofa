import { fireEvent, screen, waitFor } from '@testing-library/react'
import { afterEach, expect, test, vi } from 'vitest'
import { fakeGateway } from '@/test/fakeGateway'
import { renderAt } from '@/test/renderAt'
import { me, workspaceId } from '@/test/signedIn'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

afterEach(() => {
  localStorage.clear()
  document.documentElement.className = ''
})

const inbox = `/api/workspaces/${workspaceId}/inbox`
const anItemOf = (id: string) => ({ id, kind: 'Question', for: 'TheUser', subjectId: id, projectKey: 'DEMO', workItemKey: 'DEMO-1', title: 'DEMO-1: x', detail: '', url: '', raisedAt: '2026-11-28T09:00:00Z' })

test("a Report's old address for a Work Item goes to its own address", async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) } })

  const { router } = renderAt('/projects/DEMO/work-items/DEMO-4')

  await waitFor(() => expect(router.state.location.pathname).toBe('/work-items/DEMO-4'))
})

test("a Phase's old address goes to it under its Project's settings", async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) } })

  const { router } = renderAt('/projects/DEMO/phases/Plan')

  await waitFor(() => expect(router.state.location.pathname).toBe('/projects/DEMO/settings/phases/Plan'))
})

test("the Team's old address goes to the Admins' Teams", async () => {
  fakeGateway({ 'GET /api/me': { body: me(true) } })

  const { router } = renderAt('/team')

  await waitFor(() => expect(router.state.location.pathname).toBe('/admin/teams'))
})

test('an address Sofa has no page at says so, with the way Home', async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) } })

  renderAt('/no-such-page')

  expect(await screen.findByRole('heading', { name: 'Not found' })).toBeDefined()
  expect(screen.getByText('Sofa has no page at this address.')).toBeDefined()
  expect(screen.getByRole('link', { name: 'Go to Home' }).getAttribute('href')).toBe('/')
})

test("a Work Item the Workspace doesn't have says so, rather than offering to try again", async () => {
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET /api/workspaces/${workspaceId}/projects/DEMO/work-items/DEMO-999`]: { status: 404, body: { title: 'The Workspace has no such Work Item.', status: 404 } },
  })

  renderAt('/work-items/DEMO-999')

  expect(await screen.findByText('The Workspace has no such Work Item.')).toBeDefined()
  expect(screen.getByRole('link', { name: 'Go to Home' })).toBeDefined()
  expect(screen.queryByRole('button', { name: 'Try again' })).toBeNull()
})

test('a page that could not be read offers to try again, and reads it again', async () => {
  let reads = 0
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${inbox}`]: () => (++reads === 1 ? { status: 502 } : { body: [] }),
  })

  renderAt('/inbox')

  fireEvent.click(await screen.findByRole('button', { name: 'Try again' }))

  expect(await screen.findByText(/Nothing waits for you/)).toBeDefined()
})

test('the tab names the page and how much waits in the Inbox', async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${inbox}`]: { body: [anItemOf('i1'), anItemOf('i2')] } })

  renderAt('/runners')

  await waitFor(() => expect(document.title).toBe('(2) Runners · Sofa'))
})

test('the theme chosen in the User menu is applied and kept for the next visit', async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) } })
  renderAt('/')

  fireEvent.click(await screen.findByRole('button', { name: /theme and signing out/ }))
  fireEvent.click(await screen.findByRole('menuitemradio', { name: 'Dark' }))

  await waitFor(() => expect(document.documentElement.classList.contains('dark')).toBe(true))
  expect(localStorage.getItem('sofa-theme')).toBe('dark')
})

test('moving to another page puts the focus on its heading and announces it', async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${inbox}`]: { body: [] } })
  const { router } = renderAt('/')
  await screen.findByRole('heading', { name: 'Home' })

  await router.navigate({ to: '/inbox' })

  const heading = await screen.findByRole('heading', { name: 'Inbox' })
  await waitFor(() => expect(document.activeElement).toBe(heading))
  expect(screen.getByText('Inbox', { selector: '[aria-live] *, [aria-live]' })).toBeDefined()
})
