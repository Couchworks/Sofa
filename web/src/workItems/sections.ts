import type { components } from '@/api/schema'

type WorkItem = components['schemas']['WorkItemDetails']
type PhaseName = components['schemas']['PhaseName']

export const sections = ['overview', 'spec', 'plan', 'validation', 'children', 'findings', 'questions', 'pull-request'] as const

export type Section = (typeof sections)[number]

export function lastEndOf(workItem: WorkItem, phase: PhaseName) {
  return workItem.phaseEnds.filter((end) => end.phase === phase).at(-1)
}

export function sectionsOf(workItem: WorkItem): { section: Section; label: string; count?: number }[] {
  return [
    { section: 'overview' as const, label: 'Overview', shown: true },
    { section: 'spec' as const, label: 'Spec', shown: Boolean(lastEndOf(workItem, 'Spec')) },
    { section: 'plan' as const, label: 'Plan', shown: Boolean(lastEndOf(workItem, 'Plan')) },
    { section: 'validation' as const, label: 'Validation', shown: !workItem.root && (workItem.phase === 'Showcase' || workItem.phase === 'Validate' || Boolean(workItem.guide)) },
    { section: 'children' as const, label: 'Children', count: workItem.children?.length ?? 0, shown: (workItem.children?.length ?? 0) > 0 },
    { section: 'findings' as const, label: 'Findings', count: workItem.findings?.length ?? 0, shown: (workItem.findings?.length ?? 0) > 0 },
    { section: 'questions' as const, label: 'Questions', count: workItem.questions.length, shown: workItem.questions.length > 0 },
    { section: 'pull-request' as const, label: 'Pull request', shown: Boolean(workItem.pullRequest) },
  ]
    .filter(({ shown }) => shown)
    .map(({ section, label, count }) => ({ section, label, count }))
}

export function sectionOf(tab: string | undefined): Section | undefined {
  return tab === undefined ? 'overview' : sections.find((section) => section === tab)
}
