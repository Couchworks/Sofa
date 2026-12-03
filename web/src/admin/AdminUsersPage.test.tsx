import { screen, waitFor, within } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { fakeGateway } from '@/test/fakeGateway'
import { renderAt } from '@/test/renderAt'
import { me, teamId, workspaceId } from '@/test/signedIn'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

const users = [
  { userId: 'u1', name: 'Ada Lovelace', email: 'ada@example.com', gitHubLogin: 'ada-gh', isAdmin: true },
  { userId: 'u2', name: 'Bea', email: null, gitHubLogin: null, isAdmin: false },
]

test("an Admin lists the Workspace's Users with their GitHub login and Teams, and can add one", async () => {
  fakeGateway({
    'GET /api/me': { body: me(true) },
    [`GET /api/workspaces/${workspaceId}/users`]: { body: users },
    [`GET /api/workspaces/${workspaceId}/teams`]: { body: [{ id: teamId, name: 'Engines', users: [{ userId: 'u1', name: 'Ada Lovelace', gitHubLogin: 'ada-gh' }] }] },
  })

  renderAt('/admin/users')

  const table = await screen.findByRole('table', { name: 'Users' })
  const [ada, bea] = within(table).getAllByRole('row').slice(1)
  expect(within(ada).getAllByRole('cell').map((cell) => cell.textContent)).toEqual(['Ada LovelaceAdminada@example.com', 'ada-gh', 'Engines'])
  expect(within(bea).getAllByRole('cell').map((cell) => cell.textContent)).toEqual(['Bea', 'not linked', '—'])
  expect(screen.getByRole('button', { name: 'Add' })).toBeDefined()
})

test("/admin goes to the Users, and a User who is no Admin finds none there", async () => {
  const { requests } = fakeGateway({ 'GET /api/me': { body: me(false) } })

  const { router } = renderAt('/admin')

  await waitFor(() => expect(router.state.location.pathname).toBe('/admin/users'))
  expect(await screen.findByText('Only an Admin of the Workspace sees its Users.')).toBeDefined()
  expect(requests.some((request) => new URL(request.url).pathname.endsWith('/users'))).toBe(false)
})
