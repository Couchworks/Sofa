import type { components } from '@/api/schema'

type WorkItem = components['schemas']['WorkItemDetails']

export function isTheShowcaserRunning(workItem: WorkItem) {
  return workItem.runs.some((run) => run.phase === 'Showcase' && !run.endedAt)
}

function isShowcasingAnew(workItem: WorkItem) {
  return workItem.state === 'AwaitsPreview' || workItem.waiting?.kind === 'PreviewNotReady' || isTheShowcaserRunning(workItem)
}

export function guidesOf(workItem: WorkItem) {
  const anew = isShowcasingAnew(workItem)
  const earlier = [...(workItem.earlierGuides ?? [])]
  if (anew && workItem.guide) earlier.push(workItem.guide)
  return { current: anew ? undefined : (workItem.guide ?? undefined), earlier: earlier.reverse() }
}
