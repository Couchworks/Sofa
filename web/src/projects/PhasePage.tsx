import { type ComponentProps, useState } from 'react'
import { Controller, useForm, useWatch } from 'react-hook-form'
import type { components } from '@/api/schema'
import { Field } from '@/components/Field'
import { NativeSelect } from '@/components/NativeSelect'
import { Page } from '@/shell/Page'
import { Textarea } from '@/components/Textarea'
import { problemOf } from '@/lib/problems'
import { useWorkspace } from '@/shell/queries'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from '@/components/ui/card'
import { projectPath } from '@/lib/paths'
import { useChangingAPhase, useProject } from './queries'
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
  const project = useProject(workspaceId, projectKey)

  if (project.isPending) return <Badge variant="secondary">Loading…</Badge>
  if (project.isError) return <p className="text-destructive text-sm">{problemOf(project.error, 'Sofa could not find that Project.')}</p>

  const found = project.data.phases.find((candidate) => candidate.name === phase)
  if (!found) return <p className="text-sm">Project {project.data.key}’s Flow has no {phase} Phase.</p>

  return <PhaseForm workspaceId={workspaceId} project={project.data} phase={found} />
}

type PhaseChanges = {
  castAgentId: string
  panel: string[]
  discussionRounds: number | null
  fixRounds: number | null
  gate: Gate
  sandbox: Sandbox
  instructions: string
}

function PhaseForm({ workspaceId, project, phase }: { workspaceId: string; project: Project; phase: Phase }) {
  const form = useForm<PhaseChanges>({
    defaultValues: {
      castAgentId: phase.castAgentId,
      panel: phase.panel,
      discussionRounds: roundsOf(phase.discussionRounds),
      fixRounds: roundsOf(phase.fixRounds),
      gate: phase.gate,
      sandbox: phase.sandbox,
      instructions: phase.instructions,
    },
  })
  const discussionRounds = useWatch({ control: form.control, name: 'discussionRounds' })
  const fixRounds = useWatch({ control: form.control, name: 'fixRounds' })
  const changing = useChangingAPhase()
  const id = `phase-${phase.name}`
  const panelRole = panelRoleOf[phase.pattern]
  const save = form.handleSubmit((changes) =>
    changing.mutate({
      params: { path: { workspaceId, key: project.key, phase: phase.name } },
      body: {
        castAgentId: changes.castAgentId,
        gate: changes.gate,
        sandbox: changes.sandbox,
        instructions: changes.instructions,
        panel: panelRole ? changes.panel : undefined,
        discussionRounds: changes.discussionRounds ?? undefined,
        fixRounds: changes.fixRounds ?? undefined,
      },
    }),
  )

  return (
    <Card>
      <form aria-label={`${phase.name} Phase`} onSubmit={save}>
        <CardHeader>
          <CardTitle>Cast</CardTitle>
          <CardDescription>{patterns[phase.pattern]}</CardDescription>
        </CardHeader>
        <CardContent className="mt-3 flex flex-col gap-4">
          <Field id={`${id}-cast`} label={leadSlotOf[phase.pattern]} className="flex flex-col gap-1">
            <AgentSelect agents={project.agents} {...form.register('castAgentId')} />
          </Field>
          {panelRole && (
            <Controller
              control={form.control}
              name="panel"
              render={({ field }) => <PanelSlots id={id} agents={project.agents} role={panelRole} panel={field.value} onChange={field.onChange} />}
            />
          )}
          {discussionRounds !== null && (
            <RoundLimit
              id={`${id}-discussion-rounds`}
              label="Discussion rounds"
              meaning={
                discussionRounds === 0
                  ? 'No Discussion: the plan is the Synthesis.'
                  : 'In each round the Planners comment on the plan and the Lead revises it, until they agree or the rounds run out.'
              }
              {...form.register('discussionRounds', { setValueAs: Number })}
            />
          )}
          {fixRounds !== null && (
            <RoundLimit
              id={`${id}-fix-rounds`}
              label="Fix rounds"
              meaning="How often the Builder fixes the Findings settled as fix before the Work Item waits for its User."
              {...form.register('fixRounds', { setValueAs: Number })}
            />
          )}
          <div className="grid gap-3 sm:grid-cols-2">
            <Field id={`${id}-gate`} label="Gate" className="flex flex-col gap-1">
              <NativeSelect {...form.register('gate')}>
                {Object.entries(gates).map(([value, label]) => (
                  <option key={value} value={value}>
                    {label}
                  </option>
                ))}
              </NativeSelect>
            </Field>
            <Field id={`${id}-sandbox`} label="Sandbox" className="flex flex-col gap-1">
              <NativeSelect {...form.register('sandbox')}>
                {Object.entries(sandboxes).map(([value, label]) => (
                  <option key={value} value={value}>
                    {label}
                  </option>
                ))}
              </NativeSelect>
            </Field>
          </div>
          <Field id={`${id}-instructions`} label="Instructions" className="flex flex-col gap-1">
            <Textarea {...form.register('instructions')} />
          </Field>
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
          const name = agents.find((agent) => agent.id === agentId)?.name ?? 'An Agent no longer in the Project'
          return (
            <li key={`${place}-${agentId}`} className="grid items-end gap-2 sm:grid-cols-[1fr_auto]">
              <Field id={`${id}-panel-${place}`} label={`${role} ${place + 1}`} className="flex flex-col gap-1">
                <AgentSelect
                  agents={agents.filter((agent) => agent.id === agentId || (agent.role === role && !panel.includes(agent.id)))}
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
      {toAdd && panel.length < largestPanel && (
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

function roundsOf(limit: Phase['discussionRounds']) {
  return limit == null ? null : Number(limit)
}

function AgentSelect({ agents, ...select }: ComponentProps<typeof NativeSelect> & { agents: Agent[] }) {
  return (
    <NativeSelect {...select}>
      {agents.map((agent) => (
        <option key={agent.id} value={agent.id}>
          {agent.name}
        </option>
      ))}
    </NativeSelect>
  )
}

function RoundLimit({ id, label, meaning, ...select }: ComponentProps<typeof NativeSelect> & { id: string; label: string; meaning: string }) {
  return (
    <Field id={id} label={label} className="flex flex-col gap-1" hint={<p className="text-muted-foreground text-sm">{meaning}</p>}>
      <NativeSelect className="sm:w-32" {...select}>
        {roundLimits.map((rounds) => (
          <option key={rounds} value={rounds}>
            {rounds}
          </option>
        ))}
      </NativeSelect>
    </Field>
  )
}
