import { Page } from '@/shell/Page'
import { useWorkspace } from '@/shell/queries'
import { projectKeyOf } from './keys'
import { WorkItemView } from './WorkItemView'

export function WorkItemPage({ workItemKey }: { workItemKey: string }) {
  const { workspace } = useWorkspace()
  const projectKey = projectKeyOf(workItemKey)
  return (
    <Page title={workItemKey} crumbs={[{ label: 'Projects', link: { to: '/projects' } }, { label: projectKey, link: { to: '/projects/$projectKey', params: { projectKey } } }]}>
      {workspace && <WorkItemView workspaceId={workspace.id} projectKey={projectKey} workItemKey={workItemKey} />}
    </Page>
  )
}
