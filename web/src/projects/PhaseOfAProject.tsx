import { problemOf } from '@/lib/problems'
import { Badge } from '@/components/ui/badge'
import { useProject } from './queries'
import { PhaseForm } from './PhaseForm'

export function PhaseOfAProject({ workspaceId, projectKey, phase }: { workspaceId: string; projectKey: string; phase: string }) {
  const project = useProject(workspaceId, projectKey)

  if (project.isPending) return <Badge variant="secondary">Loading…</Badge>
  if (project.isError) return <p className="text-destructive text-sm">{problemOf(project.error, 'Sofa could not find that Project.')}</p>

  const found = project.data.phases.find((candidate) => candidate.name === phase)
  if (!found) return <p className="text-sm">Project {project.data.key}’s Flow has no {phase} Phase.</p>

  return <PhaseForm workspaceId={workspaceId} project={project.data} phase={found} />
}
