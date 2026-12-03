import { LoadFailed } from '@/components/LoadFailed'
import { Loading } from '@/components/Loading'
import { EmptyState } from '@/components/EmptyState'
import { Link } from '@tanstack/react-router'
import { useProjects } from './queries'

export function ProjectList({ workspaceId }: { workspaceId: string }) {
  const projects = useProjects(workspaceId)

  if (projects.isPending) return <Loading what="the Projects" lines={2} />
  if (projects.isError) return <LoadFailed error={projects.error} couldNot="Sofa could not list the Projects." onRetry={projects.refetch} />
  if (projects.data.length === 0) {
    return <EmptyState title="No Projects yet.">An Admin creates one, bound to the Repositories its Requests and code live in.</EmptyState>
  }

  return (
    <ul className="flex flex-col gap-2">
      {projects.data.map((project) => (
        <li key={project.id}>
          <Link to="/projects/$projectKey" params={{ projectKey: project.key }} className="flex flex-wrap items-baseline gap-2 hover:underline">
            <span className="font-mono font-medium">{project.key}</span>
            <span>{project.name}</span>
            <span className="text-muted-foreground text-xs">
              issues in {project.requestRepository} labelled {project.requestLabel}
            </span>
          </Link>
        </li>
      ))}
    </ul>
  )
}
