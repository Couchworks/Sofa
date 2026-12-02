import { useState } from 'react'
import { api } from '@/api/client'
import type { components } from '@/api/schema'
import { NativeSelect } from '@/components/NativeSelect'
import { Page } from '@/shell/Page'
import { problemOf } from '@/lib/problems'
import { useWorkspace } from '@/shell/queries'
import { Textarea } from '@/components/Textarea'
import { Alert, AlertAction, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { phasePath, workItemPath } from '@/lib/paths'
import { isWaitingOnAUser, workItemStates } from '@/workItems/words'
import type { Binding } from './binding'
import { BindingFields } from './BindingFields'
import { gates, patterns, sandboxes } from './words'

type Project = components['schemas']['ProjectDetails']
type Phase = components['schemas']['PhaseDetails']
type Agent = components['schemas']['AgentDetails']
type AgentRole = components['schemas']['AgentRole']
const registriesImplementAlwaysReaches = ['registry.npmjs.org', 'api.nuget.org', 'pypi.org', 'files.pythonhosted.org']

const roles: AgentRole[] = ['Triager', 'Lead', 'Builder', 'Planner', 'Reviewer', 'Integrator']
const models = ['opus', 'sonnet', 'haiku']

export function ProjectPage({ projectKey }: { projectKey: string }) {
  const { workspace } = useWorkspace()
  return (
    <Page title={`Project ${projectKey}`}>
      {workspace && <ProjectSettings workspaceId={workspace.id} isAdmin={workspace.isAdmin} projectKey={projectKey} />}
    </Page>
  )
}

function ProjectSettings({ workspaceId, isAdmin, projectKey }: { workspaceId: string; isAdmin: boolean; projectKey: string }) {
  const project = api.useQuery('get', '/api/workspaces/{workspaceId}/projects/{key}', {
    params: { path: { workspaceId, key: projectKey } },
  })

  if (project.isPending) return <Badge variant="secondary">Loading…</Badge>
  if (project.isError) return <p className="text-destructive text-sm">{problemOf(project.error, 'Sofa could not find that Project.')}</p>

  return (
    <>
      <p className="text-lg">{project.data.name}</p>
      <WorkItemsCard workspaceId={workspaceId} projectKey={project.data.key} />
      <BindingCard workspaceId={workspaceId} project={project.data} isAdmin={isAdmin} onChanged={() => void project.refetch()} />
      <PackageHostsCard workspaceId={workspaceId} project={project.data} isAdmin={isAdmin} onChanged={() => void project.refetch()} />
      <FlowCard project={project.data} />
      <section className="flex flex-col gap-4">
        <h2 className="font-heading text-base font-medium">Agents</h2>
        {project.data.agents.map((agent) => (
          <AgentCard key={agent.id} workspaceId={workspaceId} projectKey={project.data.key} agent={agent} onChanged={() => void project.refetch()} />
        ))}
      </section>
    </>
  )
}

function BindingCard({
  workspaceId,
  project,
  isAdmin,
  onChanged,
}: {
  workspaceId: string
  project: Project
  isAdmin: boolean
  onChanged: () => void
}) {
  const [editing, setEditing] = useState<Binding | null>(null)
  const binding = api.useMutation('put', '/api/workspaces/{workspaceId}/projects/{key}/binding', {
    onSuccess: () => {
      setEditing(null)
      onChanged()
    },
  })

  return (
    <Card>
      <CardHeader>
        <CardTitle>Providers</CardTitle>
        <CardDescription>Where its Requests come from and where its code lives.</CardDescription>
      </CardHeader>
      <CardContent className="flex flex-col gap-4">
        {editing ? (
          <BindingFields workspaceId={workspaceId} binding={editing} onChange={setEditing} />
        ) : (
          <dl className="grid grid-cols-[auto_1fr] gap-x-4 gap-y-1 text-sm">
            <dt className="text-muted-foreground">Requests</dt>
            <dd>
              issues in {project.requests.repository} labelled <Badge variant="outline">{project.requests.label}</Badge>
            </dd>
            <dt className="text-muted-foreground">Code</dt>
            <dd>{project.code.repositories.join(', ')}</dd>
            <dt className="text-muted-foreground">Issue state</dt>
            <dd>{project.requests.keepsIssueState ? 'kept: labelled with its Phase, closed once merged' : 'left alone'}</dd>
          </dl>
        )}
        {binding.isError && (
          <Alert variant="destructive">
            <AlertTitle>{problemOf(binding.error, 'The binding couldn’t be changed')}</AlertTitle>
          </Alert>
        )}
      </CardContent>
      {isAdmin && (
        <CardFooter className="mt-4 gap-2">
          {editing ? (
            <>
              <Button
                disabled={binding.isPending}
                onClick={() => binding.mutate({ params: { path: { workspaceId, key: project.key } }, body: editing })}
              >
                Save binding
              </Button>
              <Button variant="outline" onClick={() => setEditing(null)}>
                Cancel
              </Button>
            </>
          ) : (
            <Button
              variant="outline"
              onClick={() =>
                setEditing({
                  connectionId: project.requests.connectionId,
                  requestRepository: project.requests.repository,
                  label: project.requests.label,
                  codeRepositories: project.code.repositories,
                  keepsIssueState: project.requests.keepsIssueState,
                })
              }
            >
              Change binding
            </Button>
          )}
        </CardFooter>
      )}
    </Card>
  )
}

function PackageHostsCard({
  workspaceId,
  project,
  isAdmin,
  onChanged,
}: {
  workspaceId: string
  project: Project
  isAdmin: boolean
  onChanged: () => void
}) {
  const [editing, setEditing] = useState<string | null>(null)
  const hosts = api.useMutation('put', '/api/workspaces/{workspaceId}/projects/{key}/package-hosts', {
    onSuccess: () => {
      setEditing(null)
      onChanged()
    },
  })
  const hostsFieldId = `package-hosts-${project.key}`

  return (
    <section aria-label="Package hosts">
      <Card>
        <CardHeader>
          <CardTitle>Package hosts</CardTitle>
          <CardDescription>
            Implement and Integrate download packages from {registriesImplementAlwaysReaches.join(', ')}, and from the hosts listed here. No other Phase reaches any of them.
          </CardDescription>
        </CardHeader>
        <CardContent className="flex flex-col gap-2">
          {editing !== null ? (
            <div className="flex flex-col gap-2">
              <Label htmlFor={hostsFieldId}>Hosts, one a line</Label>
              <Textarea id={hostsFieldId} value={editing} onChange={(event) => setEditing(event.target.value)} rows={4} />
            </div>
          ) : project.packageHosts.length === 0 ? (
            <p className="text-muted-foreground text-sm">No hosts of its own.</p>
          ) : (
            <ul className="flex flex-wrap gap-2">
              {project.packageHosts.map((host) => (
                <li key={host}>
                  <Badge variant="outline">{host}</Badge>
                </li>
              ))}
            </ul>
          )}
          {hosts.isError && (
            <Alert variant="destructive">
              <AlertTitle>{problemOf(hosts.error, 'The package hosts couldn’t be changed')}</AlertTitle>
            </Alert>
          )}
        </CardContent>
        {isAdmin && (
          <CardFooter className="mt-4 gap-2">
            {editing !== null ? (
              <>
                <Button
                  disabled={hosts.isPending}
                  onClick={() =>
                    hosts.mutate({
                      params: { path: { workspaceId, key: project.key } },
                      body: { hosts: editing.split('\n').map((host) => host.trim()).filter((host) => host !== '') },
                    })
                  }
                >
                  Save package hosts
                </Button>
                <Button variant="outline" onClick={() => setEditing(null)}>
                  Cancel
                </Button>
              </>
            ) : (
              <Button variant="outline" onClick={() => setEditing(project.packageHosts.join('\n'))}>
                Change package hosts
              </Button>
            )}
          </CardFooter>
        )}
      </Card>
    </section>
  )
}

function WorkItemsCard({ workspaceId, projectKey }: { workspaceId: string; projectKey: string }) {
  const workItems = api.useQuery('get', '/api/workspaces/{workspaceId}/projects/{key}/work-items', {
    params: { path: { workspaceId, key: projectKey } },
  })

  return (
    <Card>
      <CardHeader>
        <CardTitle>Work Items</CardTitle>
        <CardDescription>Each Request labelled for Sofa becomes one, newest first.</CardDescription>
      </CardHeader>
      <CardContent>
        {workItems.isPending && <Badge variant="secondary">Loading…</Badge>}
        {workItems.isError && (
          <p role="alert" className="text-destructive text-sm">
            {problemOf(workItems.error, 'Sofa could not list the Work Items.')}
          </p>
        )}
        {workItems.data?.length === 0 && (
          <p className="text-muted-foreground text-sm">None yet: label an issue to bring a Request in.</p>
        )}
        {workItems.data && workItems.data.length > 0 && (
          <ul aria-label="Work Items" className="flex flex-col divide-y">
            {workItems.data.map((workItem) => (
              <li key={workItem.key} className="grid gap-1 py-2 text-sm sm:grid-cols-[6rem_1fr_auto] sm:gap-4">
                <a className="font-mono underline-offset-4 hover:underline" href={workItemPath(projectKey, workItem.key)}>
                  {workItem.key}
                </a>
                <span className="flex flex-col gap-1">
                  <a className="underline-offset-4 hover:underline" href={workItemPath(projectKey, workItem.key)}>
                    {workItem.title}
                  </a>
                  <span className="flex flex-wrap items-center gap-1">
                    <Badge variant={isWaitingOnAUser(workItem.state) ? 'destructive' : workItem.state === 'Done' ? 'secondary' : 'outline'}>
                      {workItemStates[workItem.state]}
                    </Badge>
                    {workItem.phase && workItem.state !== 'Done' && <Badge variant="outline">{workItem.phase}</Badge>}
                    {workItem.track && <Badge variant="outline">{workItem.track} Track</Badge>}
                    {workItem.rootKey && <Badge variant="outline">child of {workItem.rootKey}</Badge>}
                  </span>
                </span>
                <span className="text-muted-foreground flex flex-col sm:items-end">
                  <a className="underline-offset-4 hover:underline" href={workItem.request.url}>
                    {workItem.request.repository}#{String(workItem.request.number)}
                  </a>
                  {workItem.delegatedBy ? <span>delegated by {workItem.delegatedBy.name}</span> : <span>no delegating User yet</span>}
                </span>
              </li>
            ))}
          </ul>
        )}
      </CardContent>
    </Card>
  )
}

function FlowCard({ project }: { project: Project }) {
  const nameOf = (agentId: string) => project.agents.find((agent) => agent.id === agentId)?.name ?? 'an Agent no longer in the Project'
  return (
    <Card>
      <CardHeader>
        <CardTitle>Flow</CardTitle>
        <CardDescription>The Phases its Work Items go through, in order. Open one to change its cast, round limit, Gate, Sandbox and instructions.</CardDescription>
      </CardHeader>
      <CardContent>
        <ol aria-label="Flow" className="flex flex-col divide-y">
          {project.phases.map((phase) => (
            <li key={phase.name} className="grid gap-1 py-2 text-sm sm:grid-cols-[6rem_1fr] sm:gap-4">
              <a className="font-medium underline-offset-4 hover:underline" href={phasePath(project.key, phase.name)}>
                {phase.name}
              </a>
              <span className="flex flex-col gap-1">
                <span>{castOf(phase, nameOf)}</span>
                <span className="text-muted-foreground">
                  {[patterns[phase.pattern], `${gates[phase.gate]} Gate`, sandboxes[phase.sandbox], ...limitsOf(phase)].join(' · ')}
                </span>
              </span>
            </li>
          ))}
        </ol>
      </CardContent>
    </Card>
  )
}

function castOf(phase: Phase, nameOf: (agentId: string) => string) {
  const panel = phase.panel.map(nameOf)
  return phase.pattern === 'Solo' || panel.length === 0
    ? nameOf(phase.castAgentId)
    : `${nameOf(phase.castAgentId)}, with ${panel.slice(0, -1).join(', ')} and ${panel[panel.length - 1]}`
}

function limitsOf(phase: Phase) {
  const rounds = (count: number, of: string) => (count === 0 ? `no ${of} rounds` : count === 1 ? `1 ${of} round` : `${count} ${of} rounds`)
  return [
    ...(phase.discussionRounds != null ? [rounds(Number(phase.discussionRounds), 'Discussion')] : []),
    ...(phase.fixRounds != null ? [rounds(Number(phase.fixRounds), 'fix')] : []),
  ]
}

function AgentCard({
  workspaceId,
  projectKey,
  agent,
  onChanged,
}: {
  workspaceId: string
  projectKey: string
  agent: Agent
  onChanged: () => void
}) {
  const [role, setRole] = useState<AgentRole>(agent.role)
  const [model, setModel] = useState(agent.model)
  const [instructions, setInstructions] = useState(agent.instructions)
  const changing = api.useMutation('put', '/api/workspaces/{workspaceId}/projects/{key}/agents/{agentId}', { onSuccess: onChanged })
  const changed = role !== agent.role || model !== agent.model || instructions !== agent.instructions
  const id = `agent-${agent.id}`

  return (
    <Card size="sm">
      <form
        aria-label={`${agent.name} Agent`}
        onSubmit={(event) => {
          event.preventDefault()
          changing.mutate({
            params: { path: { workspaceId, key: projectKey, agentId: agent.id } },
            body: { role, instructions, vendor: agent.vendor, model },
          })
        }}
      >
        <CardHeader>
          <CardTitle className="flex items-center gap-2">
            {agent.name}
            {agent.registration === 'Pending' && <Badge variant="secondary">Registering…</Badge>}
            {agent.registration === 'Refused' && <Badge variant="destructive">Not registered</Badge>}
          </CardTitle>
          <CardDescription>Claude Code, from {agent.vendor}</CardDescription>
        </CardHeader>
        <CardContent className="mt-3 flex flex-col gap-3">
          {agent.registration === 'Refused' && (
            <RefusedRegistration workspaceId={workspaceId} projectKey={projectKey} agent={agent} onChanged={onChanged} />
          )}
          <div className="grid gap-3 sm:grid-cols-2">
            <div className="flex flex-col gap-1">
              <Label htmlFor={`${id}-role`}>Role</Label>
              <NativeSelect id={`${id}-role`} value={role} onChange={(event) => setRole(event.target.value as AgentRole)}>
                {roles.map((value) => (
                  <option key={value} value={value}>
                    {value}
                  </option>
                ))}
              </NativeSelect>
            </div>
            <div className="flex flex-col gap-1">
              <Label htmlFor={`${id}-model`}>Model</Label>
              <Input id={`${id}-model`} list={`${id}-models`} value={model} onChange={(event) => setModel(event.target.value.trim())} />
              <datalist id={`${id}-models`}>
                {models.map((value) => (
                  <option key={value} value={value} />
                ))}
              </datalist>
            </div>
          </div>
          <div className="flex flex-col gap-1">
            <Label htmlFor={`${id}-instructions`}>Instructions</Label>
            <Textarea id={`${id}-instructions`} value={instructions} onChange={(event) => setInstructions(event.target.value)} />
          </div>
          {changing.isError && (
            <p role="alert" className="text-destructive text-sm">
              {problemOf(changing.error, 'The Agent couldn’t be changed.')}
            </p>
          )}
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

function RefusedRegistration({
  workspaceId,
  projectKey,
  agent,
  onChanged,
}: {
  workspaceId: string
  projectKey: string
  agent: Agent
  onChanged: () => void
}) {
  const retrying = api.useMutation('post', '/api/workspaces/{workspaceId}/projects/{key}/agents/{agentId}/registration', {
    onSuccess: onChanged,
  })

  return (
    <Alert variant="destructive">
      <AlertTitle>Identity refused to register {agent.name}, so its Runs are refused</AlertTitle>
      <AlertDescription>
        {agent.registrationRefusedBecause}
        {retrying.isError && <p role="alert">{problemOf(retrying.error, 'Sofa couldn’t ask Identity again.')}</p>}
      </AlertDescription>
      <AlertAction>
        <Button
          type="button"
          variant="outline"
          disabled={retrying.isPending}
          onClick={() => retrying.mutate({ params: { path: { workspaceId, key: projectKey, agentId: agent.id } } })}
        >
          Retry
        </Button>
      </AlertAction>
    </Alert>
  )
}
