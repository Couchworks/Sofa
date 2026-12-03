import { Page } from '@/shell/Page'
import { useWorkspace } from '@/shell/queries'
import type { WorkItemListSearch } from './listSearch'
import { WorkItemsList } from './WorkItemsList'

export function WorkItemsPage({ search, onSearchChange }: { search: WorkItemListSearch; onSearchChange: (change: WorkItemListSearch) => void }) {
  const { workspace } = useWorkspace()
  return <Page title="Work Items">{workspace && <WorkItemsList workspaceId={workspace.id} search={search} onSearchChange={onSearchChange} />}</Page>
}
