import { renderAt } from '@/test/renderAt'
import { act, fireEvent, screen, waitFor, within } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { bodySent, fakeGateway, sent } from '@/test/fakeGateway'
import { liveServer } from '@/test/liveServer'
import { me } from '@/test/signedIn'
import { answer, aPlannerGoneWrong, api, asking, awaitingTheSpec, theSpec, workItemApi } from '@/test/workItems'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

const inbox = `${api}/inbox`

function item(kind: string, overrides: Record<string, unknown> = {}) {
  return {
    id: `item-${kind}`,
    kind,
    for: 'TheUser',
    subjectId: 'q1',
    projectKey: 'DEMO',
    workItemKey: 'DEMO-1',
    title: 'DEMO-1: Add a dark mode toggle',
    detail: 'Its Spec Run asked: Should the toggle follow the system setting by default?',
    url: 'https://github.com/acme/demo/issues/12',
    raisedAt: '2026-11-28T09:03:00Z',
    ...overrides,
  }
}

test('an empty Inbox says what would come to it', async () => {
  fakeGateway({ 'GET /api/me': { body: me(false) }, [`GET ${inbox}`]: { body: [] } })

  renderAt('/inbox')

  expect(await screen.findByText(/Nothing waits for you/)).toBeDefined()
})

test('a Question is answered from the Inbox', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${inbox}`]: { body: [item('Question')] },
    [`GET ${workItemApi}`]: { body: asking },
    [`POST ${workItemApi}/questions/q1/answer`]: { body: awaitingTheSpec },
  })
  renderAt('/inbox/item-Question')

  const card = await screen.findByLabelText('DEMO-1: Add a dark mode toggle')
  expect(within(card).getByRole('link', { name: 'DEMO-1: Add a dark mode toggle' }).getAttribute('href')).toBe('/work-items/DEMO-1')
  const form = await within(card).findByRole('form', { name: "Answer DEMO-1's Question" })
  expect(within(form).getByText('Should the toggle follow the system setting by default?')).toBeDefined()
  answer(form, 'Yes, follow it.')

  expect(await bodySent(requests, 'POST')).toEqual({ answer: 'Yes, follow it.' })
})

test('a Gate shows the spec’s summary, then all of it with its screenshot, and is approved', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${inbox}`]: { body: [item('Approval', { subjectId: 'run-spec-2', detail: 'Its Spec waits for a User’s approval.' })] },
    [`GET ${workItemApi}`]: { body: awaitingTheSpec },
    [`GET ${api}/runs/run-spec-2/contribution`]: { body: theSpec },
    [`GET ${api}/runs/run-spec-2/contribution/attachments/att1`]: { body: 'png' },
    [`POST ${workItemApi}/phases/Spec/approval`]: { body: { ...awaitingTheSpec, state: 'Running', waiting: null } },
  })
  renderAt('/inbox/item-Approval')

  fireEvent.click(await screen.findByRole('button', { name: 'Read it all' }))
  expect(await screen.findByRole('heading', { name: 'The spec' })).toBeDefined()
  expect(screen.getByText('It follows the system setting')).toBeDefined()
  expect((await screen.findByRole('img', { name: 'mock-up.png' })).getAttribute('src')).toMatch(/^data:image\/png;base64,/)
  fireEvent.click(screen.getByRole('button', { name: 'Approve the Spec' }))

  expect(new URL((await sent(requests, 'POST')).url).pathname).toBe(`${workItemApi}/phases/Spec/approval`)
  expect(await screen.findByText('Approved.')).toBeDefined()
})

