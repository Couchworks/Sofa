import raw from './api.json'

const api = raw as Record<string, any>
const ws = '/api/workspaces/ws'

export const me = api['/api/me']
export const inbox: any[] = api[`${ws}/inbox`]
export const projects: any[] = api[`${ws}/projects`]
export const runners: any[] = api[`${ws}/runners`]
export const users: any[] = api[`${ws}/users`]
export const teams: any[] = api[`${ws}/teams`]
export const runs: any[] = api[`${ws}/runs`]
export const connections: any[] = api[`${ws}/connections`]
export const gitHubApp = api[`${ws}/github-app`]

export const project = (key: string) => api[`${ws}/projects/${key}`]

export const workItems: any[] = projects.flatMap((p) => (api[`${ws}/projects/${p.key}/work-items`] ?? []).map((w: any) => ({ ...w, projectKey: p.key })))

export function workItem(key: string) {
  const projectKey = key.split('-')[0]
  return api[`${ws}/projects/${projectKey}/work-items/${key}`]
}

export const hasWorkItem = (key: string) => Boolean(workItem(key))

export const run = (id: string) => runs.find((r) => r.id === id)
export const contribution = (id: string) => api[`${ws}/runs/${id}/contribution`]
export const transcript = (id: string) => api[`${ws}/runs/${id}/transcript`]

export const agentName = (id: string) => {
  for (const p of projects) {
    const agent = project(p.key)?.agents.find((a: any) => a.id === id)
    if (agent) return agent.name
  }
  return 'Agent'
}

export const workItemOfRun = (r: any) => workItems.find((w) => workItem(w.key)?.id === r.workItemId)

export const stateWords: Record<string, string> = {
  AwaitsDelegation: 'Waiting for a delegating User',
  AwaitsRunner: 'Waiting for a Runner',
  Running: 'Running',
  AwaitsApproval: 'Waiting for approval',
  AwaitsUser: 'Waiting for a User',
  AwaitsPullRequest: 'Waiting for its pull request',
  Blocked: 'Blocked',
  Done: 'Done',
}

export const waitsOnAUser = (state: string) => state === 'AwaitsApproval' || state === 'AwaitsUser' || state === 'AwaitsDelegation'

export const moment = (at?: string | null) =>
  at ? new Date(at).toLocaleString('en-GB', { day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' }) : ''

export const since = (at?: string | null) => {
  if (!at) return ''
  const minutes = Math.round((Date.parse('2026-12-03T13:00:00Z') - Date.parse(at)) / 60000)
  if (minutes < 60) return `${minutes} min ago`
  if (minutes < 60 * 24) return `${Math.round(minutes / 60)} h ago`
  return `${Math.round(minutes / 60 / 24)} days ago`
}

export const kindWords: Record<string, string> = {
  Approval: 'Gate',
  Question: 'Question',
  RunGoneWrong: 'Run gone wrong',
  ReviewPastItsRounds: 'Review past its rounds',
  PullRequestClosed: 'Pull request closed',
  AwaitsDelegation: 'Needs a delegating User',
  SignInEnding: 'Sign-in ending',
}
