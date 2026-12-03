import { useState } from 'react'
import { ChevronDown, ChevronLeft, ChevronRight, CircleAlert, ShieldCheck } from 'lucide-react'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { inbox, kindWords, since, workItem } from '../data'
import { set, useParams } from '../nav'
import { Empty, Link } from '../bits'
import { Shell } from '../Shell'
import { Document, PlanChildren, documentOf } from './workItemParts'

export const inboxVariants = { A: 'List and open item', B: 'Rows opening in place', C: 'One at a time' }

const groups = [
  { kind: 'Approval', label: 'Gates to approve' },
  { kind: 'Question', label: 'Questions to answer' },
  { kind: 'RunGoneWrong', label: 'Runs gone wrong' },
]

const iconOf = (kind: string) => (kind === 'Approval' ? ShieldCheck : CircleAlert)

export function InboxScreen() {
  const params = useParams()
  const variant = params.get('variant') ?? 'A'
  const empty = params.get('empty') === '1'
  const items = empty ? [] : inbox
  return (
    <Shell section="inbox" crumbs={[{ label: 'Inbox' }]} actions={<span className="text-muted-foreground text-sm">{items.length} waiting</span>}>
      {items.length === 0 ? (
        <Empty title="Nothing waits for you" hint="Questions, Gates and Runs gone wrong land here, and leave once they're settled." />
      ) : (
        <>
          {variant === 'A' && <MasterDetail items={items} />}
          {variant === 'B' && <Accordion items={items} />}
          {variant === 'C' && <OneAtATime items={items} />}
        </>
      )}
    </Shell>
  )
}

function shortTitle(item: any) {
  return item.title.replace(`${item.workItemKey}: `, '')
}

function ItemDetail({ item, compact = false }: { item: any; compact?: boolean }) {
  const workItemData = item.workItemKey ? workItem(item.workItemKey) : null
  const plan = workItemData && item.kind === 'Approval' ? documentOf(workItemData, workItemData.phase === 'Spec' ? 'Spec' : 'Plan') : null
  return (
    <div className="flex flex-col gap-4">
      {!compact && (
        <div className="flex flex-col gap-1">
          <p className="text-muted-foreground text-xs">
            {kindWords[item.kind] ?? item.kind} · <Link to={{ screen: 'work-item', key: item.workItemKey }} className="font-mono">{item.workItemKey}</Link> · {since(item.raisedAt)}
          </p>
          <h2 className="font-heading text-lg font-medium">{shortTitle(item)}</h2>
        </div>
      )}
      <p className="text-sm">{item.detail}</p>
      <div className="flex flex-wrap gap-2">
        {item.kind === 'Approval' ? (
          <>
            <Button size="sm">Approve</Button>
            <Button size="sm" variant="outline">Send back…</Button>
          </>
        ) : (
          <>
            <Button size="sm">Retry the Run</Button>
            <Button size="sm" variant="outline">Open the Run</Button>
          </>
        )}
      </div>
      {plan && (
        <div className="flex flex-col gap-3 border-t pt-4">
          <h3 className="text-sm font-medium">{workItemData.phase === 'Spec' ? 'The spec' : 'The plan'}</h3>
          <Document markdown={plan.markdown} collapsed />
          {plan.end.children?.length > 0 && (
            <>
              <h3 className="text-sm font-medium">Splits into {plan.end.children.length}</h3>
              <PlanChildren children={plan.end.children} />
            </>
          )}
        </div>
      )}
    </div>
  )
}

