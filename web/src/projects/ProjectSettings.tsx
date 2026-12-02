import { problemOf } from '@/lib/problems'
import { Badge } from '@/components/ui/badge'
import { useProject } from './queries'
import { BindingCard } from './BindingCard'
import { PackageHostsCard } from './PackageHostsCard'
import { WorkItemsCard } from './WorkItemsCard'
import { FlowCard } from './FlowCard'
import { AgentCard } from './AgentCard'

export function ProjectSettings({ workspaceId, isAdmin, projectKey }: { workspaceId: string; isAdmin: boolean; projectKey: string }) {
  const project = useProject(workspaceId, projectKey)

  if (project.isPending) return <Badge variant="secondary">Loading…</Badge>
  if (project.isError) return <p className="text-destructive text-sm">{problemOf(project.error, 'Sofa could not find that Project.')}</p>

  return (
    <>
      <p className="text-lg">{project.data.name}</p>
      <WorkItemsCard workspaceId={workspaceId} projectKey={project.data.key} />
      <BindingCard workspaceId={workspaceId} project={project.data} isAdmin={isAdmin} />
      <PackageHostsCard workspaceId={workspaceId} project={project.data} isAdmin={isAdmin} />
      <FlowCard project={project.data} />
      <section className="flex flex-col gap-4">
        <h2 className="font-heading text-base font-medium">Agents</h2>
        {project.data.agents.map((agent) => (
          <AgentCard key={agent.id} workspaceId={workspaceId} projectKey={project.data.key} agent={agent} />
        ))}
      </section>
    </>
  )
}
