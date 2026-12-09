import { renderAt } from '@/test/renderAt'
import { choose, optionsOf } from '@/test/choose'
import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { bodySent, fakeGateway } from '@/test/fakeGateway'
import { me, teamId, workspaceId } from '@/test/signedIn'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

const runners = `/api/workspaces/${workspaceId}/runners`
const subscription = {
  id: '0195e7a0-0000-7000-8000-0000000000aa',
  name: "Ada's Max",
  kind: 'Subscription',
  vendor: 'Anthropic',
  owner: { kind: 'User', id: me(true).id },
  runsAtOnce: 2,
  hasApiKey: false,
  workerVolume: 'sofa-worker-0195e7a0-0000-7000-8000-0000000000aa',
  signIn: { signedIn: true, endsAt: '2026-12-24T10:00:00Z', checkedAt: '2026-11-27T12:00:00Z' },
  runsAtOnceIsFixed: false,
}
const chatGptPlan = {
  ...subscription,
  id: '0195e7a0-0000-7000-8000-0000000000cc',
  name: "Ada's ChatGPT",
  vendor: 'OpenAI',
  runsAtOnce: 1,
  workerVolume: 'sofa-worker-0195e7a0-0000-7000-8000-0000000000cc',
  runsAtOnceIsFixed: true,
}
const teamKey = {
  id: '0195e7a0-0000-7000-8000-0000000000bb',
  name: 'Engines’ key',
  kind: 'ApiKey',
  vendor: 'Anthropic',
  owner: { kind: 'Team', id: teamId },
  runsAtOnce: 2,
  hasApiKey: true,
  workerVolume: null,
  signIn: null,
  runsAtOnceIsFixed: false,
}

async function toAdd(kind: string) {
  fireEvent.click(await screen.findByRole('button', { name: 'Add a Runner' }))
  await choose(await screen.findByLabelText('Which kind'), kind)
}

test('shows each Runner with its kind and owner, and how to sign a subscription in from the box', async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${runners}`]: { body: [subscription, teamKey] } })

  renderAt('/runners')

  expect(await screen.findByText(`sofa runner login ${subscription.id}`)).toBeDefined()
  expect(screen.getByText(/Signed in until/)).toBeDefined()
  expect(screen.getByText('Its API key is saved, and never shown again.')).toBeDefined()
  expect(screen.queryByText('The Team’s Anthropic API key')).toBeNull()
})

test('an API key is sent once and gone from the page once saved', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${runners}`]: { body: [] },
    [`POST ${runners}/api-key`]: { status: 201, body: { ...teamKey, name: 'Mine', owner: { kind: 'User', id: me(false).id } } },
  })
  renderAt('/runners')

  await toAdd('Your Anthropic API key')
  const card = (await screen.findByText('Your Anthropic API key', { selector: '[data-slot=card-title]' })).closest('[data-slot=card]') as HTMLElement
  fireEvent.change(within(card).getByLabelText('Name'), { target: { value: 'Mine' } })
  fireEvent.change(within(card).getByLabelText('API key'), { target: { value: 'sk-ant-api03-secret' } })
  fireEvent.click(within(card).getByRole('button', { name: 'Add API key Runner' }))

  expect(await within(card).findByText('Its key is saved and won’t be shown again.')).toBeDefined()
  expect((within(card).getByLabelText('API key') as HTMLInputElement).value).toBe('')
  expect(document.body.textContent).not.toContain('sk-ant-api03-secret')
  expect(await requests.find((request) => request.method === 'POST')!.json()).toEqual({
    name: 'Mine', apiKey: 'sk-ant-api03-secret', runsAtOnce: 2, forTheTeam: false, vendor: 'Anthropic',
  })
})

