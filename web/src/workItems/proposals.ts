import type { components } from '@/api/schema'

type Proposal = components['schemas']['ProposalDetails']
type ProposalState = components['schemas']['ProposalState']
type ProposalEdit = components['schemas']['ProposalEdit']

export type ProposalFields = {
  title: string
  context: string
  decision: string
  consideredOptions: string
  consequences: string
  name: string
  definition: string
  avoid: string
  section: string
}

export const proposalStates: Record<ProposalState, string> = {
  Proposed: 'Proposed',
  Accepted: 'Accepted',
  Rejected: 'Rejected',
  Published: 'Published',
}

export function headingOf(proposal: Proposal) {
  return proposal.decision ? `Decision: ${proposal.decision.title}` : `Term: ${proposal.term?.name ?? ''}`
}

export function stateOf(proposal: Proposal) {
  return proposal.edited && proposal.state !== 'Proposed' ? `${proposalStates[proposal.state]}, edited` : proposalStates[proposal.state]
}

export function pullRequestOf(url: string) {
  const match = /^https:\/\/github\.com\/([^/]+\/[^/]+)\/pull\/(\d+)$/.exec(url)
  return match ? `${match[1]}#${match[2]}` : url
}

export function sectionsOf(proposal: Proposal) {
  const { decision, term } = proposal
  const sections = decision
    ? [
        { label: 'Context', text: decision.context },
        { label: 'Decision', text: decision.decision },
        { label: 'Considered options', text: decision.consideredOptions },
        { label: 'Consequences', text: decision.consequences },
        { label: 'Supersedes', text: decision.supersedes ? `Decision ${String(decision.supersedes)}` : '' },
      ]
    : [
        { label: 'Definition', text: term?.definition ?? '' },
        { label: 'Words to avoid', text: term?.avoid?.join(', ') ?? '' },
        { label: 'Section of the glossary', text: term?.section ?? '' },
        { label: 'Redefines', text: term?.redefines ?? '' },
      ]
  return sections.filter((section) => section.text.trim().length > 0)
}

export function waitsAtTheGate(proposal: Proposal) {
  return proposal.waitsAtTheGate && proposal.state === 'Proposed'
}

export function onTheGateOf(proposals: Proposal[], runId: string) {
  return proposals.filter((proposal) => proposal.runId === runId || waitsAtTheGate(proposal))
}

export function heldBackOf(onTheGate: Proposal[], unticked: string[]) {
  return onTheGate.filter((proposal) => (waitsAtTheGate(proposal) && unticked.includes(proposal.id)) || proposal.edited).map((proposal) => proposal.id)
}

export function fieldsOf({ decision, term }: Proposal): ProposalFields {
  return {
    title: decision?.title ?? '',
    context: decision?.context ?? '',
    decision: decision?.decision ?? '',
    consideredOptions: decision?.consideredOptions ?? '',
    consequences: decision?.consequences ?? '',
    name: term?.name ?? '',
    definition: term?.definition ?? '',
    avoid: term?.avoid?.join(', ') ?? '',
    section: term?.section ?? '',
  }
}

export function editOf({ decision, term }: Proposal, fields: ProposalFields): ProposalEdit {
  const trimmed = Object.fromEntries(Object.entries(fields).map(([name, value]) => [name, value.trim()])) as ProposalFields
  if (decision) {
    const { title, context, consideredOptions, consequences } = trimmed
    return { decision: { title, context, decision: trimmed.decision, consideredOptions, consequences, supersedes: decision.supersedes ?? null }, term: null }
  }
  const avoid = trimmed.avoid.split(',').map((word) => word.trim()).filter(Boolean)
  return { decision: null, term: { name: trimmed.name, definition: trimmed.definition, avoid, section: trimmed.section, redefines: term?.redefines ?? null } }
}

export function outcomeOf(proposal: Proposal) {
  if (proposal.state === 'Rejected') return `It was rejected: ${proposal.reason ?? 'no reason given.'}`
  if (proposal.state === 'Published') return `It was accepted${proposal.edited ? ', edited,' : ''} and Published.`
  if (proposal.state === 'Accepted') return `It was accepted${proposal.edited ? ', edited' : ''}, and is Published once its pull request merges.`
  return 'It is still open.'
}
