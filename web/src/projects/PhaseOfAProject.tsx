import { LoadedProject } from './LoadedProject'
import { PhaseForm } from './PhaseForm'

export function PhaseOfAProject({ workspaceId, projectKey, phase }: { workspaceId: string; projectKey: string; phase: string }) {
  return (
    <LoadedProject workspaceId={workspaceId} projectKey={projectKey}>
      {(project) => {
        const found = project.phases.find((candidate) => candidate.name === phase)
        return found ? (
          <PhaseForm workspaceId={workspaceId} project={project} phase={found} />
        ) : (
          <p className="text-sm">Project {project.key}’s Flow has no {phase} Phase.</p>
        )
      }}
    </LoadedProject>
  )
}
