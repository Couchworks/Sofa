import type { components } from '@/api/schema'
import { waitOf } from '@/workItems/children'

export function InboxReadingAnotherFeaturesInternals({ child }: { child: components['schemas']['ChildOfAWorkItem'] }) {
  return <p>{waitOf(child)}</p>
}
