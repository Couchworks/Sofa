import { AdminArea } from '@/admin/AdminArea'
import { ReturnFromGitHub } from '@/admin/ReturnFromGitHub'
import { GatewayStatus } from './GatewayStatus'
import { Page } from './Page'
import { useMe } from './queries'
import { SignedInUser } from './SignedInUser'

export function HomePage() {
  const me = useMe()
  const administered = me.data?.workspaces.find((workspace) => workspace.isAdmin)
  return (
    <Page title="Home">
      <div className="flex max-w-sm flex-col gap-4">
        <ReturnFromGitHub />
        <SignedInUser me={me} />
        {administered && <AdminArea workspaceId={administered.id} />}
        <GatewayStatus />
      </div>
    </Page>
  )
}