test('an OpenAI API key Runner is added for OpenAI, its key reaching OpenAI only through its Run’s forwarder', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(true) },
    [`GET ${runners}`]: { body: [] },
    [`POST ${runners}/api-key`]: { status: 201, body: { ...teamKey, name: 'OpenAI', vendor: 'OpenAI' } },
  })
  renderAt('/runners')

  await toAdd("The Team's OpenAI API key")
  const card = (await screen.findByText('The Team’s OpenAI API key', { selector: '[data-slot=card-title]' })).closest('[data-slot=card]') as HTMLElement
  expect(within(card).getByText(/never enters a Run’s container/)).toBeDefined()
  expect((within(card).getByLabelText('API key') as HTMLInputElement).placeholder).toBe('sk-proj-…')
  fireEvent.change(within(card).getByLabelText('Name'), { target: { value: 'OpenAI' } })
  fireEvent.change(within(card).getByLabelText('API key'), { target: { value: 'sk-proj-team' } })
  fireEvent.click(within(card).getByRole('button', { name: 'Add team Runner' }))

  expect(await bodySent(requests, 'POST')).toEqual({ name: 'OpenAI', apiKey: 'sk-proj-team', runsAtOnce: 2, forTheTeam: true, vendor: 'OpenAI' })
})

test('an Admin adds the Team’s API key Runner', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(true) },
    [`GET ${runners}`]: { body: [] },
    [`POST ${runners}/api-key`]: { status: 201, body: teamKey },
  })
  renderAt('/runners')

  await toAdd("The Team's Anthropic API key")
  const card = (await screen.findByText('The Team’s Anthropic API key', { selector: '[data-slot=card-title]' })).closest('[data-slot=card]') as HTMLElement
  fireEvent.change(within(card).getByLabelText('Name'), { target: { value: 'Engines’ key' } })
  fireEvent.change(within(card).getByLabelText('API key'), { target: { value: 'sk-ant-api03-team' } })
  fireEvent.click(within(card).getByRole('button', { name: 'Add team Runner' }))

  expect((await bodySent(requests, 'POST')).forTheTeam).toBe(true)
})

test('adding a subscription Runner shows the command to sign it in', async () => {
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${runners}`]: { body: [] },
    [`POST ${runners}/subscription`]: { status: 201, body: { ...subscription, signIn: { signedIn: false, endsAt: null, checkedAt: null } } },
  })
  renderAt('/runners')

  await toAdd('Your Claude subscription')
  fireEvent.change(await screen.findByLabelText('Name', { selector: '#anthropic-subscription-name' }), { target: { value: "Ada's Max" } })
  fireEvent.click(screen.getByRole('button', { name: 'Add subscription Runner' }))

  expect(await screen.findByText(`sofa runner login ${subscription.id}`)).toBeDefined()
})

test('adding a ChatGPT plan names OpenAI, says device code login must be on, and shows the command to sign it in', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${runners}`]: { body: [] },
    [`POST ${runners}/subscription`]: { status: 201, body: { ...chatGptPlan, signIn: { signedIn: false, endsAt: null, checkedAt: null } } },
  })
  renderAt('/runners')

  await toAdd('Your ChatGPT plan')
  expect(await screen.findByText(/device code login on in ChatGPT’s security settings/)).toBeDefined()
  fireEvent.change(await screen.findByLabelText('Name', { selector: '#openai-subscription-name' }), { target: { value: "Ada's ChatGPT" } })
  fireEvent.click(screen.getByRole('button', { name: 'Add subscription Runner' }))

  expect(await bodySent(requests, 'POST')).toEqual({ name: "Ada's ChatGPT", runsAtOnce: null, vendor: 'OpenAI' })
  expect(await screen.findByText(`sofa runner login ${chatGptPlan.id}`)).toBeDefined()
})

test('a Runner whose limit is fixed says it runs one Run at once, and why, with no limit to change', async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${runners}`]: { body: [chatGptPlan, subscription] } })
  renderAt('/runners')

  const fixed = (await screen.findByText("Ada's ChatGPT")).closest('[data-slot=card]') as HTMLElement
  expect(within(fixed).getByText(/its sign-in’s refresh token rotates/)).toBeDefined()
  expect(within(fixed).queryByLabelText('Runs at once')).toBeNull()
  const changeable = screen.getByText("Ada's Max").closest('[data-slot=card]') as HTMLElement
  expect(within(changeable).getByLabelText('Runs at once')).toBeDefined()
})

test('a subscription whose sign-in ends within three days warns to sign it in again', async () => {
  const endingSoon = { ...subscription, signIn: { ...subscription.signIn, endsAt: new Date(Date.now() + 24 * 60 * 60 * 1000).toISOString() } }
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${runners}`]: { body: [endingSoon, teamKey] } })

  renderAt('/runners')

  expect(await screen.findByText('Its sign-in ends soon')).toBeDefined()
})

