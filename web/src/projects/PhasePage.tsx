import { useState } from 'react'
import { api } from '@/api/client'
import type { components } from '@/api/schema'
import { NativeSelect } from '@/components/NativeSelect'
import { Page } from '@/shell/Page'
import { Textarea } from '@/components/Textarea'
import { problemOf } from '@/lib/problems'
import { useWorkspace } from '@/shell/queries'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from '@/components/ui/card'
import { Label } from '@/components/ui/label'
import { projectPath } from '@/lib/paths'
import { gates, patterns, sandboxes } from './words'

type Project = components['schemas']['ProjectDetails']
type Phase = components['schemas']['PhaseDetails']
type Agent = components['schemas']['AgentDetails']
type AgentRole = components['schemas']['AgentRole']
type Gate = components['schemas']['Gate']
type Sandbox = components['schemas']['Sandbox']

const smallestPanel = 2
const largestPanel = 5
const roundLimits = [0, 1, 2, 3]

const leadSlotOf: Record<Phase['pattern'], string> = {
  Solo: 'Agent',
  Panel: 'Synthesises and revises the plan',
  ReviewAndTriage: 'Triages the Findings',
}

const panelRoleOf: Record<Phase['pattern'], AgentRole | null> = {
  Solo: null,
  Panel: 'Planner',
  ReviewAndTriage: 'Reviewer',
}

export function PhasePage({ projectKey, phase }: { projectKey: string; phase: string }) {
  const { workspace } = useWorkspace()
  return (
    <Page title={`${phase} Phase`}>
      <a className="text-sm underline-offset-4 hover:underline" href={projectPath(projectKey)}>
        Project {projectKey}
      </a>
      {workspace && <PhaseOfAProject workspaceId={workspace.id} projectKey={projectKey} phase={phase} />}
    </Page>
  )
}

function PhaseOfAProject({ workspaceId, projectKey, phase }: { workspaceId: string; projectKey: string; phase: string }) {
  const project = api.useQuery('get', '/api/workspaces/{workspaceId}/projects/{key}', {
    params: { path: { workspaceId, key: projectKey } },
  })

  if (project.isPending) return <Badge variant="secondary">Loading…</Badge>
  if (project.isError) return <p className="text-destructive text-sm">{problemOf(project.error, 'Sofa could not find that Project.')}</p>

  const found = project.data.phases.find((candidate) => candidate.name === phase)
  if (!found) return <p className="text-sm">Project {project.data.key}’s Flow has no {phase} Phase.</p>

  return <PhaseForm workspaceId={workspaceId} project={project.data} phase={found} onChanged={() => void project.refetch()} />
}

function PhaseForm({
  workspaceId,
  project,
  phase,
  onChanged,
}: {
  workspaceId: string
  project: Project
  phase: Phase
  onChanged: () => void
}) {
  const [cast, setCast] = useState(phase.castAgentId)
  const [panel, setPanel] = useState<string[]>(phase.panel)
  const [discussionRounds, setDiscussionRounds] = useState(roundsOf(phase.discussionRounds))
  const [fixRounds, setFixRounds] = useState(roundsOf(phase.fixRounds))
  const [gate, setGate] = useState<Gate>(phase.gate)
  const [sandbox, setSandbox] = useState<Sandbox>(phase.sandbox)
  const [instructions, setInstructions] = useState(phase.instructions)
  const changing = api.useMutation('put', '/api/workspaces/{workspaceId}/projects/{key}/phases/{phase}', { onSuccess: onChanged })
  const id = `phase-${phase.name}`
  const panelRole = panelRoleOf[phase.pattern]

  return (
    <Card>
      <form
        aria-label={`${phase.name} Phase`}
        onSubmit={(event) => {
          event.preventDefault()
          changing.mutate({
            params: { path: { workspaceId, key: project.key, phase: phase.name } },
            body: {
              castAgentId: cast,
              gate,
              sandbox,
              instructions,
              panel: panelRole ? panel : undefined,
              discussionRounds: discussionRounds ?? undefined,
              fixRounds: fixRounds ?? undefined,
            },
          })
        }}
      >
        <CardHeader>
          <CardTitle>Cast</CardTitle>
          <CardDescription>{patterns[phase.pattern]}</CardDescription>
        </CardHeader>
        <CardContent className="mt-3 flex flex-col gap-4">
          <div className="flex flex-col gap-1">
            <Label htmlFor={`${id}-cast`}>{leadSlotOf[phase.pattern]}</Label>
            <AgentSelect id={`${id}-cast`} agents={project.agents} value={cast} onChange={setCast} />
          </div>
          {panelRole && <PanelSlots id={id} agents={project.agents} role={panelRole} panel={panel} onChange={setPanel} />}
          {discussionRounds !== null && (
            <RoundLimit
              id={`${id}-discussion-rounds`}
              label="Discussion rounds"
              value={discussionRounds}
              onChange={setDiscussionRounds}
              meaning={
                discussionRounds === 0
                  ? 'No Discussion: the plan is the Synthesis.'
                  : 'In each round the Planners comment on the plan and the Lead revises it, until they agree or the rounds run out.'
              }
            />
          )}
          {fixRounds !== null && (
            <RoundLimit
              id={`${id}-fix-rounds`}
              label="Fix rounds"
              value={fixRounds}
              onChange={setFixRounds}
              meaning="How often the Builder fixes the Findings settled as fix before the Work Item waits for its User."
            />
          )}
          <div className="grid gap-3 sm:grid-cols-2">
            <div className="flex flex-col gap-1">
              <Label htmlFor={`${id}-gate`}>Gate</Label>
              <NativeSelect id={`${id}-gate`} value={gate} onChange={(event) => setGate(event.target.value as Gate)}>
                {Object.entries(gates).map(([value, label]) => (
                  <option key={value} value={value}>
                    {label}
                  </option>
                ))}
              </NativeSelect>
            </div>
            <div className="flex flex-col gap-1">
              <Label htmlFor={`${id}-sandbox`}>Sandbox</Label>
              <NativeSelect id={`${id}-sandbox`} value={sandbox} onChange={(event) => setSandbox(event.target.value as Sandbox)}>
                {Object.entries(sandboxes).map(([value, label]) => (
                  <option key={value} value={value}>
                    {label}
                  </option>
                ))}
              </NativeSelect>
            </div>
          </div>
          <div className="flex flex-col gap-1">
            <Label htmlFor={`${id}-instructions`}>Instructions</Label>
            <Textarea id={`${id}-instructions`} value={instructions} onChange={(event) => setInstructions(event.target.value)} />
          </div>
          {changing.isError && (
            <p role="alert" className="text-destructive text-sm">
              {problemOf(changing.error, 'The Phase couldn’t be changed.')}
            </p>
          )}
          <p className="text-muted-foreground text-sm">
            Each Agent’s model and brief are changed on the <a className="underline underline-offset-4" href={projectPath(project.key)}>Project’s page</a>.
          </p>
        </CardContent>
        <CardFooter className="mt-3">
          <Button type="submit" variant="outline" disabled={changing.isPending}>
            Save {phase.name}
          </Button>
        </CardFooter>
      </form>
    </Card>
  )
}

