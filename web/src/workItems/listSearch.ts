import type { components } from '@/api/schema'

type Listed = Pick<components['schemas']['ListedWorkItem'], 'projectKey' | 'state'>

type WorkItemState = components['schemas']['WorkItemState']
type PhaseName = components['schemas']['PhaseName']

const everyState: WorkItemState[] = [
  'AwaitsDelegation',
  'Running',
  'AwaitsAnswer',
  'AwaitsApproval',
  'AwaitsPullRequest',
  'AwaitsUser',
  'Blocked',
  'AwaitsChildren',
  'Done',
  'AwaitsIntegrationBranch',
  'QueuedToMerge',
  'AwaitsPreview',
  'AwaitsValidation',
]

const waitingForAUser: WorkItemState[] = ['AwaitsDelegation', 'AwaitsAnswer', 'AwaitsApproval', 'AwaitsUser', 'AwaitsValidation']

export const stateChoices = {
  open: { label: 'Not done', states: everyState.filter((state) => state !== 'Done') },
  waiting: { label: 'Waiting for a User', states: waitingForAUser },
  underWay: { label: 'Under way', states: everyState.filter((state) => state !== 'Done' && !waitingForAUser.includes(state)) },
  done: { label: 'Done', states: ['Done'] as WorkItemState[] },
  all: { label: 'Every state', states: [] as WorkItemState[] },
}

export const phases: PhaseName[] = ['Triage', 'Spec', 'Plan', 'Implement', 'Review', 'Integrate', 'Showcase']

export const sortableColumns = ['key', 'title', 'state', 'phase', 'openedAt'] as const

type StateChoice = keyof typeof stateChoices
type SortableColumn = (typeof sortableColumns)[number]

export type WorkItemListSearch = {
  state?: StateChoice
  phase?: PhaseName
  project?: string
  delegatedBy?: string
  sort?: SortableColumn
  ascending?: boolean
}

const oneOf = <T extends string>(choices: readonly T[], value: unknown) => (choices.includes(value as T) ? (value as T) : undefined)
const text = (value: unknown) => (typeof value === 'string' && value.length > 0 ? value : undefined)

export function listSearchOf(search: Record<string, unknown>): WorkItemListSearch {
  return {
    state: oneOf(Object.keys(stateChoices) as StateChoice[], search.state),
    phase: oneOf(phases, search.phase),
    project: text(search.project),
    delegatedBy: text(search.delegatedBy),
    sort: oneOf(sortableColumns, search.sort),
    ascending: search.ascending === true || search.ascending === 'true' ? true : undefined,
  }
}

export function filtersOf(search: WorkItemListSearch) {
  return {
    state: stateChoices[search.state ?? 'open'].states,
    phase: search.phase ? [search.phase] : [],
    project: search.project ? [search.project] : [],
    delegatingUser: search.delegatedBy,
  }
}

export function sortingOf(search: WorkItemListSearch) {
  return [{ id: search.sort ?? 'openedAt', desc: !search.ascending }]
}

export function searchSortedBy(search: WorkItemListSearch, sorting: { id: string; desc: boolean }[]): WorkItemListSearch {
  const [first] = sorting
  const sort = oneOf(sortableColumns, first?.id)
  return { ...search, sort: sort === 'openedAt' ? undefined : sort, ascending: first && !first.desc ? true : undefined }
}

export const tallied = ['waiting', 'underWay', 'done'] as const

export function tallyOf(workItems: Listed[], projectKey: string) {
  const ofTheProject = workItems.filter((workItem) => workItem.projectKey === projectKey)
  const countOf = (choice: (typeof tallied)[number]) => ofTheProject.filter((workItem) => stateChoices[choice].states.includes(workItem.state)).length
  return { waiting: countOf('waiting'), underWay: countOf('underWay'), done: countOf('done') }
}
