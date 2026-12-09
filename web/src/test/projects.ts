import { workspaceId } from './signedIn'

export const solo = { pattern: 'Solo', panel: [], discussionRounds: null, fixRounds: null }

export const theDemo = {
  key: 'DEMO',
  name: 'The demo',
  requests: { connectionId: 'c1', repository: 'acme/demo', label: 'sofa', keepsIssueState: false },
  code: { connectionId: 'c1', repositories: ['acme/demo'] },
  vendorOrder: ['Anthropic', 'OpenAI'],
}

export function theDefaultFlowWithItsPlanBy(panel: string[], discussionRounds: number) {
  return [
    { ...solo, name: 'Triage', instructions: 'Pick its Track.', position: 0, castAgentId: 'a1', gate: 'Auto', sandbox: 'ReadOnly' },
    { ...solo, name: 'Spec', instructions: 'Write the spec.', position: 1, castAgentId: 'a2', gate: 'Approve', sandbox: 'ReadOnly' },
    {
      name: 'Plan', instructions: 'Write the plan.', position: 2, pattern: 'Panel', castAgentId: 'a2', gate: 'Approve', sandbox: 'ReadOnly',
      panel, discussionRounds, fixRounds: null,
    },
    { ...solo, name: 'Implement', instructions: 'Build it.', position: 3, castAgentId: 'a3', gate: 'Auto', sandbox: 'OwnBranch' },
  ]
}

export function aConnectionReaching(...repositories: string[]) {
  return {
    [`GET /api/workspaces/${workspaceId}/connections`]: {
      body: [{ id: 'c1', system: 'GitHub', account: 'acme', accountType: 'Organization', addedAt: '2026-11-27T12:00:00Z', suspended: false }],
    },
    [`GET /api/workspaces/${workspaceId}/connections/c1/repositories`]: {
      body: repositories.map((fullName) => ({ fullName, private: fullName !== 'acme/demo' })),
    },
  }
}
