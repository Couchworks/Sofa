import { useForm, useWatch } from 'react-hook-form'
import type { components } from '@/api/schema'
import { DropdownField } from '@/components/DropdownField'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from '@/components/ui/card'
import { anyVendor, levels } from '@/lib/levels'
import { useChangingAnAgent } from './queries'
import { RefusedRegistration } from './RefusedRegistration'
import { InstructionsField } from './InstructionsField'
import { Problem } from '@/components/Problem'

type Agent = components['schemas']['AgentDetails']
type AgentRole = components['schemas']['AgentRole']
type Level = components['schemas']['Level']
type Vendor = NonNullable<components['schemas']['Vendor']>

const roles = (['Triager', 'Lead', 'Builder', 'Planner', 'Reviewer', 'Integrator', 'Showcaser'] satisfies AgentRole[]).map((role) => ({ value: role, label: role }))

const levelOptions = levels.map((level) => ({ value: level, label: level }))

const unpinned = ''

type AgentForm = { role: AgentRole; level: Level; pinnedVendor: Vendor | typeof unpinned; instructions: string }

export function AgentCard({ workspaceId, projectKey, agent, vendors }: { workspaceId: string; projectKey: string; agent: Agent; vendors: Vendor[] }) {
  const pinnedVendor = agent.pinnedVendor ?? unpinned
  const form = useForm<AgentForm>({ defaultValues: { role: agent.role, level: agent.level, pinnedVendor, instructions: agent.instructions } })
  const values = useWatch({ control: form.control })
  const changing = useChangingAnAgent()
  const changed = values.role !== agent.role || values.level !== agent.level || values.pinnedVendor !== pinnedVendor || values.instructions !== agent.instructions
  const id = `agent-${agent.id}`
  const vendorOptions = [{ value: unpinned, label: anyVendor }, ...vendors.map((vendor) => ({ value: vendor, label: vendor }))]
  const save = form.handleSubmit(({ role, level, pinnedVendor: pinned, instructions }) =>
    changing.mutate({
      params: { path: { workspaceId, key: projectKey, agentId: agent.id } },
      body: { role, instructions, level, pinnedVendor: pinned === unpinned ? null : pinned },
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
          <CardDescription>Its Level says how demanding its work is; the Workspace maps it to a model on Runners.</CardDescription>
        </CardHeader>
        <CardContent className="mt-3 flex flex-col gap-3">
          {agent.registration === 'Refused' && <RefusedRegistration workspaceId={workspaceId} projectKey={projectKey} agent={agent} />}
          <div className="grid gap-3 sm:grid-cols-3">
            <DropdownField control={form.control} name="role" id={`${id}-role`} label="Role" options={roles} />
            <DropdownField control={form.control} name="level" id={`${id}-level`} label="Level" options={levelOptions} />
            <DropdownField control={form.control} name="pinnedVendor" id={`${id}-vendor`} label="Vendor" options={vendorOptions} />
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
