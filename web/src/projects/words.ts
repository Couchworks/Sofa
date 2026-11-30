import type { components } from '@/api/schema'

type Gate = components['schemas']['Gate']
type Sandbox = components['schemas']['Sandbox']
type Pattern = components['schemas']['Pattern']

export const gates: Record<Gate, string> = {
  Auto: 'Auto',
  Approve: 'Approve',
  ReviewAfterwards: 'Review afterwards',
}

export const sandboxes: Record<Sandbox, string> = {
  ReadOnly: 'Read-only',
  OwnBranch: 'Pushes to its own branch',
  IntegrationBranch: 'Pushes to the Integration branch',
  ReadOnlyOnItsBranch: 'Read-only, on the Work Item’s branch',
}

export const patterns: Record<Pattern, string> = {
  Solo: 'Solo',
  Panel: 'Panel, then Synthesis and Discussion',
  ReviewAndTriage: 'Panel, then Review-and-triage',
}

export const projectPath = (projectKey: string) => `/projects/${encodeURIComponent(projectKey)}`

export const phasePath = (projectKey: string, phase: string) => `${projectPath(projectKey)}/phases/${encodeURIComponent(phase)}`
