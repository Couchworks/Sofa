import type { components } from '@/api/schema'

type Proposal = components['schemas']['ProposalDetails']
type ProposalState = components['schemas']['ProposalState']

export const proposalStates: Record<ProposalState, string> = {
  Proposed: 'Proposed',
  Accepted: 'Accepted',
  Rejected: 'Rejected',
  Published: 'Published',
}

export function headingOf(proposal: Proposal) {
  return proposal.decision ? `Decision: ${proposal.decision.title}` : `Term: ${proposal.term?.name ?? ''}`
}

export function pullRequestOf(url: string) {
  const match = /^https:\/\/github\.com\/([^/]+\/[^/]+)\/pull\/(\d+)$/.exec(url)
  return match ? `${match[1]}#${match[2]}` : url
}
