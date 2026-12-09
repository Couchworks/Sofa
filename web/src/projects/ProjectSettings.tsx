import { LoadedProject } from './LoadedProject'
import { BindingCard } from './BindingCard'
import { PackageHostsCard } from './PackageHostsCard'
import { PreviewEnvironmentCard } from './PreviewEnvironmentCard'
import { ValidationModeCard } from './ValidationModeCard'
import { VendorOrderCard } from './VendorOrderCard'
import { KnowledgeCard } from './KnowledgeCard'
import { FlowCard } from './FlowCard'
import { AgentsTable } from './AgentsTable'
import { vendorsIn } from '@/lib/levels'

export function ProjectSettings({ workspaceId, isAdmin, projectKey }: { workspaceId: string; isAdmin: boolean; projectKey: string }) {
  return (
    <LoadedProject workspaceId={workspaceId} projectKey={projectKey}>
      {(project) => (
        <>
          <p className="text-lg">{project.name}</p>
          <BindingCard workspaceId={workspaceId} project={project} isAdmin={isAdmin} />
          <PackageHostsCard workspaceId={workspaceId} project={project} isAdmin={isAdmin} />
          <PreviewEnvironmentCard workspaceId={workspaceId} project={project} isAdmin={isAdmin} />
          <ValidationModeCard workspaceId={workspaceId} project={project} isAdmin={isAdmin} />
          <VendorOrderCard workspaceId={workspaceId} project={project} isAdmin={isAdmin} />
          <KnowledgeCard workspaceId={workspaceId} project={project} isAdmin={isAdmin} />
          <FlowCard project={project} />
          <AgentsTable workspaceId={workspaceId} projectKey={project.key} agents={project.agents} vendors={vendorsIn(project.vendorOrder)} />
        </>
      )}
    </LoadedProject>
  )
}
