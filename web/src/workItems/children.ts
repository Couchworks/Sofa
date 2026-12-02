import type { components } from '@/api/schema'
import { together } from '@/lib/words'
import { workItemStates } from './words'

type ChildOfAWorkItem = components['schemas']['ChildOfAWorkItem']

export function waitOf(child: ChildOfAWorkItem) {
  if (child.waiting) return child.waiting.why
  if (child.state === 'Blocked') return `Blocked by ${together(child.blockedBy)}`
  return workItemStates[child.state]
}

export function onceDone(blockedBy: string[]) {
  return `once ${together(blockedBy)} ${blockedBy.length === 1 ? 'is' : 'are'} done`
}
