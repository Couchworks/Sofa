import { useState } from 'react'
import { ArrowDown, ArrowUp, ChevronRight, Search } from 'lucide-react'
import { Input } from '@/components/ui/input'
import { moment, projects, stateWords, workItems } from '../data'
import { go, set, useParams } from '../nav'
import { Empty, Link, StateBadge } from '../bits'
import { Shell } from '../Shell'

const columns = [
  ['key', 'Key'],
  ['title', 'Title'],
  ['state', 'State'],
  ['phase', 'Phase'],
  ['openedAt', 'Opened'],
] as const

export function WorkItemsScreen() {
  const params = useParams()
  const project = params.get('project') ?? ''
  const state = params.get('state') ?? 'open'
  const sort = params.get('sort') ?? 'openedAt'
  const descending = params.get('desc') !== '0'
  const [query, setQuery] = useState('')
  const [folded, setFolded] = useState<Record<string, boolean>>({})

  const matching = workItems
    .filter((w) => !project || w.projectKey === project)
    .filter((w) => state === 'all' || (state === 'open' ? w.state !== 'Done' : w.state === state))
    .filter((w) => !query || `${w.key} ${w.title}`.toLowerCase().includes(query.toLowerCase()))
    .sort((a, b) => {
      const order = String(a[sort] ?? '').localeCompare(String(b[sort] ?? ''), undefined, { numeric: true })
      return descending ? -order : order
    })
  const roots = matching.filter((w) => !w.rootKey || !matching.some((r) => r.key === w.rootKey))
  const childrenOf = (key: string) => matching.filter((w) => w.rootKey === key)

  const crumbs = project ? [{ label: 'Projects', to: { screen: 'projects' } }, { label: project }] : [{ label: 'Work Items' }]
  return (
    <Shell
      section={project ? 'projects' : 'work-items'}
      crumbs={crumbs}
      actions={project && <button className="text-sm underline-offset-4 hover:underline" onClick={() => go({ screen: 'settings', project })}>Settings</button>}
    >
      <div className="flex flex-wrap items-center gap-2">
        <div className="relative w-full sm:w-64">
          <Search className="text-muted-foreground absolute top-2 left-2.5 size-4" />
          <Input className="pl-8" placeholder="Find by key or title" value={query} onChange={(e) => setQuery(e.target.value)} />
        </div>
        <select className="border-input h-8 rounded-lg border bg-transparent px-2 text-sm" value={state} onChange={(e) => set({ state: e.target.value })}>
          <option value="open">Not done</option>
          <option value="all">All states</option>
          {Object.entries(stateWords).map(([value, label]) => (
            <option key={value} value={value}>{label}</option>
          ))}
        </select>
        <select className="border-input h-8 rounded-lg border bg-transparent px-2 text-sm" value={project} onChange={(e) => set({ project: e.target.value || undefined })}>
          <option value="">Every Project</option>
          {projects.map((p) => (
            <option key={p.key} value={p.key}>{p.key}</option>
          ))}
        </select>
        <span className="text-muted-foreground ml-auto text-sm">{matching.length} Work Items</span>
      </div>
      {matching.length === 0 ? (
        <Empty title="No Work Item matches" hint="Change the filters, or label an issue for Sofa to bring a Request in." />
      ) : (
        <div className="overflow-x-auto rounded-lg border">
          <table className="w-full text-sm">
            <thead className="bg-muted/50 text-muted-foreground text-left text-xs">
              <tr>
                {columns.map(([key, label]) => (
                  <th key={key} className={`px-3 py-2 font-medium ${key === 'phase' || key === 'openedAt' ? 'hidden md:table-cell' : ''}`}>
                    <button className="flex items-center gap-1" onClick={() => set({ sort: key, desc: sort === key && descending ? '0' : undefined })}>
                      {label}
                      {sort === key && (descending ? <ArrowDown className="size-3" /> : <ArrowUp className="size-3" />)}
                    </button>
                  </th>
                ))}
                <th className="hidden px-3 py-2 font-medium lg:table-cell">Delegated by</th>
              </tr>
            </thead>
            <tbody className="divide-y">
              {roots.flatMap((root) => {
                const children = childrenOf(root.key)
                const rows = [<Row key={root.key} item={root} childCount={children.length} folded={!!folded[root.key]} onFold={() => setFolded({ ...folded, [root.key]: !folded[root.key] })} />]
                if (!folded[root.key]) rows.push(...children.map((child) => <Row key={child.key} item={child} child />))
                return rows
              })}
            </tbody>
          </table>
        </div>
      )}
    </Shell>
  )
}

function Row({ item, child = false, childCount = 0, folded = false, onFold }: { item: any; child?: boolean; childCount?: number; folded?: boolean; onFold?: () => void }) {
  return (
    <tr className="hover:bg-muted/40">
      <td className="px-3 py-2 whitespace-nowrap">
        <span className={`flex items-center gap-1 ${child ? 'pl-5' : ''}`}>
          {childCount > 0 ? (
            <button onClick={onFold} aria-label={folded ? 'Show its children' : 'Hide its children'}>
              <ChevronRight className={`size-3.5 transition-transform ${folded ? '' : 'rotate-90'}`} />
            </button>
          ) : (
            <span className="w-3.5" />
          )}
          <Link to={{ screen: 'work-item', key: item.key }} className="font-mono">{item.key}</Link>
        </span>
      </td>
      <td className="px-3 py-2">
        {child ? item.title.replace(/^[A-Z]+-\d+: /, '') : item.title}
        {childCount > 0 && <span className="text-muted-foreground"> · {childCount} children</span>}
      </td>
      <td className="px-3 py-2">
        <StateBadge state={item.state} />
      </td>
      <td className="hidden px-3 py-2 md:table-cell">{item.phase}</td>
      <td className="text-muted-foreground hidden px-3 py-2 whitespace-nowrap md:table-cell">{moment(item.openedAt)}</td>
      <td className="text-muted-foreground hidden px-3 py-2 lg:table-cell">{item.delegatedBy?.name ?? '—'}</td>
    </tr>
  )
}