test('a subscription signed in for longer shows no warning', async () => {
  const later = { ...subscription, signIn: { ...subscription.signIn, endsAt: new Date(Date.now() + 20 * 24 * 60 * 60 * 1000).toISOString() } }
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${runners}`]: { body: [later] } })

  renderAt('/runners')

  await screen.findByText(/Signed in until/)
  expect(screen.queryByText('Its sign-in ends soon')).toBeNull()
})

test("each Runner says how many of its Runs at once run now, linking to its Runs", async () => {
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${runners}`]: { body: [subscription] },
    [`GET /api/workspaces/${workspaceId}/runs`]: { body: [{ run: { id: 'r1', runnerId: subscription.id, state: 'Running' }, workItemKey: null, projectKey: null, agentName: null, runnerName: subscription.name }] },
  })
  renderAt('/runners')

  expect(await screen.findByText(`of ${String(subscription.runsAtOnce)} Runs running now`, { exact: false })).toBeDefined()
  expect(screen.getByRole('link', { name: 'its Runs' }).getAttribute('href')).toContain('/runs?runner=')
})

test('a User who is no Admin is offered no Team API key to add', async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${runners}`]: { body: [] } })
  renderAt('/runners')

  fireEvent.click(await screen.findByRole('button', { name: 'Add a Runner' }))

  const kinds = await optionsOf(await screen.findByLabelText('Which kind'))
  expect(kinds).toEqual(['Your Claude subscription', 'Your ChatGPT plan', 'Your Anthropic API key', 'Your OpenAI API key'])
})

test('a Runner with a monthly budget shows what it spent of it this month, and one without shows none', async () => {
  fakeGateway({
    'GET /api/me': { body: me(true) },
    [`GET ${runners}`]: { body: [subscription, teamKey] },
    [`GET ${runners}/budgets`]: { body: [{ runnerId: subscription.id, monthlyBudget: 10, spentThisMonth: 8.4123 }] },
  })
  renderAt('/runners')

  const card = (await screen.findByText("Ada's Max")).closest('[data-slot=card]') as HTMLElement
  expect(await within(card).findByText('$8.41 of $10.00 this month')).toBeDefined()
  expect((within(card).getByLabelText('Monthly budget ($)') as HTMLInputElement).value).toBe('10')
  const teams = screen.getByText('Engines’ key').closest('[data-slot=card]') as HTMLElement
  expect(within(teams).queryByText(/this month/)).toBeNull()
  expect((within(teams).getByLabelText('Monthly budget ($)') as HTMLInputElement).value).toBe('')
})

test('a monthly budget is saved in dollars, and emptied it is cleared', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(true) },
    [`GET ${runners}`]: { body: [teamKey] },
    [`GET ${runners}/budgets`]: { body: [{ runnerId: teamKey.id, monthlyBudget: 10, spentThisMonth: 2 }] },
    [`PUT ${runners}/${teamKey.id}/budget`]: { status: 204 },
  })
  renderAt('/runners')

  const budget = await screen.findByLabelText('Monthly budget ($)')
  await waitFor(() => expect((budget as HTMLInputElement).value).toBe('10'))
  fireEvent.change(budget, { target: { value: '25.50' } })
  fireEvent.click(screen.getByRole('button', { name: 'Save budget' }))
  expect(await bodySent(requests, 'PUT')).toEqual({ monthlyBudget: 25.5 })

  requests.length = 0
  fireEvent.change(budget, { target: { value: '' } })
  fireEvent.click(screen.getByRole('button', { name: 'Save budget' }))
  expect(await bodySent(requests, 'PUT')).toEqual({ monthlyBudget: null })
})

test('a budget the Runner may not take says why', async () => {
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${runners}`]: { body: [subscription] },
    [`GET ${runners}/budgets`]: { body: [] },
    [`PUT ${runners}/${subscription.id}/budget`]: { status: 400, body: { title: 'A monthly budget is at most $1,000,000.', status: 400 } },
  })
  renderAt('/runners')

  fireEvent.change(await screen.findByLabelText('Monthly budget ($)'), { target: { value: '2000000' } })
  fireEvent.click(screen.getByRole('button', { name: 'Save budget' }))

  expect(await screen.findByText('A monthly budget is at most $1,000,000.')).toBeDefined()
})
