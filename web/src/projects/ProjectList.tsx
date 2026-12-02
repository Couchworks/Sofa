import { Badge } from '@/components/ui/badge'
import { projectPath } from '@/lib/paths'
import { useProjects } from './queries'

export function ProjectList({ workspaceId }: { workspaceId: string }) {
  const projects = useProjects(workspaceId)

  if (projects.isPending) return <Badge variant="secondary">Loading…</Badge>
  if (projects.isError) return <Badge variant="destructive">Unreachable</Badge>
  if (projects.data.length === 0) {
    return <p className="text-muted-foreground text-sm">No Projects yet.</p>
  }

  return (
    <ul className="flex flex-col gap-2">
      {projects.data.map((project) => (
        <li key={project.id}>
          <a href={projectPath(project.key)} className="flex flex-wrap items-baseline gap-2 hover:underline">
            <span className="font-mono font-medium">{project.key}</span>
            <span>{project.name}</span>
            <span className="text-muted-foreground text-xs">
              issues in {project.requestRepository} labelled {project.requestLabel}
            </span>
          </a>
        </li>
      ))}
    </ul>
  )
}
