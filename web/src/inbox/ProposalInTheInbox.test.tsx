import { renderAt } from '@/test/renderAt'
import { fireEvent, screen, within } from '@testing-library/react'
import { expect, test, vi } from 'vitest'
import { bodySent, fakeGateway, sent } from '@/test/fakeGateway'
import { me } from '@/test/signedIn'
import { aProposal, savedFilter } from '@/test/proposals'
import { api } from '@/test/workItems'
import type { components } from '@/api/schema'

vi.mock('@/auth/session', async () => (await import('@/test/signedIn')).signedInSession)

type Proposal = components['schemas']['ProposalDetails']

const ofTheSpec = aProposal('p9', { runId: 'run-spec-2', phase: 'Spec', decision: null, term: { ...savedFilter, redefines: 'Filter' } })
const proposalApi = `${api}/proposals/p9`

const anItem = {
  id: 'item-Proposal',
  kind: 'Proposal',
  for: 'TheProjectsUsers',
  subjectId: 'p9',
  projectKey: 'DEMO',
  workItemKey: 'DEMO-1',
  title: 'Proposal from DEMO-1',
  detail: 'Term: Saved filter',
  url: '/work-items/DEMO-1',
  raisedAt: '2026-11-28T09:13:00Z',
}

function gateway(proposal: Proposal | null) {
  return fakeGateway({
    'GET /api/me': { body: me(false) },
    [`GET ${api}/inbox`]: { body: [anItem] },
    [`GET ${proposalApi}`]: proposal ? { body: proposal } : { status: 404, body: { title: 'No such proposal.', status: 404 } },
    [`POST ${proposalApi}/acceptance`]: { body: { ...ofTheSpec, state: 'Accepted' } },
    [`POST ${proposalApi}/rejection`]: { body: { ...ofTheSpec, state: 'Rejected', reason: 'Not now.' } },
  })
}

async function theItem() {
  const item = await screen.findByRole('region', { name: 'Proposal from DEMO-1' })
  await within(item).findByText('Term: Saved filter', { selector: 'h3' })
  return item
}

test('a proposal in the Inbox shows itself in full and the Work Item and Phase it came from, and is accepted as it is', async () => {
  const { requests } = gateway(ofTheSpec)
  renderAt('/inbox/item-Proposal')
  const item = await theItem()

  expect(within(item).getByText('A Filter a User named to pick again.')).toBeDefined()
  expect(within(item).getByText('bookmark, preset')).toBeDefined()
  expect(within(item).getByText('Language')).toBeDefined()
  expect(within(item).getByText('Redefines')).toBeDefined()
  expect(within(item).getByText(/Proposed by the Spec of/)).toBeDefined()
  expect(within(item).getByRole('link', { name: 'DEMO-1' }).getAttribute('href')).toBe('/work-items/DEMO-1')
  fireEvent.click(within(item).getByRole('button', { name: 'Accept' }))

  const accepted = await sent(requests, 'POST')
  expect(new URL(accepted.url).pathname).toBe(`${proposalApi}/acceptance`)
  expect(accepted.headers.get('content-type')).toBe('application/json')
  expect(await accepted.json()).toEqual({ decision: null, term: null })
})

test('a proposal is edited, then accepted as edited', async () => {
  const { requests } = gateway(ofTheSpec)
  renderAt('/inbox/item-Proposal')
  const item = await theItem()

  fireEvent.click(within(item).getByRole('button', { name: 'Edit and accept… Term: Saved filter' }))
  const editor = await screen.findByRole('form', { name: 'Edit Term: Saved filter' })
  fireEvent.change(within(editor).getByLabelText('Words to avoid, separated by commas'), { target: { value: 'bookmark, preset, favourite' } })
  fireEvent.click(within(editor).getByRole('button', { name: 'Accept as edited' }))

  expect(await bodySent(requests, 'POST')).toEqual({ decision: null, term: { ...savedFilter, avoid: ['bookmark', 'preset', 'favourite'], redefines: 'Filter' } })
})

test('a proposal is rejected only with a reason', async () => {
  const { requests } = gateway(ofTheSpec)
  renderAt('/inbox/item-Proposal')
  const item = await theItem()

  fireEvent.click(within(item).getByRole('button', { name: 'Reject…' }))
  const reject = within(item).getByRole('button', { name: 'Reject' })
  expect((reject as HTMLButtonElement).disabled).toBe(true)
  fireEvent.change(within(item).getByLabelText(/Why reject it/), { target: { value: 'Saved filters are out of scope.' } })
  fireEvent.click(reject)

  const rejected = await sent(requests, 'POST')
  expect(new URL(rejected.url).pathname).toBe(`${proposalApi}/rejection`)
  expect(await rejected.json()).toEqual({ reason: 'Saved filters are out of scope.' })
})

test('a proposal decided already says what became of it instead of offering to decide it', async () => {
  gateway({ ...ofTheSpec, state: 'Rejected', reason: 'Saved filters are out of scope.' })
  renderAt('/inbox/item-Proposal')
  const item = await theItem()

  expect(within(item).getByText('It was rejected: Saved filters are out of scope.')).toBeDefined()
  expect(within(item).queryByRole('button', { name: 'Accept' })).toBeNull()
})

test('a proposal Sofa no longer keeps says so', async () => {
  gateway(null)
  renderAt('/inbox/item-Proposal')

  expect(await screen.findByText('Term: Saved filter. Sofa no longer keeps it.')).toBeDefined()
})
