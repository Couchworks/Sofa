import { Page } from '@/shell/Page'
import { useWorkspace } from '@/shell/queries'
import { WorkItemView } from './WorkItemView'

export function WorkItemPage({ projectKey, workItemKey }: { projectKey: string; workItemKey: string }) {
  const { workspace } = useWorkspace()
  return (
    <Page title={workItemKey}>
      {workspace && <WorkItemView workspaceId={workspace.id} projectKey={projectKey} workItemKey={workItemKey} />}
    </Page>
  )
}
