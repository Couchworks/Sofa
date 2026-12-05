import { fireEvent, screen, within } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { bodySent, sent } from '@/test/fakeGateway'
import { openTheWorkItem } from '@/test/workItemPage'
import { ada, awaitingTheSpec, workItemApi } from '@/test/workItems'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

const head = '7c3e1a9b5d2f4e6a8c0b1d3f5a7c9e2b4d6f8a0c'
const pullRequest = { repository: 'acme/demo', number: 21, url: 'https://github.com/acme/demo/pull/21', state: 'Open', intoDefaultBranch: true, baseBranch: 'main' }
const gated = { mode: 'Gated', modeChosenForTheRequest: false, head, standing: null, accept: null, mergeStarted: false }

const awaitingValidation = {
  phase: 'Validate',
  state: 'AwaitsValidation',
  pullRequest,
  validation: gated,
  waiting: {
    waitId: 'w-validate',
    kind: 'Validation',
    why: 'Validate DEMO-1: its Validation guide and its Preview show what changed at 7c3e1a9. Accept it to merge it into the main branch, or file a Correction.',
    since: '2026-12-05T09:00:00Z',
  },
}

const acceptedToMerge = {
  phase: 'Validate',
  state: 'QueuedToMerge',
  pullRequest,
  validation: { ...gated, accept: { head, byUserId: ada, byGitHubLogin: null, at: '2026-12-05T09:10:00Z' } },
  waiting: {
    waitId: 'w-merge',
    kind: 'AcceptedToMerge',
    why: 'Accepted at 7c3e1a9: Sofa merges https://github.com/acme/demo/pull/21 into the main branch next. The Accept can be withdrawn until its merge starts.',
    since: '2026-12-05T09:10:00Z',
  },
}

test('a root waiting in Validate is accepted at the head it was shown at, and a Correction can’t be filed from Sofa yet', async () => {
  const { requests } = openTheWorkItem(awaitingValidation, {
    more: { [`POST ${workItemApi}/validation/accept`]: { body: { ...awaitingTheSpec, ...acceptedToMerge } } },
  })

  expect(await screen.findByText(awaitingValidation.waiting.why)).toBeDefined()
  expect(screen.getByText('Waiting for Validation')).toBeDefined()
  expect((screen.getByRole('button', { name: 'File a Correction' }) as HTMLButtonElement).disabled).toBe(true)
  fireEvent.click(screen.getByRole('button', { name: 'Accept' }))

  expect(await bodySent(requests, 'POST')).toEqual({ head })
  expect(await screen.findByText('Accepted.')).toBeDefined()
})

test('an Accept waiting for its merge can be withdrawn until the merge starts', async () => {
  const { requests } = openTheWorkItem(acceptedToMerge, {
    at: '/work-items/DEMO-1/validation',
    more: { [`DELETE ${workItemApi}/validation/accept`]: { body: { ...awaitingTheSpec, ...awaitingValidation } } },
  })

  const standing = await screen.findByRole('status', { name: 'Its Validation' })
  expect(standing.textContent).toBe('Accepted by Ada Lovelace at 7c3e1a9: Sofa merges it next.')
  fireEvent.click(screen.getByRole('button', { name: 'Withdraw the Accept' }))

  expect(new URL((await sent(requests, 'DELETE')).url).pathname).toBe(`${workItemApi}/validation/accept`)
})

test('an Accept whose merge has started can no longer be withdrawn', async () => {
  openTheWorkItem({ ...acceptedToMerge, validation: { ...acceptedToMerge.validation, mergeStarted: true } })

  expect(await screen.findByText(`${acceptedToMerge.waiting.why} Its merge has started.`)).toBeDefined()
  expect(screen.queryByRole('button', { name: 'Withdraw the Accept' })).toBeNull()
})

test.each([
  [{ state: 'Done', validation: { ...gated, standing: 'Unverified' } }, 'Merged Unverified: it waits for a User to Accept it or file a Correction.'],
  [
    { state: 'Done', validation: { ...gated, standing: 'Accepted', accept: { head, byUserId: null, byGitHubLogin: 'bo-gh', at: '2026-12-05T09:10:00Z' } } },
    'Accepted by @bo-gh on GitHub at 7c3e1a9.',
  ],
  [{ state: 'QueuedToMerge', validation: { ...gated, mode: 'Autonomous' } }, 'Sofa merges it next, under Autonomous; a User validates it afterwards.'],
])('the Validation section says where its Validation stands', async (workItem, said) => {
  openTheWorkItem({ phase: 'Validate', pullRequest, waiting: null, ...workItem }, { at: '/work-items/DEMO-1/validation' })

  expect((await screen.findByRole('status', { name: 'Its Validation' })).textContent).toBe(said)
})

test('a root’s header shows its Validation mode, which a User overrides for its Request', async () => {
  const { requests } = openTheWorkItem({ ...awaitingValidation }, {
    more: { [`PUT ${workItemApi}/validation/mode`]: { body: { ...awaitingTheSpec, ...awaitingValidation } } },
  })

  fireEvent.click(await screen.findByRole('button', { name: 'Gated, as its Project: change the Validation mode' }))
  fireEvent.click(await screen.findByRole('menuitemradio', { name: /^Autonomous/ }))

  expect(await bodySent(requests, 'PUT')).toEqual({ mode: 'Autonomous' })
})

test('a root following another mode than its Project’s goes back to its Project’s', async () => {
  const { requests } = openTheWorkItem({ ...awaitingValidation, validation: { ...gated, mode: 'Autonomous', modeChosenForTheRequest: true } }, {
    more: { [`PUT ${workItemApi}/validation/mode`]: { body: { ...awaitingTheSpec, ...awaitingValidation } } },
  })

  fireEvent.click(await screen.findByRole('button', { name: 'Autonomous: change the Validation mode' }))
  fireEvent.click(await screen.findByRole('menuitemradio', { name: 'As its Project' }))

  expect(await bodySent(requests, 'PUT')).toEqual({ mode: null })
})

test('a child shows no Validation mode of its own', async () => {
  openTheWorkItem({ validation: null, root: { key: 'DEMO-1', title: 'Root', id: 'r1' } }, { at: '/work-items/DEMO-1' })

  await screen.findByText('Waiting for approval')
  expect(screen.queryByRole('button', { name: /change the Validation mode/ })).toBeNull()
  expect(within(document.body).queryByText(/as its Project/)).toBeNull()
})
