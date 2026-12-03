import { ArrowRight } from 'lucide-react'
import { Badge } from '@/components/ui/badge'
import { inbox, kindWords, me, since, workItems } from '../data'
import { Link, Section, StateBadge } from '../bits'
import { Shell } from '../Shell'

export function HomeScreen() {
  const lately = [...workItems].sort((a, b) => Date.parse(b.openedAt) - Date.parse(a.openedAt)).slice(0, 6)
  const underWay = workItems.filter((w) => w.state !== 'Done')
  return (
    <Shell section="home" crumbs={[{ label: 'Home' }]}>
      <h1 className="font-heading text-2xl font-medium">Good afternoon, {me.name}</h1>
      <div className="grid grid-cols-3 gap-2 sm:gap-4">
        {[
          ['Waiting for you', inbox.length, 'inbox'],
          ['Under way', underWay.length, 'work-items'],
          ['Running now', 0, 'runs'],
        ].map(([label, count, screen]) => (
          <Link key={label as string} to={{ screen: screen as string }} className="hover:bg-muted/40 flex flex-col gap-1 rounded-lg border p-3 hover:no-underline sm:p-4">
            <span className="text-muted-foreground text-xs sm:text-sm">{label}</span>
            <span className="text-2xl font-medium tabular-nums sm:text-3xl">{count}</span>
          </Link>
        ))}
      </div>
      <div className="grid grid-cols-1 gap-8 lg:grid-cols-2">
        <Section title="Waiting for you" actions={<Link to={{ screen: 'inbox' }} className="text-sm">Inbox <ArrowRight className="inline size-3.5" /></Link>}>
          <ul className="divide-y overflow-hidden rounded-lg border">
            {inbox.map((item) => (
              <li key={item.id}>
                <Link to={{ screen: 'inbox', item: item.id }} className="hover:bg-muted/40 flex items-center gap-3 px-4 py-3 text-sm hover:no-underline">
                  <Badge variant="outline">{kindWords[item.kind] ?? item.kind}</Badge>
                  <span className="shrink-0 font-mono whitespace-nowrap">{item.workItemKey}</span>
                  <span className="min-w-0 truncate">{item.title.replace(`${item.workItemKey}: `, '')}</span>
                  <span className="text-muted-foreground ml-auto shrink-0 text-xs">{since(item.raisedAt)}</span>
                </Link>
              </li>
            ))}
          </ul>
        </Section>
        <Section title="Lately" actions={<Link to={{ screen: 'work-items' }} className="text-sm">Work Items <ArrowRight className="inline size-3.5" /></Link>}>
          <ul className="divide-y overflow-hidden rounded-lg border">
            {lately.map((item) => (
              <li key={item.key}>
                <Link to={{ screen: 'work-item', key: item.key }} className="hover:bg-muted/40 flex items-center gap-3 px-4 py-3 text-sm hover:no-underline">
                  <span className="w-20 shrink-0 font-mono whitespace-nowrap">{item.key}</span>
                  <span className="min-w-0 truncate">{item.title}</span>
                  <span className="ml-auto shrink-0">
                    <StateBadge state={item.state} />
                  </span>
                </Link>
              </li>
            ))}
          </ul>
        </Section>
      </div>
      <Section title="Running now">
        <p className="text-muted-foreground rounded-lg border border-dashed p-6 text-center text-sm">No Run is under way. Runs show here as they start, with their Runner and how long they've run.</p>
      </Section>
    </Shell>
  )
}
