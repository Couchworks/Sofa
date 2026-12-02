import { Page } from '@/shell/Page'
import { useWorkspace } from '@/shell/queries'
import { InboxList } from './InboxList'

export function InboxPage() {
  const { workspace } = useWorkspace()
  return <Page title="Inbox">{workspace && <InboxList workspaceId={workspace.id} />}</Page>
}