test('a Gate is sent back with a comment', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${inbox}`]: { body: [item('Approval', { subjectId: 'run-spec-2' })] },
    [`GET ${workItemApi}`]: { body: awaitingTheSpec },
    [`GET ${api}/runs/run-spec-2/contribution`]: { body: { ...theSpec, attachments: [] } },
    [`POST ${workItemApi}/phases/Spec/sending-back`]: { body: awaitingTheSpec },
  })
  renderAt('/inbox/item-Approval')

  const sendBack = await screen.findByRole('button', { name: 'Send back' })
  expect((sendBack as HTMLButtonElement).disabled).toBe(true)
  fireEvent.change(screen.getByLabelText(/send it back/), { target: { value: 'Keep the toggle in the header.' } })
  fireEvent.click(sendBack)

  expect(await bodySent(requests, 'POST')).toEqual({ comment: 'Keep the toggle in the header.' })
})

test('a Run gone wrong is retried from the Inbox', async () => {
  const goneWrong = {
    ...asking,
    state: 'AwaitsUser',
    waiting: { waitId: 'run-spec-1', kind: 'RunGoneWrong', why: 'Its Spec Run ended Refused: Sign in again.', since: '2026-11-28T09:03:00Z' },
  }
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${inbox}`]: { body: [item('RunGoneWrong', { subjectId: 'run-spec-1', detail: goneWrong.waiting.why })] },
    [`GET ${workItemApi}`]: { body: goneWrong },
    [`POST ${api}/runs/run-spec-1/retry`]: { body: {} },
  })
  renderAt('/inbox/item-RunGoneWrong')

  fireEvent.click(await screen.findByRole('button', { name: 'Retry' }))

  expect(new URL((await sent(requests, 'POST')).url).pathname).toBe(`${api}/runs/run-spec-1/retry`)
})

test('a Panel’s Run gone wrong is gone on without from the Inbox, beside Retry', async () => {
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${inbox}`]: { body: [item('RunGoneWrong', { subjectId: 'run-robust', detail: aPlannerGoneWrong.waiting.why })] },
    [`GET ${workItemApi}`]: { body: aPlannerGoneWrong },
    [`POST ${workItemApi}/runs/run-robust/going-on-without`]: { body: aPlannerGoneWrong },
  })
  renderAt('/inbox/item-RunGoneWrong')

  expect(await screen.findByRole('button', { name: 'Retry' })).toBeDefined()
  expect(screen.getByText(/the Lead synthesises the plans that finished without it/)).toBeDefined()
  fireEvent.click(screen.getByRole('button', { name: 'Go on without it' }))

  expect(new URL((await sent(requests, 'POST')).url).pathname).toBe(`${workItemApi}/runs/run-robust/going-on-without`)
})

test('a Run gone wrong that isn’t a Panel’s offers Retry only', async () => {
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${inbox}`]: { body: [item('RunGoneWrong', { subjectId: 'run-spec-1' })] },
    [`GET ${workItemApi}`]: {
      body: { ...asking, state: 'AwaitsUser', waiting: { waitId: 'run-spec-1', kind: 'RunGoneWrong', why: 'Its Spec Run ended Lost.', since: '2026-11-28T09:03:00Z', mayGoOnWithoutIt: false } },
    },
  })
  renderAt('/inbox/item-RunGoneWrong')

  expect(await screen.findByRole('button', { name: 'Retry' })).toBeDefined()
  expect(screen.queryByRole('button', { name: 'Go on without it' })).toBeNull()
})

test('a pull request closed unmerged links to it', async () => {
  const closed = {
    ...asking,
    state: 'AwaitsUser',
    waiting: { waitId: 'w-pr', kind: 'PullRequestClosedUnmerged', why: 'Its pull request was closed without being merged.', since: '2026-11-28T09:03:00Z' },
    pullRequest: { repository: 'acme/demo', number: 7, url: 'https://github.com/acme/demo/pull/7', state: 'ClosedUnmerged' },
  }
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${inbox}`]: { body: [item('PullRequestClosedUnmerged', { subjectId: 'w-pr' })] },
    [`GET ${workItemApi}`]: { body: closed },
  })
  renderAt('/inbox/item-PullRequestClosedUnmerged')

  expect((await screen.findByRole('link', { name: 'acme/demo#7' })).getAttribute('href')).toBe('https://github.com/acme/demo/pull/7')
})

test('a pull request that conflicts is resolved from the Inbox, which starts a Run to merge the main branch in', async () => {
  const conflicting = {
    ...asking,
    state: 'AwaitsUser',
    phase: 'Implement',
    waiting: {
      waitId: 'w-conflict',
      kind: 'PullRequestConflicting',
      why: 'Its pull request https://github.com/acme/demo/pull/7 conflicts with the main branch.',
      since: '2026-11-28T09:03:00Z',
    },
    pullRequest: { repository: 'acme/demo', number: 7, url: 'https://github.com/acme/demo/pull/7', state: 'Open', intoDefaultBranch: true },
  }
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${inbox}`]: { body: [item('PullRequestConflicting', { subjectId: 'w-conflict', detail: conflicting.waiting.why })] },
    [`GET ${workItemApi}`]: { body: conflicting },
    [`POST ${workItemApi}/pull-request/resolution`]: { body: { ...conflicting, state: 'Running', waiting: null } },
  })
  renderAt('/inbox/item-PullRequestConflicting')

  expect(await screen.findByRole('region', { name: 'Pull request conflicts' })).toBeDefined()
  expect((await screen.findByRole('link', { name: 'acme/demo#7' })).getAttribute('href')).toBe('https://github.com/acme/demo/pull/7')
  fireEvent.click(screen.getByRole('button', { name: 'Resolve' }))

  expect(new URL((await sent(requests, 'POST')).url).pathname).toBe(`${workItemApi}/pull-request/resolution`)
})

