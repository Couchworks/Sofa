import type { components } from '@/api/schema'

type Proposal = components['schemas']['ProposalDetails']

const proposed = {
  workItemId: 'w1',
  workItemKey: 'DEMO-1',
  runId: 'run-synthesis',
  phase: 'Plan',
  term: null,
  reason: null,
  pullRequestUrl: null,
  proposedAt: '2026-11-28T09:30:00Z',
  waitsAtTheGate: false,
  edited: false,
  decidedByUserId: null,
  decidedAt: null,
} as const

export const decision = (title: string) => ({
  title,
  context: 'A User saves a filter to pick it again.',
  decision: `${title}.`,
  consideredOptions: '- A table on the server',
  consequences: '- It stays on its device',
})

export const savedFilter = { name: 'Saved filter', definition: 'A Filter a User named to pick again.', avoid: ['bookmark', 'preset'], section: 'Language' }

export function aProposal(id: string, overrides: Partial<Proposal> = {}): Proposal {
  return { ...proposed, id, place: 1, decision: decision('Saved filters live in the browser’s storage'), state: 'Proposed', ...overrides }
}

export const proposals: Proposal[] = [
  aProposal('p1'),
  aProposal('p2', { place: 2, decision: decision('A saved filter is named by the User'), state: 'Rejected', reason: 'A name is asked only once two are saved.' }),
  aProposal('p3', { place: 3, decision: null, term: savedFilter, state: 'Published', pullRequestUrl: 'https://github.com/acme/demo/pull/41' }),
]
