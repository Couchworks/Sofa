import { Page } from '@/shell/Page'
import { useWorkspace } from '@/shell/queries'
import { PhaseOfAProject } from './PhaseOfAProject'

export function PhasePage({ projectKey, phase }: { projectKey: string; phase: string }) {
  const { workspace } = useWorkspace()
  return (
    <Page
      title={`${phase} Phase`}
      crumbs={[
        { label: 'Projects', link: { to: '/projects' } },
        { label: projectKey, link: { to: '/projects/$projectKey', params: { projectKey } } },
        { label: 'Settings', link: { to: '/projects/$projectKey/settings', params: { projectKey } } },
      ]}
    >
      {workspace && <PhaseOfAProject workspaceId={workspace.id} projectKey={projectKey} phase={phase} />}
    </Page>
  )
}
