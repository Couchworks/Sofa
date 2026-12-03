import { StrictMode, useEffect } from 'react'
import { createRoot } from 'react-dom/client'
import './prototype.css'
import { set, useParams } from './nav'
import { HomeScreen } from './screens/HomeScreen'
import { WorkItemsScreen } from './screens/WorkItemsScreen'
import { WorkItemScreen, workItemVariants } from './screens/WorkItemScreen'
import { InboxScreen, inboxVariants } from './screens/InboxScreen'
import { RunScreen } from './screens/RunScreen'
import { RunsScreen } from './screens/RunsScreen'
import { ProjectsScreen } from './screens/ProjectsScreen'
import { SettingsScreen } from './screens/SettingsScreen'
import { RunnersScreen } from './screens/RunnersScreen'
import { AdminScreen } from './screens/AdminScreen'

const screens: Record<string, { render: () => React.ReactNode; variants?: Record<string, string> }> = {
  home: { render: () => <HomeScreen /> },
  inbox: { render: () => <InboxScreen />, variants: inboxVariants },
  'work-items': { render: () => <WorkItemsScreen /> },
  'work-item': { render: () => <WorkItemScreen />, variants: workItemVariants },
  run: { render: () => <RunScreen /> },
  runs: { render: () => <RunsScreen /> },
  projects: { render: () => <ProjectsScreen /> },
  settings: { render: () => <SettingsScreen /> },
  runners: { render: () => <RunnersScreen /> },
  admin: { render: () => <AdminScreen /> },
}

function Prototype() {
  const params = useParams()
  const screen = screens[params.get('screen') ?? 'home'] ?? screens.home
  const theme = params.get('theme') ?? 'light'

  useEffect(() => {
    document.documentElement.classList.toggle('dark', theme === 'dark')
  }, [theme])

  return (
    <>
      {screen.render()}
      <Switcher variants={screen.variants} />
    </>
  )
}

function Switcher({ variants }: { variants?: Record<string, string> }) {
  const params = useParams()
  const keys = variants ? Object.keys(variants) : []
  const current = params.get('variant') ?? keys[0]
  const theme = params.get('theme') ?? 'light'

  const cycle = (step: number) => {
    if (!keys.length) return
    const next = keys[(keys.indexOf(current) + step + keys.length) % keys.length]
    set({ variant: next })
  }

  useEffect(() => {
    const onKey = (event: KeyboardEvent) => {
      const target = event.target as HTMLElement
      if (target.closest('input, textarea, select, [contenteditable]')) return
      if (event.key === 'ArrowLeft') cycle(-1)
      if (event.key === 'ArrowRight') cycle(1)
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  })

  return (
    <div className="fixed bottom-4 left-1/2 z-50 flex -translate-x-1/2 items-center gap-1 rounded-full bg-fuchsia-700 px-2 py-1 text-sm text-white shadow-xl">
      <span className="px-2 text-xs font-bold tracking-wide">PROTOTYPE</span>
      {keys.length > 0 && (
        <>
          <button className="rounded-full px-2 hover:bg-white/20" onClick={() => cycle(-1)} aria-label="Previous variant">←</button>
          <span className="whitespace-nowrap">
            {current} ({variants![current]})
          </span>
          <button className="rounded-full px-2 hover:bg-white/20" onClick={() => cycle(1)} aria-label="Next variant">→</button>
        </>
      )}
      <button className="rounded-full px-2 hover:bg-white/20" onClick={() => set({ theme: theme === 'dark' ? 'light' : 'dark' })}>
        {theme === 'dark' ? '☀︎' : '☾'}
      </button>
    </div>
  )
}

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <Prototype />
  </StrictMode>,
)
