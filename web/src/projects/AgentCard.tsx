import { Controller, useForm, useWatch } from 'react-hook-form'
import type { components } from '@/api/schema'
import { Field } from '@/components/Field'
import { Dropdown } from '@/components/Dropdown'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from '@/components/ui/card'
import { useChangingAnAgent } from './queries'
import { RefusedRegistration } from './RefusedRegistration'
import { InstructionsField } from './InstructionsField'
import { Problem } from '@/components/Problem'

type Agent = components['schemas']['AgentDetails']

const roles = (['Triager', 'Lead', 'Builder', 'Planner', 'Reviewer', 'Integrator', 'Showcaser'] satisfies AgentRole[]).map((role) => ({ value: role, label: role }))

const models = ['opus', 'sonnet', 'haiku']

type AgentForm = { role: AgentRole; model: string; instructions: string }

type AgentRole = components['schemas']['AgentRole']

export function AgentCard({ workspaceId, projectKey, agent }: { workspaceId: string; projectKey: string; agent: Agent }) {
  const form = useForm<AgentForm>({ defaultValues: { role: agent.role, model: agent.model, instructions: agent.instructions } })
  const values = useWatch({ control: form.control })
  const changing = useChangingAnAgent()
  const changed = values.role !== agent.role || values.model !== agent.model || values.instructions !== agent.instructions
  const id = `agent-${agent.id}`
  const save = form.handleSubmit(({ role, model, instructions }) =>
    changing.mutate({
      params: { path: { workspaceId, key: projectKey, agentId: agent.id } },
      body: { role, instructions, vendor: agent.vendor, model },
    }),
  )

  return (
    <Card size="sm">
      <form aria-label={`${agent.name} Agent`} onSubmit={save}>
        <CardHeader>
          <CardTitle className="flex items-center gap-2">
            {agent.name}
            {agent.registration === 'Pending' && <Badge variant="secondary">Registering…</Badge>}
            {agent.registration === 'Refused' && <Badge variant="destructive">Not registered</Badge>}
          </CardTitle>
          <CardDescription>Claude Code, from {agent.vendor}</CardDescription>
        </CardHeader>
        <CardContent className="mt-3 flex flex-col gap-3">
          {agent.registration === 'Refused' && <RefusedRegistration workspaceId={workspaceId} projectKey={projectKey} agent={agent} />}
          <div className="grid gap-3 sm:grid-cols-2">
            <Controller
              control={form.control}
              name="role"
              render={({ field }) => (
                <Field id={`${id}-role`} label="Role" className="flex flex-col gap-1">
                  <Dropdown options={roles} value={field.value} onValueChange={field.onChange} />
                </Field>
              )}
            />
            <Field
              id={`${id}-model`}
              label="Model"
              className="flex flex-col gap-1"
              list={`${id}-models`}
              hint={
                <datalist id={`${id}-models`}>
                  {models.map((value) => (
                    <option key={value} value={value} />
                  ))}
                </datalist>
              }
              {...form.register('model', { onChange: (event) => form.setValue('model', event.target.value.trim()) })}
            />
          </div>
          <InstructionsField id={`${id}-instructions`} {...form.register('instructions')} />
          {changing.isError && <Problem error={changing.error} fallback="The Agent couldn’t be changed." />}
        </CardContent>
        <CardFooter className="mt-3">
          <Button type="submit" variant="outline" disabled={!changed || changing.isPending}>
            Save {agent.name}
          </Button>
        </CardFooter>
      </form>
    </Card>
  )
}
