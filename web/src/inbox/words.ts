import type { components } from '@/api/schema'
import { runnersPath } from '@/lib/paths'

type InboxItem = components['schemas']['InboxItemSummary']

export const kinds: Record<string, string> = {
  Question: 'Question',
  Approval: 'Gate to approve',
  RunGoneWrong: 'Run gone wrong',
  PullRequestClosedUnmerged: 'Pull request closed unmerged',
  PullRequestConflicting: 'Pull request conflicts',
  FixRoundsRunOut: 'Fix rounds run out',
  MergeRefused: 'Not merged by Sofa',
  PreviewNotReady: 'No Preview to show',
  Validation: 'Validate',
  AcceptedToMerge: 'Accepted, merging',
  Proposal: 'Proposal',
  PublishRefused: 'Not Published',
  RequestAwaitingDelegation: 'Waiting for a delegating User',
  SubscriptionSignInEnding: 'Sign-in ending',
  SubscriptionSignedOut: 'Signed out',
  RunnerBudgetNearlySpent: 'Budget nearly spent',
  RunnerBudgetSpent: 'Budget spent',
}

export function linkTextOf(item: InboxItem) {
  if (item.kind === 'RequestAwaitingDelegation') return 'The issue on GitHub'
  if (item.kind === 'PublishRefused') return 'The pull request on GitHub'
  if (item.kind.startsWith('RunnerBudget')) return 'Its budget on Runners'
  return item.url === runnersPath ? 'Your Runners' : 'Open it'
}
