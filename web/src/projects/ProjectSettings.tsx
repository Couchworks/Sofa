import { LoadedProject } from './LoadedProject'
import { BindingCard } from './BindingCard'
import { PackageHostsCard } from './PackageHostsCard'
import { WorkItemsCard } from './WorkItemsCard'
import { FlowCard } from './FlowCard'
import { AgentCard } from './AgentCard'

export function ProjectSettings({ workspaceId, isAdmin, projectKey }: { workspaceId: string; isAdmin: boolean; projectKey: string }) {
  return (
    <LoadedProject workspaceId={workspaceId} projectKey={projectKey}>
      {(project) => (
        <>
          <p className="text-lg">{project.name}</p>
          <WorkItemsCard workspaceId={workspaceId} projectKey={project.key} />
          <BindingCard workspaceId={workspaceId} project={project} isAdmin={isAdmin} />
          <PackageHostsCard workspaceId={workspaceId} project={project} isAdmin={isAdmin} />
          <FlowCard project={project} />
          <section className="flex flex-col gap-4">
            <h2 className="font-heading text-base font-medium">Agents</h2>
            {project.agents.map((agent) => (
              <AgentCard key={agent.id} workspaceId={workspaceId} projectKey={project.key} agent={agent} />
            ))}
          </section>
        </>
      )}
    </LoadedProject>
  )
}
