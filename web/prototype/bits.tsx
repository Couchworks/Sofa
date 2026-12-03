import type { ReactNode } from 'react'
import Markdown from 'react-markdown'
import remarkGfm from 'remark-gfm'
import { Badge } from '@/components/ui/badge'
import { go } from './nav'
import { stateWords, waitsOnAUser } from './data'

export function StateBadge({ state }: { state: string }) {
  const variant = state === 'Done' ? 'secondary' : waitsOnAUser(state) ? 'destructive' : 'default'
  return <Badge variant={variant}>{stateWords[state] ?? state}</Badge>
}

export function Link({ to, children, className = '' }: { to: Record<string, string>; children: ReactNode; className?: string }) {
  return (
    <a
      href={`?${new URLSearchParams(to)}`}
      onClick={(event) => {
        event.preventDefault()
        go(to)
      }}
      className={`underline-offset-4 hover:underline ${className}`}
    >
      {children}
    </a>
  )
}

export function Md({ text, className = '' }: { text: string; className?: string }) {
  return (
    <div className={`markdown text-sm ${className}`}>
      <Markdown remarkPlugins={[remarkGfm]}>{text}</Markdown>
    </div>
  )
}

export function summaryOf(markdown: string) {
  const paragraph = markdown.split(/\n\s*\n/).find((p) => p.trim() && !p.trim().startsWith('#')) ?? ''
  return paragraph.length > 420 ? `${paragraph.slice(0, 420)} …` : paragraph
}

export function Section({ title, description, actions, children }: { title: string; description?: string; actions?: ReactNode; children: ReactNode }) {
  return (
    <section className="flex min-w-0 flex-col gap-3">
      <div className="flex flex-wrap items-end justify-between gap-2">
        <div>
          <h2 className="font-heading text-base font-medium">{title}</h2>
          {description && <p className="text-muted-foreground text-sm">{description}</p>}
        </div>
        {actions}
      </div>
      {children}
    </section>
  )
}

export function Empty({ title, hint }: { title: string; hint: string }) {
  return (
    <div className="text-muted-foreground flex flex-col items-center gap-1 rounded-lg border border-dashed p-8 text-center text-sm">
      <p className="text-foreground font-medium">{title}</p>
      <p>{hint}</p>
    </div>
  )
}

export function Tabs({ tabs, current, onChange }: { tabs: { key: string; label: string; count?: number }[]; current: string; onChange: (key: string) => void }) {
  return (
    <div role="tablist" className="-mx-4 flex gap-1 overflow-x-auto border-b px-4 md:mx-0 md:px-0">
      {tabs.map((tab) => (
        <button
          key={tab.key}
          role="tab"
          aria-selected={tab.key === current}
          onClick={() => onChange(tab.key)}
          className={`-mb-px flex shrink-0 items-center gap-1.5 border-b-2 px-3 py-2 text-sm ${tab.key === current ? 'border-foreground font-medium' : 'text-muted-foreground hover:text-foreground border-transparent'}`}
        >
          {tab.label}
          {tab.count !== undefined && <span className="bg-muted rounded-full px-1.5 text-xs">{tab.count}</span>}
        </button>
      ))}
    </div>
  )
}

export function Facts({ items }: { items: [string, ReactNode][] }) {
  return (
    <dl className="grid grid-cols-[auto_1fr] gap-x-4 gap-y-1.5 text-sm">
      {items.map(([label, value]) => (
        <div key={label} className="contents">
          <dt className="text-muted-foreground">{label}</dt>
          <dd>{value}</dd>
        </div>
      ))}
    </dl>
  )
}
