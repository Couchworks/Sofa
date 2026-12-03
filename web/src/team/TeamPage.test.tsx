import { renderAt } from '@/test/renderAt'
import { fireEvent, screen, waitFor } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { fakeGateway } from '@/test/fakeGateway'
import { me, teamId, workspaceId } from '@/test/signedIn'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

const api = `/api/workspaces/${workspaceId}`
const ada = { userId: me(true).id, name: 'Ada Lovelace', gitHubLogin: 'ada-gh' }
const bea = { userId: '0195e7a0-0000-7000-8000-000000000009', name: 'Bea Kowalski', gitHubLogin: 'bea-gh' }

test('an Admin adds a User of the Workspace to the Team and removes another', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(true) },
    [`GET ${api}/teams`]: { body: [{ id: teamId, name: 'Engines', users: [ada] }] },
    [`GET ${api}/users`]: { body: [{ ...ada, email: null, isAdmin: true }, { ...bea, email: null, isAdmin: false }] },
    [`POST ${api}/teams/${teamId}/users`]: { status: 204 },
    [`DELETE ${api}/teams/${teamId}/users/${ada.userId}`]: { status: 204 },
  })
  renderAt('/admin/teams')

  await screen.findByRole('option', { name: 'Bea Kowalski (bea-gh)' })
  fireEvent.change(screen.getByLabelText('Add to Engines'), { target: { value: bea.userId } })
  fireEvent.click(screen.getByRole('button', { name: 'Add' }))
  fireEvent.click(screen.getByRole('button', { name: 'Remove Ada Lovelace' }))

  await waitFor(() => expect(requests.filter((request) => request.method !== 'GET')).toHaveLength(2))
  expect(await requests.find((request) => request.method === 'POST')!.json()).toEqual({ userId: bea.userId })
  expect(requests.some((request) => request.method === 'DELETE')).toBe(true)
})

test('a User who is no Admin finds no Teams to change', async () => {
  const { requests } = fakeGateway({ 'GET /api/me': { body: me(false) } })

  renderAt('/admin/teams')

  expect(await screen.findByText('Only an Admin of the Workspace changes who is in its Teams.')).toBeDefined()
  expect(requests.some((request) => new URL(request.url).pathname.endsWith('/teams'))).toBe(false)
})
