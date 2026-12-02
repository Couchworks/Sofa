import { AdminArea } from '@/admin/AdminArea'
import { ReturnFromGitHub } from '@/admin/ReturnFromGitHub'
import { Centered } from '@/components/Centered'
import { Navigation } from './Navigation'
import { useMe } from './queries'
import { SignedInUser } from './SignedInUser'
import { GatewayStatus } from './GatewayStatus'

export function Home() {
  const me = useMe()
  const administered = me.data?.workspaces.find((workspace) => workspace.isAdmin)
  return (
    <Centered>
      <Navigation />
      <div className="flex w-full max-w-sm flex-col gap-4">
        <ReturnFromGitHub />
      </div>
      <SignedInUser me={me} />
      {administered && <AdminArea workspaceId={administered.id} />}
      <GatewayStatus />
    </Centered>
  )
}
