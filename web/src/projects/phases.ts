import type { components } from '@/api/schema'
import { panelRoleOf } from './panels'

type Phase = components['schemas']['PhaseDetails']
type Gate = components['schemas']['Gate']
type Sandbox = components['schemas']['Sandbox']
type PhaseConfiguration = components['schemas']['PhaseConfiguration']

export type PhaseChanges = {
  castAgentId: string
  panel: string[]
  discussionRounds: number | null
  fixRounds: number | null
  gate: Gate
  sandbox: Sandbox
  instructions: string
}

export function roundsOf(limit: Phase['discussionRounds']) {
  return limit == null ? null : Number(limit)
}

export function changesOf(phase: Phase): PhaseChanges {
  return {
    castAgentId: phase.castAgentId,
    panel: phase.panel,
    discussionRounds: roundsOf(phase.discussionRounds),
    fixRounds: roundsOf(phase.fixRounds),
    gate: phase.gate,
    sandbox: phase.sandbox,
    instructions: phase.instructions,
  }
}

export function phaseChangeOf(phase: Phase, changes: PhaseChanges): PhaseConfiguration {
  return {
    castAgentId: changes.castAgentId,
    gate: changes.gate,
    sandbox: changes.sandbox,
    instructions: changes.instructions,
    panel: panelRoleOf[phase.pattern] ? changes.panel : undefined,
    discussionRounds: changes.discussionRounds ?? undefined,
    fixRounds: changes.fixRounds ?? undefined,
  }
}