test('a Request waiting for a delegating User and a sign-in ending say what to do, with no Work Item', async () => {
  fakeGateway({
    'GET /api/me': { body: me(true) },
    [`GET ${inbox}`]: {
      body: [
        item('RequestAwaitingDelegation', {
          for: 'TheWorkspacesAdmins',
          workItemKey: null,
          title: 'Something from outside',
          detail: 'acme/demo#20 was labelled by mallory, whose GitHub account is linked to no User of the Workspace.',
          url: 'https://github.com/acme/demo/issues/20',
        }),
        item('SubscriptionSignInEnding', {
          projectKey: '',
          workItemKey: null,
          title: "Ada's Max's sign-in ends soon",
          detail: 'Run `sofa runner login r1` on Sofa’s box to sign it in again.',
          url: '/runners',
        }),
      ],
    },
  })
  const { router } = renderAt('/inbox/item-RequestAwaitingDelegation')

  expect((await screen.findByRole('link', { name: 'The issue on GitHub' })).getAttribute('href')).toBe('https://github.com/acme/demo/issues/20')
  await router.navigate({ to: '/inbox/$itemId', params: { itemId: 'item-SubscriptionSignInEnding' } })
  expect(await screen.findByRole('heading', { name: "Ada's Max's sign-in ends soon" })).toBeDefined()
  expect(screen.getByRole('link', { name: 'Your Runners' }).getAttribute('href')).toBe('/runners')
})

test('a Publish whose merge GitHub refused waits for the Admins with its pull request and its Work Item', async () => {
  fakeGateway({
    'GET /api/me': { body: me(true) },
    [`GET ${inbox}`]: {
      body: [
        item('PublishRefused', {
          for: 'TheWorkspacesAdmins',
          subjectId: 'publish-1',
          title: "Not Published: Publish DEMO-1's decision: Saved filters live in the browser's storage",
          detail: "Sofa couldn't merge it: GitHub answered 405 to merging it: a review is required. Merge its pull request on GitHub to Publish it.",
          url: 'https://github.com/acme/demo/pull/41',
        }),
      ],
    },
  })
  renderAt('/inbox/item-PublishRefused')

  const card = await screen.findByRole('region', { name: "Not Published: Publish DEMO-1's decision: Saved filters live in the browser's storage" })
  expect(within(card).getByText(/^Not Published · since/)).toBeDefined()
  expect(within(card).getByRole('link', { name: /Not Published: Publish DEMO-1/ }).getAttribute('href')).toBe('/work-items/DEMO-1')
  expect(within(card).getByText(/Merge its pull request on GitHub to Publish it/)).toBeDefined()
  expect(within(card).getByRole('link', { name: 'The pull request on GitHub' }).getAttribute('href')).toBe('https://github.com/acme/demo/pull/41')
})