function PanelSlots({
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
  const ofTheRole = agents.filter((agent) => agent.role === role)
  const addable = ofTheRole.filter((agent) => !panel.includes(agent.id))
  const [adding, setAdding] = useState<string | null>(null)
  const toAdd = adding && addable.some((agent) => agent.id === adding) ? adding : addable[0]?.id
  const removable = panel.length > smallestPanel

  return (
    <fieldset className="flex flex-col gap-2">
      <legend className="mb-1 text-sm font-medium">Panel</legend>
      <ol aria-label="Panel" className="flex flex-col gap-2">
        {panel.map((agentId, place) => {
          const slotId = `${id}-panel-${place}`
          const name = agents.find((agent) => agent.id === agentId)?.name ?? 'An Agent no longer in the Project'
          return (
            <li key={`${place}-${agentId}`} className="grid items-end gap-2 sm:grid-cols-[1fr_auto]">
              <div className="flex flex-col gap-1">
                <Label htmlFor={slotId}>
                  {role} {place + 1}
                </Label>
                <AgentSelect
                  id={slotId}
                  agents={agents.filter((agent) => agent.id === agentId || (agent.role === role && !panel.includes(agent.id)))}
                  value={agentId}
                  onChange={(swapped) => onChange(panel.map((member, at) => (at === place ? swapped : member)))}
                />
              </div>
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
      {toAdd && panel.length < largestPanel && (
        <div className="grid items-end gap-2 sm:grid-cols-[1fr_auto]">
          <div className="flex flex-col gap-1">
            <Label htmlFor={`${id}-adding`}>Add to the Panel</Label>
            <AgentSelect id={`${id}-adding`} agents={addable} value={toAdd} onChange={setAdding} />
          </div>
          <Button type="button" variant="outline" onClick={() => onChange([...panel, toAdd])}>
            Add
          </Button>
        </div>
      )}
    </fieldset>
  )
}

function roundsOf(limit: Phase['discussionRounds']) {
  return limit == null ? null : Number(limit)
}

function AgentSelect({ id, agents, value, onChange }: { id: string; agents: Agent[]; value: string; onChange: (agentId: string) => void }) {
  return (
    <NativeSelect id={id} value={value} onChange={(event) => onChange(event.target.value)}>
      {agents.map((agent) => (
        <option key={agent.id} value={agent.id}>
          {agent.name}
        </option>
      ))}
    </NativeSelect>
  )
}

function RoundLimit({
  id,
  label,
  value,
  onChange,
  meaning,
}: {
  id: string
  label: string
  value: number
  onChange: (rounds: number) => void
  meaning: string
}) {
  return (
    <div className="flex flex-col gap-1">
      <Label htmlFor={id}>{label}</Label>
      <NativeSelect id={id} className="sm:w-32" value={String(value)} onChange={(event) => onChange(Number(event.target.value))}>
        {roundLimits.map((rounds) => (
          <option key={rounds} value={rounds}>
            {rounds}
          </option>
        ))}
      </NativeSelect>
      <p className="text-muted-foreground text-sm">{meaning}</p>
    </div>
  )
}
