import { Link } from '@tanstack/react-router'
import type { components } from '@/api/schema'
import { sectionsOf, type Section } from './sections'

type WorkItem = components['schemas']['WorkItemDetails']

export function SectionTabs({ item, current }: { item: WorkItem; current: Section }) {
  return (
    <nav aria-label="Sections" className="-mx-4 overflow-x-auto border-b px-4 md:mx-0 md:px-0">
      <ul className="flex gap-1">
        {sectionsOf(item).map(({ section, label, count }) => (
          <li key={section}>
            <Link
              to={section === 'overview' ? '/work-items/$workItemKey' : '/work-items/$workItemKey/$tab'}
              params={{ workItemKey: item.key, tab: section }}
              aria-current={section === current ? 'page' : undefined}
              className={`-mb-px flex shrink-0 items-center gap-1.5 border-b-2 px-3 py-2 text-sm whitespace-nowrap ${section === current ? 'border-foreground font-medium' : 'text-muted-foreground hover:text-foreground border-transparent'}`}
            >
              {label}
              {count !== undefined && <span className="bg-muted rounded-full px-1.5 text-xs">{count}</span>}
            </Link>
          </li>
        ))}
      </ul>
    </nav>
  )
}