test('an item whose Work Item no longer waits for it says so', async () => {
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${inbox}`]: { body: [item('Question')] },
    [`GET ${workItemApi}`]: { body: { ...asking, state: 'Running', waiting: null } },
  })
  renderAt('/inbox/item-Question')

  expect(await screen.findByText(/It no longer waits for this/)).toBeDefined()
})

test('the Inbox changes as its items do, over the live connection', async () => {
  let reads = 0
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${inbox}`]: () => {
      reads++
      return { body: reads === 1 ? [] : [item('Question')] }
    },
    [`GET ${workItemApi}`]: { body: asking },
  })
  renderAt('/inbox')
  await screen.findByText(/Nothing waits for you/)

  act(() => liveServer.say('inboxChanged'))

  expect(await screen.findByRole('link', { name: /Add a dark mode toggle/ })).toBeDefined()
})

test('the Inbox lists its items grouped by kind and opens the one chosen beside them, at its own address', async () => {
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${inbox}`]: { body: [item('RunGoneWrong', { id: 'i2', workItemKey: 'DEMO-2', title: 'DEMO-2: Sort the list' }), item('Question', { id: 'i1' })] },
    [`GET ${workItemApi}`]: { body: asking },
  })
  const { router } = renderAt('/inbox')

  const list = await screen.findByRole('navigation', { name: 'Waiting for you' })
  expect(within(list).getAllByRole('heading').map((group) => group.textContent)).toEqual(['Question · 1', 'Run gone wrong · 1'])
  expect(screen.getByText('Choose an item to see it and act on it.')).toBeDefined()

  fireEvent.click(within(list).getByRole('link', { name: /Add a dark mode toggle/ }))

  await waitFor(() => expect(router.state.location.pathname).toBe('/inbox/i1'))
  expect(await screen.findByRole('form', { name: "Answer DEMO-1's Question" })).toBeDefined()
})

test('acting on an item that then leaves the Inbox opens the next one', async () => {
  let reads = 0
  fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${inbox}`]: () => ({
      body: ++reads === 1 ? [item('Question', { id: 'i1' }), item('Question', { id: 'i2', workItemKey: 'DEMO-2', title: 'DEMO-2: Sort the list' })] : [item('Question', { id: 'i2', workItemKey: 'DEMO-2', title: 'DEMO-2: Sort the list' })],
    }),
    [`GET ${workItemApi}`]: { body: asking },
    [`GET ${api}/projects/DEMO/work-items/DEMO-2`]: { body: { ...asking, key: 'DEMO-2' } },
  })
  const { router } = renderAt('/inbox/i1')
  await screen.findByRole('form', { name: "Answer DEMO-1's Question" })

  act(() => liveServer.say('inboxChanged'))

  await waitFor(() => expect(router.state.location.pathname).toBe('/inbox/i2'))
})

test('Validate in the Inbox opens the root’s guide and Accepts it', async () => {
  const head = '7c3e1a9b5d2f4e6a8c0b1d3f5a7c9e2b4d6f8a0c'
  const why = 'Validate DEMO-1: its Validation guide and its Preview show what changed at 7c3e1a9. Accept it to merge it into the main branch, or file a Correction.'
  const awaiting = {
    ...awaitingTheSpec,
    phase: 'Validate',
    state: 'AwaitsValidation',
    validation: { mode: 'Gated', modeChosenForTheRequest: false, head, standing: null, accept: null, mergeStarted: false },
    waiting: { waitId: 'w-validate', kind: 'Validation', why, since: '2026-12-05T09:00:00Z' },
  }
  const { requests } = fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${inbox}`]: { body: [item('Validation', { for: 'TheProjectsUsers', subjectId: 'w-validate', title: 'Validate DEMO-1: Add a dark mode toggle', detail: why })] },
    [`GET ${workItemApi}`]: { body: awaiting },
    [`POST ${workItemApi}/validation/accept`]: { body: { ...awaiting, state: 'QueuedToMerge', waiting: null } },
  })
  renderAt('/inbox/item-Validation')

  const card = await screen.findByLabelText('Validate DEMO-1: Add a dark mode toggle')
  expect((await within(card).findByRole('link', { name: 'Open its Validation guide' })).getAttribute('href')).toBe('/work-items/DEMO-1/validation')
  fireEvent.click(within(card).getByRole('button', { name: 'Accept' }))

  expect(await bodySent(requests, 'POST')).toEqual({ head })
})
