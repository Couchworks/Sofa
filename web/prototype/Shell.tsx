import { useState, type ReactNode } from 'react'
import { Bot, ChevronsUpDown, FolderKanban, Home, Inbox, ListChecks, Menu, Play, Shield, X } from 'lucide-react'
import { inbox, me } from './data'
import { go } from './nav'

const pages = [
  { screen: 'home', label: 'Home', icon: Home },
  { screen: 'inbox', label: 'Inbox', icon: Inbox, count: inbox.length },
  { screen: 'work-items', label: 'Work Items', icon: ListChecks },
  { screen: 'runs', label: 'Runs', icon: Play },
  { screen: 'projects', label: 'Projects', icon: FolderKanban },
  { screen: 'runners', label: 'Runners', icon: Bot },
  { screen: 'admin', label: 'Admin', icon: Shield },
]

export type Crumb = { label: string; to?: Record<string, string> }

export function Shell({ section, crumbs, actions, children, wide = true }: { section: string; crumbs: Crumb[]; actions?: ReactNode; children: ReactNode; wide?: boolean }) {
  const [open, setOpen] = useState(false)
  const nav = (
    <nav aria-label="Sofa" className="flex h-full flex-col gap-1 p-3">
      <div className="flex items-center gap-2 px-2 pb-4 pt-1">
        <span className="bg-foreground text-background grid size-6 place-items-center rounded-md text-xs font-bold">S</span>
        <span className="font-medium">Couchworks</span>
      </div>
      {pages.map((page) => (
        <button
          key={page.screen}
          onClick={() => {
            setOpen(false)
            go({ screen: page.screen })
          }}
          aria-current={section === page.screen ? 'page' : undefined}
          className={`flex items-center gap-2 rounded-md px-2 py-1.5 text-left text-sm ${section === page.screen ? 'bg-sidebar-accent font-medium' : 'text-muted-foreground hover:bg-sidebar-accent hover:text-foreground'}`}
        >
          <page.icon className="size-4" />
          <span className="flex-1">{page.label}</span>
          {page.count ? <span className="bg-destructive rounded-full px-1.5 text-xs text-white">{page.count}</span> : null}
        </button>
      ))}
      <div className="mt-auto flex flex-col gap-2 border-t pt-3">
        <span className="flex items-center gap-1.5 px-2 text-xs text-muted-foreground">
          <span className="size-2 rounded-full bg-emerald-500" /> Live
        </span>
        <button className="hover:bg-sidebar-accent flex items-center gap-2 rounded-md px-2 py-1.5 text-left text-sm">
          <span className="bg-muted grid size-7 place-items-center rounded-full text-xs font-medium">{me.name[0]}</span>
          <span className="flex-1 leading-tight">
            {me.name}
            <span className="text-muted-foreground block text-xs">@{me.gitHubLogin}</span>
          </span>
          <ChevronsUpDown className="text-muted-foreground size-4" />
        </button>
      </div>
    </nav>
  )

  return (
    <div className="flex min-h-svh">
      <aside className="bg-sidebar sticky top-0 hidden h-svh w-56 shrink-0 border-r md:block">{nav}</aside>
      {open && (
        <div className="fixed inset-0 z-40 md:hidden">
          <div className="absolute inset-0 bg-black/40" onClick={() => setOpen(false)} />
          <aside className="bg-sidebar absolute inset-y-0 left-0 w-64 border-r shadow-xl">
            <button aria-label="Close" className="absolute top-3 right-3" onClick={() => setOpen(false)}>
              <X className="size-4" />
            </button>
            {nav}
          </aside>
        </div>
      )}
      <div className="flex min-w-0 flex-1 flex-col">
        <header className="bg-background/90 sticky top-0 z-30 flex min-h-12 items-center gap-3 border-b px-4 backdrop-blur">
          <button aria-label="Menu" className="md:hidden" onClick={() => setOpen(true)}>
            <Menu className="size-5" />
          </button>
          <ol aria-label="Breadcrumbs" className="flex min-w-0 flex-1 items-center gap-1.5 text-sm">
            {crumbs.map((crumb, index) => (
              <li key={index} className={`flex min-w-0 items-center gap-1.5 ${index < crumbs.length - 2 ? 'hidden sm:flex' : ''}`}>
                {index > 0 && <span className={`text-muted-foreground ${index === crumbs.length - 2 ? "hidden sm:inline" : ""}`}>/</span>}
                {crumb.to ? (
                  <button className="text-muted-foreground hover:text-foreground truncate" onClick={() => go(crumb.to!)}>
                    {crumb.label}
                  </button>
                ) : (
                  <span className="truncate font-medium">{crumb.label}</span>
                )}
              </li>
            ))}
          </ol>
          <div className="flex shrink-0 items-center gap-2">{actions}</div>
        </header>
        <main className={`mx-auto flex w-full flex-col gap-6 p-4 md:p-6 ${wide ? 'max-w-6xl' : 'max-w-3xl'}`}>{children}</main>
      </div>
    </div>
  )
}
