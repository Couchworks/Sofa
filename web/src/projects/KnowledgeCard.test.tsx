import { renderAt } from '@/test/renderAt'
import { fireEvent, screen, within } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { bodySent, fakeGateway } from '@/test/fakeGateway'
import { me, workspaceId } from '@/test/signedIn'
import { aConnectionReaching, theDefaultFlowWithItsPlanBy, theDemo } from '@/test/projects'
import { choose } from '@/test/choose'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

const demo = { id: 'p1', ...theDemo, phases: theDefaultFlowWithItsPlanBy([], 0), agents: [], packageHosts: [], previewEnvironment: null, validationMode: 'Gated' }
const keeping = { ...demo, knowledge: { connectionId: 'c1', repository: 'acme/docs', decisionsFolder: 'docs/adr/', glossaryFile: 'CONTEXT.md' } }
const project = `/api/workspaces/${workspaceId}/projects/DEMO`

test('a Project keeps no Knowledge until an Admin turns it on, with the code Repository, docs/adr/ and CONTEXT.md filled in', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(true) },
    [`GET ${project}`]: { body: demo },
    ...aConnectionReaching('acme/demo', 'acme/docs'),
    [`PUT ${project}/knowledge`]: { body: { ...demo, knowledge: { connectionId: 'c1', repository: 'acme/demo', decisionsFolder: 'docs/adr/', glossaryFile: 'CONTEXT.md' } } },
  })
  renderAt('/projects/DEMO/settings')

  const card = await screen.findByRole('region', { name: 'Knowledge' })
  expect(within(card).getByText(/Off/)).toBeDefined()
  fireEvent.click(within(card).getByRole('button', { name: 'Turn Knowledge on' }))
  expect((within(card).getByLabelText('Decisions folder') as HTMLInputElement).value).toBe('docs/adr/')
  expect((within(card).getByLabelText('Glossary file') as HTMLInputElement).value).toBe('CONTEXT.md')
  fireEvent.click(within(card).getByRole('button', { name: 'Save Knowledge' }))

  expect(await bodySent(requests, 'PUT')).toEqual({ keeps: true, repository: 'acme/demo', decisionsFolder: 'docs/adr/', glossaryFile: 'CONTEXT.md' })
})

test('an Admin moves the Project’s Knowledge to another Repository the Connection reaches', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(true) },
    [`GET ${project}`]: { body: demo },
    ...aConnectionReaching('acme/demo', 'acme/docs'),
    [`PUT ${project}/knowledge`]: { body: keeping },
  })
  renderAt('/projects/DEMO/settings')

  const card = await screen.findByRole('region', { name: 'Knowledge' })
  fireEvent.click(within(card).getByRole('button', { name: 'Turn Knowledge on' }))
  await choose(await within(card).findByLabelText('Repository'), 'acme/docs')
  fireEvent.change(within(card).getByLabelText('Glossary file'), { target: { value: ' docs/GLOSSARY.md ' } })
  fireEvent.click(within(card).getByRole('button', { name: 'Save Knowledge' }))

  expect(await bodySent(requests, 'PUT')).toEqual({ keeps: true, repository: 'acme/docs', decisionsFolder: 'docs/adr/', glossaryFile: 'docs/GLOSSARY.md' })
})

test('a Project keeping Knowledge shows where, and an Admin turns it off', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(true) },
    [`GET ${project}`]: { body: keeping },
    [`PUT ${project}/knowledge`]: { body: demo },
  })
  renderAt('/projects/DEMO/settings')

  const card = await screen.findByRole('region', { name: 'Knowledge' })
  expect(within(card).getByText('acme/docs')).toBeDefined()
  expect(within(card).getByText('docs/adr/')).toBeDefined()
  expect(within(card).getByText('CONTEXT.md')).toBeDefined()
  fireEvent.click(within(card).getByRole('button', { name: 'Turn Knowledge off' }))

  expect(await bodySent(requests, 'PUT')).toEqual({ keeps: false, repository: null, decisionsFolder: null, glossaryFile: null })
})

test('a User who is no Admin sees where the Project keeps its Knowledge but can’t change it', async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${project}`]: { body: keeping } })
  renderAt('/projects/DEMO/settings')

  const card = await screen.findByRole('region', { name: 'Knowledge' })
  expect(within(card).getByText('acme/docs')).toBeDefined()
  expect(within(card).queryByRole('button', { name: 'Change Knowledge' })).toBeNull()
  expect(within(card).queryByRole('button', { name: 'Turn Knowledge off' })).toBeNull()
})
