import type { components } from '@/api/schema'

type WorkItemState = components['schemas']['WorkItemState']
type PhaseEndStanding = components['schemas']['PhaseEndStanding']
type RunState = components['schemas']['RunState']
type PatternStep = components['schemas']['PatternStep']

export const patternSteps: Record<PatternStep, string> = {
  Solo: 'One Agent',
  Panel: 'Panel: each Agent on its own, at once',
  Synthesis: 'Synthesis: the Lead weighs the Panel’s Contributions',
  Comment: 'Discussion: each Planner comments on the plan, agreeing or objecting',
  Revision: 'Revision: the Lead answers the objections, revising the plan or overruling them',
  Triage: 'Triage: the Lead settles each Finding as a fix, a follow-up or dismissed',
}

export const workItemStates: Record<WorkItemState, string> = {
  AwaitsDelegation: 'Waiting for a delegating User',
  Running: 'Running',
  AwaitsAnswer: 'Waiting for an answer',
  AwaitsApproval: 'Waiting for approval',
  AwaitsPullRequest: 'Waiting for its pull request',
  AwaitsUser: 'Waiting for a User',
  Blocked: 'Blocked by the work it waits on',
  AwaitsChildren: 'Waiting for its children',
  Done: 'Done',
  AwaitsIntegrationBranch: 'Waiting for its Integration branch',
  QueuedToMerge: 'Queued for Sofa to merge',
  AwaitsPreview: 'Waiting for its Preview',
  AwaitsValidation: 'Waiting for Validation',
  AwaitsTheStack: 'Accepted with the Request above it, merging with it',
}

type ValidationMode = components['schemas']['ValidationMode']

export const validationModes: Record<ValidationMode, string> = {
  Gated: 'Gated: it merges once a User Accepts it',
  Autonomous: 'Autonomous: it merges when its Flow ends, and waits Unverified for Validation',
}

export const standings: Record<PhaseEndStanding, string> = {
  WentOn: 'went on',
  AwaitsApproval: 'waiting for approval',
  Approved: 'approved',
  SentBack: 'sent back',
  Unverified: 'Unverified',
  Verified: 'looked at',
}

export const runStates: Record<RunState, string> = {
  Waiting: 'Waiting for a Runner',
  Running: 'Running',
  Finished: 'Finished',
  Failed: 'Failed',
  Lost: 'Lost',
  Stopped: 'Stopped',
  Refused: 'Refused',
}

export function isWaitingOnAUser(state: WorkItemState) {
  return state === 'AwaitsAnswer' || state === 'AwaitsApproval' || state === 'AwaitsUser' || state === 'AwaitsValidation'
}

export function shortCommit(commit: string) {
  return commit.slice(0, 7)
}