function MasterDetail({ items }: { items: any[] }) {
  const params = useParams()
  const selected = items.find((i) => i.id === params.get('item'))
  return (
    <div className="-m-4 grid min-h-[calc(100svh-3rem)] md:-m-6 md:grid-cols-[22rem_1fr]">
      <div className={`flex flex-col border-r ${selected ? 'hidden md:flex' : ''}`}>
        {groups.map((group) => {
          const inGroup = items.filter((i) => i.kind === group.kind)
          if (!inGroup.length) return null
          return (
            <div key={group.kind}>
              <p className="text-muted-foreground bg-muted/40 px-4 py-1.5 text-xs font-medium">{group.label} · {inGroup.length}</p>
              <ul>
                {inGroup.map((item) => (
                  <li key={item.id}>
                    <button
                      onClick={() => set({ item: item.id })}
                      aria-current={selected?.id === item.id}
                      className={`flex w-full flex-col gap-0.5 border-b px-4 py-3 text-left text-sm ${selected?.id === item.id ? 'bg-accent' : 'hover:bg-muted/50'}`}
                    >
                      <span className="flex items-center gap-2 text-xs">
                        <span className="font-mono">{item.workItemKey}</span>
                        <span className="text-muted-foreground ml-auto">{since(item.raisedAt)}</span>
                      </span>
                      <span className="line-clamp-2 font-medium">{shortTitle(item)}</span>
                      <span className="text-muted-foreground line-clamp-1 text-xs">{item.detail}</span>
                    </button>
                  </li>
                ))}
              </ul>
            </div>
          )
        })}
      </div>
      <div className={`min-w-0 p-4 md:p-6 ${selected ? '' : 'hidden md:block'}`}>
        {selected ? (
          <div className="mx-auto flex max-w-3xl flex-col gap-4">
            <button className="text-muted-foreground flex items-center gap-1 text-sm md:hidden" onClick={() => set({ item: undefined })}>
              <ChevronLeft className="size-4" /> Inbox
            </button>
            <ItemDetail item={selected} />
          </div>
        ) : (
          <p className="text-muted-foreground grid h-full place-items-center text-sm">Choose an item to see it and act on it.</p>
        )}
      </div>
    </div>
  )
}

function Accordion({ items }: { items: any[] }) {
  const [open, setOpen] = useState<string | null>(null)
  return (
    <div className="flex flex-col gap-6">
      {groups.map((group) => {
        const inGroup = items.filter((i) => i.kind === group.kind)
        if (!inGroup.length) return null
        return (
          <section key={group.kind} className="flex flex-col gap-2">
            <h2 className="text-sm font-medium">{group.label} <span className="text-muted-foreground">· {inGroup.length}</span></h2>
            <ul className="divide-y rounded-lg border">
              {inGroup.map((item) => {
                const Icon = iconOf(item.kind)
                const isOpen = open === item.id
                return (
                  <li key={item.id}>
                    <div className="flex flex-wrap items-center gap-3 px-4 py-3">
                      <button className="flex min-w-0 flex-1 items-center gap-3 text-left" onClick={() => setOpen(isOpen ? null : item.id)} aria-expanded={isOpen}>
                        <Icon className="text-muted-foreground size-4 shrink-0" />
                        <span className="font-mono text-sm">{item.workItemKey}</span>
                        <span className="truncate text-sm font-medium">{shortTitle(item)}</span>
                        <span className="text-muted-foreground ml-auto hidden shrink-0 text-xs sm:block">{since(item.raisedAt)}</span>
                        <ChevronDown className={`text-muted-foreground size-4 shrink-0 transition-transform ${isOpen ? 'rotate-180' : ''}`} />
                      </button>
                      {!isOpen && (
                        <div className="flex gap-2">
                          {item.kind === 'Approval' ? <Button size="xs">Approve</Button> : <Button size="xs">Retry</Button>}
                        </div>
                      )}
                    </div>
                    {isOpen && (
                      <div className="bg-muted/20 border-t px-4 py-4 sm:px-11">
                        <ItemDetail item={item} compact />
                      </div>
                    )}
                  </li>
                )
              })}
            </ul>
          </section>
        )
      })}
    </div>
  )
}

function OneAtATime({ items }: { items: any[] }) {
  const [index, setIndex] = useState(0)
  const item = items[index]
  return (
    <div className="mx-auto flex w-full max-w-3xl flex-col gap-6">
      <div className="flex items-center gap-3">
        <Button size="icon-sm" variant="outline" aria-label="Previous" onClick={() => setIndex((index - 1 + items.length) % items.length)}>
          <ChevronLeft />
        </Button>
        <div className="flex flex-1 gap-1">
          {items.map((i, position) => (
            <button key={i.id} aria-label={i.title} onClick={() => setIndex(position)} className={`h-1.5 flex-1 rounded-full ${position === index ? 'bg-foreground' : 'bg-muted'}`} />
          ))}
        </div>
        <span className="text-muted-foreground text-sm">{index + 1} of {items.length}</span>
        <Button size="icon-sm" variant="outline" aria-label="Next" onClick={() => setIndex((index + 1) % items.length)}>
          <ChevronRight />
        </Button>
      </div>
      <Badge variant="outline">{kindWords[item.kind] ?? item.kind}</Badge>
      <ItemDetail item={item} />
      <p className="text-muted-foreground text-xs">Approving or retrying moves on to the next item.</p>
    </div>
  )
}
