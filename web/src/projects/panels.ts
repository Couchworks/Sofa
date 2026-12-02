import type { components } from '@/api/schema'

type Agent = components['schemas']['AgentDetails']
type AgentRole = components['schemas']['AgentRole']
type Pattern = components['schemas']['Pattern']

const smallestPanel = 2
const largestPanel = 5

export const panelRoleOf: Record<Pattern, AgentRole | null> = {
  Solo: null,
  Panel: 'Planner',
  ReviewAndTriage: 'Reviewer',
}

export function addableTo(panel: string[], agents: Agent[], role: AgentRole) {
  return agents.filter((agent) => agent.role === role && !panel.includes(agent.id))
}

export function swappableFor(agentId: string, panel: string[], agents: Agent[], role: AgentRole) {
  return agents.filter((agent) => agent.id === agentId || (agent.role === role && !panel.includes(agent.id)))
}

export function mayRemoveFrom(panel: string[]) {
  return panel.length > smallestPanel
}

export function mayAddTo(panel: string[]) {
  return panel.length < largestPanel
}
