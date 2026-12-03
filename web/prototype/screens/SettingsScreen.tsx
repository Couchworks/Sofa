import { useState } from 'react'
import { ChevronRight, X } from 'lucide-react'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { project as projectOf } from '../data'
import { useParams } from '../nav'
import { Facts, Section } from '../bits'
import { Shell } from '../Shell'

export function SettingsScreen() {
  const params = useParams()
  const key = params.get('project') ?? 'WEB'
  const project = projectOf(key)
  const [editing, setEditing] = useState<any>(null)
  const nameOf = (id: string) => project.agents.find((a: any) => a.id === id)?.name ?? '—'
  return (
    <Shell section="projects" crumbs={[{ label: 'Projects', to: { screen: 'projects' } }, { label: key, to: { screen: 'work-items', project: key } }, { label: 'Settings' }]} wide={false}>
      <h1 className="font-heading text-xl font-medium">{project.name}</h1>
      <Section title="Providers" actions={<Button size="sm" variant="outline">Change</Button>}>
        <Facts
          items={[
            ['Requests', <>issues in {project.requests.repository} labelled <Badge variant="outline">{project.requests.label}</Badge></>],
            ['Code', project.code.repositories?.join(', ') ?? project.code.repository],
            ['Issue state', project.requests.keepsIssueState ? 'kept: labelled with its Phase, closed once merged' : 'left alone'],
            ['Package hosts', project.packageHosts?.length ? project.packageHosts.join(', ') : 'none beyond the usual registries'],
          ]}
        />
      </Section>
      <Section title="Flow" description="Open a Phase to change its cast, round limits, Gate, Sandbox and instructions.">
        <ol className="divide-y rounded-lg border">
          {project.phases.map((phase: any) => (
            <li key={phase.name}>
              <button className="hover:bg-muted/40 flex w-full items-center gap-3 px-4 py-2.5 text-left text-sm">
                <span className="w-24 font-medium">{phase.name}</span>
                <span className="text-muted-foreground flex-1 truncate">
                  {phase.pattern} · {nameOf(phase.castAgentId)}{phase.panel?.length ? ` with ${phase.panel.length} more` : ''} · {phase.gate} Gate · {phase.sandbox}
                </span>
                <ChevronRight className="text-muted-foreground size-4" />
              </button>
            </li>
          ))}
        </ol>
      </Section>
      <Section title="Agents" description="Who works in this Project's Phases. Open one to change its role, model and instructions.">
        <div className="overflow-x-auto rounded-lg border">
          <table className="w-full text-sm">
            <thead className="bg-muted/50 text-muted-foreground text-left text-xs">
              <tr>
                <th className="px-3 py-2 font-medium">Name</th>
                <th className="px-3 py-2 font-medium">Role</th>
                <th className="px-3 py-2 font-medium">Model</th>
                <th className="hidden px-3 py-2 font-medium sm:table-cell">Registration</th>
              </tr>
            </thead>
            <tbody className="divide-y">
              {project.agents.map((agent: any) => (
                <tr key={agent.id} className="hover:bg-muted/40 cursor-pointer" onClick={() => setEditing(agent)}>
                  <td className="px-3 py-2 font-medium">{agent.name}</td>
                  <td className="px-3 py-2">{agent.role}</td>
                  <td className="px-3 py-2 font-mono text-xs">{agent.model}</td>
                  <td className="hidden px-3 py-2 sm:table-cell"><Badge variant="secondary">{agent.registration}</Badge></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </Section>
      {editing && (
        <div className="fixed inset-0 z-40">
          <div className="absolute inset-0 bg-black/40" onClick={() => setEditing(null)} />
          <aside className="bg-background absolute inset-y-0 right-0 flex w-full max-w-md flex-col gap-4 border-l p-6 shadow-xl">
            <div className="flex items-center justify-between">
              <h2 className="font-heading text-lg font-medium">{editing.name}</h2>
              <button aria-label="Close" onClick={() => setEditing(null)}><X className="size-4" /></button>
            </div>
            <p className="text-muted-foreground text-sm">Claude Code, from Anthropic</p>
            <label className="flex flex-col gap-1.5 text-sm font-medium">Role<Input defaultValue={editing.role} /></label>
            <label className="flex flex-col gap-1.5 text-sm font-medium">Model<Input defaultValue={editing.model} /></label>
            <label className="flex flex-1 flex-col gap-1.5 text-sm font-medium">
              Instructions
              <textarea className="border-input flex-1 rounded-lg border bg-transparent p-2 text-sm font-normal" defaultValue={editing.instructions} />
            </label>
            <div className="flex gap-2">
              <Button>Save {editing.name}</Button>
              <Button variant="outline" onClick={() => setEditing(null)}>Cancel</Button>
            </div>
          </aside>
        </div>
      )}
    </Shell>
  )
}
