import type { components } from '@/api/schema'
import { shortCommit } from './words'

type WorkItem = components['schemas']['WorkItemDetails']
type Accept = components['schemas']['AcceptDetails']

export function acceptedBy(accept: Accept, nameOf: (userId: string | null | undefined) => string) {
  if (accept.byUserId) return nameOf(accept.byUserId)
  return accept.byGitHubLogin ? `@${accept.byGitHubLogin} on GitHub` : 'a User on GitHub'
}

export function standingOf(item: WorkItem, nameOf: (userId: string | null | undefined) => string) {
  const validation = item.validation
  if (!validation) return null
  const at = validation.head ? ` at ${shortCommit(validation.head)}` : ''
  if (validation.standing === 'Unverified') return 'Merged Unverified: it waits for a User to Accept it or file a Correction.'
  if (validation.accept?.with) {
    const accepted = `Accepted with ${validation.accept.with} by ${acceptedBy(validation.accept, nameOf)}${at}`
    return item.state === 'Done'
      ? `${accepted}, merged in ${validation.accept.with}’s merge.`
      : `${accepted}: it reaches the main branch in ${validation.accept.with}’s merge.`
  }
  if (validation.accept && item.state === 'Done') return `Accepted by ${acceptedBy(validation.accept, nameOf)}${at}.`
  if (validation.accept) {
    return `Accepted by ${acceptedBy(validation.accept, nameOf)}${at}: ${validation.mergeStarted ? 'Sofa is merging it.' : 'Sofa merges it next.'}`
  }
  if (item.state === 'AwaitsValidation') return `Waiting for a User to Accept it${at}, or file a Correction.`
  if (item.state === 'QueuedToMerge' && item.phase === 'Validate') return 'Sofa merges it next, under Autonomous; a User validates it afterwards.'
  return null
}
