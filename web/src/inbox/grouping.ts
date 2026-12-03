import type { components } from '@/api/schema'
import { kinds } from './words'

type InboxItem = components['schemas']['InboxItemSummary']

const order = Object.keys(kinds)

export function groupsOf(items: InboxItem[], project?: string) {
  const shown = items.filter((item) => !project || item.projectKey === project)
  const kindsShown = [...new Set(shown.map((item) => item.kind))].sort((a, b) => rankOf(a) - rankOf(b))
  return kindsShown.map((kind) => ({ kind, label: kinds[kind] ?? kind, items: shown.filter((item) => item.kind === kind) }))
}

function rankOf(kind: string) {
  const rank = order.indexOf(kind)
  return rank === -1 ? order.length : rank
}

export function inOrder(items: InboxItem[], project?: string) {
  return groupsOf(items, project).flatMap((group) => group.items)
}

export function nextOpenAfter(before: string[], now: string[], open: string | undefined) {
  if (!open || now.includes(open) || !before.includes(open)) return open
  const following = before.slice(before.indexOf(open) + 1).find((id) => now.includes(id))
  const preceding = before.slice(0, before.indexOf(open)).reverse().find((id) => now.includes(id))
  return following ?? preceding
}
