import { renderAt } from '@/test/renderAt'
import { choose } from '@/test/choose'
import { fireEvent, screen, within } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { bodySent, fakeGateway, sent } from '@/test/fakeGateway'
import { me, workspaceId } from '@/test/signedIn'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

const api = `/api/workspaces/${workspaceId}`
const mapping = [
  { vendor: 'Anthropic', level: 'Easy', model: 'haiku', reasoningEffort: null },
  { vendor: 'Anthropic', level: 'Medium', model: 'sonnet', reasoningEffort: null },
  { vendor: 'Anthropic', level: 'Hard', model: 'opus', reasoningEffort: null },
  { vendor: 'OpenAI', level: 'Easy', model: 'gpt-6.1-terra', reasoningEffort: 'Low' },
  { vendor: 'OpenAI', level: 'Medium', model: 'gpt-6.1-sol', reasoningEffort: 'Medium' },
  { vendor: 'OpenAI', level: 'Hard', model: 'gpt-6-astra', reasoningEffort: 'High' },
]

function gateway(isAdmin: boolean, more: Parameters<typeof fakeGateway>[0] = {}) {
  return fakeGateway({ 'GET /api/me': { body: me(isAdmin) }, [`GET ${api}/runners`]: { body: [] }, [`GET ${api}/level-mapping`]: { body: mapping }, ...more })
}

test('Runners shows the model and reasoning effort each Level maps to for each vendor', async () => {
  gateway(false)

  renderAt('/runners')

  const table = await screen.findByRole('table', { name: 'Level mapping' })
  expect(within(table).getAllByRole('row').slice(1).map((row) => within(row).getAllByRole('cell').slice(0, 4).map((cell) => cell.textContent))).toEqual([
    ['Anthropic', 'Easy', 'haiku', 'The model’s own'],
    ['Anthropic', 'Medium', 'sonnet', 'The model’s own'],
    ['Anthropic', 'Hard', 'opus', 'The model’s own'],
    ['OpenAI', 'Easy', 'gpt-6.1-terra', 'Low'],
    ['OpenAI', 'Medium', 'gpt-6.1-sol', 'Medium'],
    ['OpenAI', 'Hard', 'gpt-6-astra', 'High'],
  ])
  expect(within(table).queryByRole('button')).toBeNull()
})

test('an Admin raises OpenAI’s Hard to a newer model', async () => {
  const { requests } = gateway(true, { [`PUT ${api}/level-mapping/OpenAI/Hard`]: { body: mapping } })
  renderAt('/runners')

  fireEvent.click(await screen.findByRole('button', { name: 'Change OpenAI’s Hard' }))
  const form = await screen.findByRole('form', { name: 'OpenAI’s Hard' })
  fireEvent.change(within(form).getByLabelText('Model'), { target: { value: ' gpt-6.2-astra ' } })
  await choose(within(form).getByLabelText('Reasoning effort'), 'Medium')
  fireEvent.click(within(form).getByRole('button', { name: 'Save OpenAI’s Hard' }))

  expect(await bodySent(requests, 'PUT')).toEqual({ model: 'gpt-6.2-astra', reasoningEffort: 'Medium' })
})

test('an Admin leaves Anthropic’s Hard to its model’s own effort', async () => {
  const { requests } = gateway(true, { [`PUT ${api}/level-mapping/Anthropic/Hard`]: { body: mapping } })
  renderAt('/runners')

  fireEvent.click(await screen.findByRole('button', { name: 'Change Anthropic’s Hard' }))
  const form = await screen.findByRole('form', { name: 'Anthropic’s Hard' })
  fireEvent.change(within(form).getByLabelText('Model'), { target: { value: 'claude-opus-5-5' } })
  fireEvent.click(within(form).getByRole('button', { name: 'Save Anthropic’s Hard' }))

  expect(await bodySent(requests, 'PUT')).toEqual({ model: 'claude-opus-5-5', reasoningEffort: null })
})

test('a model the mapping refuses says why', async () => {
  const { requests } = gateway(true, {
    [`PUT ${api}/level-mapping/Anthropic/Easy`]: { status: 400, body: { title: 'An Anthropic model is opus, sonnet or haiku, or a full model name such as claude-opus-5-5.' } },
  })
  renderAt('/runners')

  fireEvent.click(await screen.findByRole('button', { name: 'Change Anthropic’s Easy' }))
  const form = await screen.findByRole('form', { name: 'Anthropic’s Easy' })
  fireEvent.change(within(form).getByLabelText('Model'), { target: { value: 'gpt-6' } })
  fireEvent.click(within(form).getByRole('button', { name: 'Save Anthropic’s Easy' }))

  await sent(requests, 'PUT')
  expect(await within(form).findByText(/An Anthropic model is opus/)).toBeDefined()
})
