import { Page } from '@/shell/Page'
import { useWorkspace } from '@/shell/queries'
import { projectPath } from '@/lib/paths'
import { PhaseOfAProject } from './PhaseOfAProject'

export function PhasePage({ projectKey, phase }: { projectKey: string; phase: string }) {
  const { workspace } = useWorkspace()
  return (
    <Page title={`${phase} Phase`}>
      <a className="text-sm underline-offset-4 hover:underline" href={projectPath(projectKey)}>
        Project {projectKey}
      </a>
      {workspace && <PhaseOfAProject workspaceId={workspace.id} projectKey={projectKey} phase={phase} />}
    </Page>
  )
}
