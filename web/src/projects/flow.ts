import type { components } from '@/api/schema'
import { together } from '@/lib/words'
import { gates, patterns, sandboxes } from './words'

type Phase = components['schemas']['PhaseDetails']
type Agent = components['schemas']['AgentDetails']

function nameIn(agents: Agent[], agentId: string) {
  return agents.find((agent) => agent.id === agentId)?.name ?? 'an Agent no longer in the Project'
}

export function castOf(phase: Phase, agents: Agent[]) {
  const lead = nameIn(agents, phase.castAgentId)
  const panel = phase.panel.map((agentId) => nameIn(agents, agentId))
  return phase.pattern === 'Solo' || panel.length === 0 ? lead : `${lead}, with ${together(panel)}`
}

function rounds(count: number, of: string) {
  if (count === 0) return `no ${of} rounds`
  return count === 1 ? `1 ${of} round` : `${count} ${of} rounds`
}

export function limitsOf(phase: Phase) {
  return [
    ...(phase.discussionRounds != null ? [rounds(Number(phase.discussionRounds), 'Discussion')] : []),
    ...(phase.fixRounds != null ? [rounds(Number(phase.fixRounds), 'fix')] : []),
  ]
}

export function settingsOf(phase: Phase) {
  return [patterns[phase.pattern], `${gates[phase.gate]} Gate`, sandboxes[phase.sandbox], ...limitsOf(phase)].join(' · ')
}
