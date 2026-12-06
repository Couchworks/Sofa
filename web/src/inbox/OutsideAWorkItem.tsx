import type { components } from '@/api/schema'
import { linkTextOf } from './words'

type InboxItem = components['schemas']['InboxItemSummary']

export function OutsideAWorkItem({ item }: { item: InboxItem }) {
  return (
    <div className="flex flex-col gap-2 text-sm">
      <p className="wrap-anywhere whitespace-pre-wrap">{item.detail}</p>
      <a className="underline underline-offset-4" href={item.url}>
        {linkTextOf(item)}
      </a>
    </div>
  )
}
