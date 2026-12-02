import { Controller, useForm, useWatch } from 'react-hook-form'
import type { components } from '@/api/schema'
import { Field } from '@/components/Field'
import { NativeSelect } from '@/components/NativeSelect'
import { Textarea } from '@/components/Textarea'
import { problemOf } from '@/lib/problems'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from '@/components/ui/card'
import { projectPath } from '@/lib/paths'
import { useChangingAPhase } from './queries'
import { panelRoleOf } from './panels'
import { changesOf, phaseChangeOf, type PhaseChanges } from './phases'
import { gates, patterns, sandboxes } from './words'
import { PanelSlots } from './PanelSlots'
import { AgentSelect } from './AgentSelect'
import { RoundLimit } from './RoundLimit'

type Project = components['schemas']['ProjectDetails']

type Phase = components['schemas']['PhaseDetails']

const leadSlotOf: Record<Phase['pattern'], string> = {
  Solo: 'Agent',
  Panel: 'Synthesises and revises the plan',
  ReviewAndTriage: 'Triages the Findings',
}

export function PhaseForm({ workspaceId, project, phase }: { workspaceId: string; project: Project; phase: Phase }) {
  const form = useForm<PhaseChanges>({ defaultValues: changesOf(phase) })
  const discussionRounds = useWatch({ control: form.control, name: 'discussionRounds' })
  const fixRounds = useWatch({ control: form.control, name: 'fixRounds' })
  const changing = useChangingAPhase()
  const id = `phase-${phase.name}`
  const panelRole = panelRoleOf[phase.pattern]
  const save = form.handleSubmit((changes) =>
    changing.mutate({ params: { path: { workspaceId, key: project.key, phase: phase.name } }, body: phaseChangeOf(phase, changes) }),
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
