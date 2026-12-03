import { LoadFailed } from '@/components/LoadFailed'
import { Loading } from '@/components/Loading'
import { EmptyState } from '@/components/EmptyState'
import { ProjectCard } from './ProjectCard'
import { useProjects } from './queries'

export function ProjectList({ workspaceId }: { workspaceId: string }) {
  const projects = useProjects(workspaceId)

  if (projects.isPending) return <Loading what="the Projects" lines={2} />
  if (projects.isError) return <LoadFailed error={projects.error} couldNot="Sofa could not list the Projects." onRetry={projects.refetch} />
  if (projects.data.length === 0) {
    return (
      <EmptyState title="No Projects yet.">
        An Admin creates one with New Project in the sidebar, bound to the Repositories its Requests and code live in.
      </EmptyState>
    )
  }

  return (
    <ul className="grid grid-cols-[repeat(auto-fill,minmax(min(100%,20rem),1fr))] gap-4">
      {projects.data.map((project) => (
        <li key={project.id}>
          <ProjectCard workspaceId={workspaceId} project={project} />
        </li>
      ))}
    </ul>
  )
}
