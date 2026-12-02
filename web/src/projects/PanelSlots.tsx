import { useState } from 'react'
import type { components } from '@/api/schema'
import { Field } from '@/components/Field'
import { Button } from '@/components/ui/button'
import { addableTo, mayAddTo, mayRemoveFrom, swappableFor } from './panels'
import { AgentSelect } from './AgentSelect'

type Agent = components['schemas']['AgentDetails']

type AgentRole = components['schemas']['AgentRole']

export function PanelSlots({
  id,
  agents,
  role,
  panel,
  onChange,
}: {
  id: string
  agents: Agent[]
  role: AgentRole
  panel: string[]
  onChange: (panel: string[]) => void
}) {
  const addable = addableTo(panel, agents, role)
  const [adding, setAdding] = useState<string | null>(null)
  const toAdd = adding && addable.some((agent) => agent.id === adding) ? adding : addable[0]?.id
  const removable = mayRemoveFrom(panel)

  return (
    <fieldset className="flex flex-col gap-2">
      <legend className="mb-1 text-sm font-medium">Panel</legend>
      <ol aria-label="Panel" className="flex flex-col gap-2">
        {panel.map((agentId, place) => {
          const name = agents.find((agent) => agent.id === agentId)?.name ?? 'An Agent no longer in the Project'
          return (
            <li key={`${place}-${agentId}`} className="grid items-end gap-2 sm:grid-cols-[1fr_auto]">
              <Field id={`${id}-panel-${place}`} label={`${role} ${place + 1}`} className="flex flex-col gap-1">
                <AgentSelect
                  agents={swappableFor(agentId, panel, agents, role)}
                  value={agentId}
                  onChange={(event) => onChange(panel.map((member, at) => (at === place ? event.target.value : member)))}
                />
              </Field>
              {removable && (
                <Button type="button" variant="outline" onClick={() => onChange(panel.filter((_, at) => at !== place))}>
                  Remove {name}
                </Button>
              )}
            </li>
          )
        })}
      </ol>
      {!removable && <p className="text-muted-foreground text-sm">A Panel keeps at least two Agents.</p>}
      {toAdd && mayAddTo(panel) && (
        <div className="grid items-end gap-2 sm:grid-cols-[1fr_auto]">
          <Field id={`${id}-adding`} label="Add to the Panel" className="flex flex-col gap-1">
            <AgentSelect agents={addable} value={toAdd} onChange={(event) => setAdding(event.target.value)} />
          </Field>
          <Button type="button" variant="outline" onClick={() => onChange([...panel, toAdd])}>
            Add
          </Button>
        </div>
      )}
    </fieldset>
  )
}
