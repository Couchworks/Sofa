import type { components } from '@/api/schema'

type Level = components['schemas']['Level']
type ReasoningEffort = NonNullable<components['schemas']['ReasoningEffort']>
export type Vendor = NonNullable<components['schemas']['Vendor']>

export const levels = ['Easy', 'Medium', 'Hard'] satisfies Level[]

export const reasoningEfforts = ['Low', 'Medium', 'High'] satisfies ReasoningEffort[]

export const theModelsOwnEffort = 'The model’s own'

export const anyVendor = 'Any, in the Project’s order'

export function vendorsIn(order: (Vendor | null)[]) {
  return order.filter((vendor): vendor is Vendor => vendor !== null)
}
