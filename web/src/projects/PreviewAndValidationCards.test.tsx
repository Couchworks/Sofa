import { renderAt } from '@/test/renderAt'
import { fireEvent, screen, within } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { bodySent, fakeGateway } from '@/test/fakeGateway'
import { me, workspaceId } from '@/test/signedIn'
import { theDefaultFlowWithItsPlanBy, theDemo } from '@/test/projects'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

const demo = { id: 'p1', ...theDemo, phases: theDefaultFlowWithItsPlanBy([], 0), agents: [], packageHosts: [], previewEnvironment: 'preview' }
const project = `/api/workspaces/${workspaceId}/projects/DEMO`

test('an Admin names the GitHub environment the Project’s Previews deploy to', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(true) },
    [`GET ${project}`]: { body: demo },
    [`PUT ${project}/preview-environment`]: { body: { ...demo, previewEnvironment: 'pr-previews' } },
  })
  renderAt('/projects/DEMO/settings')

  const card = await screen.findByRole('region', { name: 'Previews' })
  expect(within(card).getByText('preview')).toBeDefined()
  fireEvent.click(within(card).getByRole('button', { name: 'Change the Preview environment' }))
  fireEvent.change(within(card).getByLabelText('GitHub environment'), { target: { value: ' pr-previews ' } })
  fireEvent.click(within(card).getByRole('button', { name: 'Save the Preview environment' }))

  expect((await bodySent(requests, 'PUT')).environment).toBe('pr-previews')
})

test('an Admin leaves the environment empty for a Project without Previews', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(true) },
    [`GET ${project}`]: { body: demo },
    [`PUT ${project}/preview-environment`]: { body: { ...demo, previewEnvironment: null } },
  })
  renderAt('/projects/DEMO/settings')

  const card = await screen.findByRole('region', { name: 'Previews' })
  fireEvent.click(within(card).getByRole('button', { name: 'Change the Preview environment' }))
  fireEvent.change(within(card).getByLabelText('GitHub environment'), { target: { value: '' } })
  fireEvent.click(within(card).getByRole('button', { name: 'Save the Preview environment' }))

  expect((await bodySent(requests, 'PUT')).environment).toBeNull()
})

test('a Project naming no environment says it has no Previews, and a User who is no Admin can’t change it', async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${project}`]: { body: { ...demo, previewEnvironment: null } } })
  renderAt('/projects/DEMO/settings')

  const card = await screen.findByRole('region', { name: 'Previews' })
  expect(within(card).getByText(/No Previews/)).toBeDefined()
  expect(within(card).queryByRole('button', { name: 'Change the Preview environment' })).toBeNull()
})
