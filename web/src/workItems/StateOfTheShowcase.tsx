import type { components } from '@/api/schema'
import { isTheShowcaserRunning } from './guides'
import { PreviewOfTheWorkItem } from './PreviewOfTheWorkItem'

type WorkItem = components['schemas']['WorkItemDetails']

export function StateOfTheShowcase({ item }: { item: WorkItem }) {
  if (item.state === 'AwaitsPreview') return <p className="text-sm">Waiting for the Preview of its head: the Showcaser starts once it is ready.</p>
  if (item.waiting?.kind === 'PreviewNotReady') {
    return <p className="text-sm">{item.preview?.state === 'Failed' ? <PreviewOfTheWorkItem workItemKey={item.key} preview={item.preview} /> : item.waiting.why}</p>
  }
  if (isTheShowcaserRunning(item)) return <p className="text-sm">The Showcaser is showing the Preview now.</p>
  return <p className="text-muted-foreground text-sm">No guide yet: Showcase starts once all of its work is on its Integration branch.</p>
}
