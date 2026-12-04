import { Badge } from '@/components/ui/badge'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { dayOf } from '@/lib/moments'
import { MissingGrants } from './MissingGrants'
import { useConnections } from './queries'


export function ConnectionsCard({ workspaceId }: { workspaceId: string }) {
  const connections = useConnections(workspaceId)

  return (
    <Card>
      <CardHeader>
        <CardTitle>Connections</CardTitle>
        <CardDescription>This Workspace’s links to outside systems.</CardDescription>
      </CardHeader>
      <CardContent>
        {connections.isPending && <Badge variant="secondary">Checking…</Badge>}
        {connections.isError && <Badge variant="destructive">Unreachable</Badge>}
        {connections.data?.length === 0 && (
          <p className="text-muted-foreground text-sm">
            No Connections yet. Install the GitHub App on an organisation or account to add one.
          </p>
        )}
        {connections.data && connections.data.length > 0 && (
          <ul className="flex flex-col gap-3">
            {connections.data.map((connection) => (
              <li key={connection.id} className="flex flex-col gap-2">
                <div className="flex items-center justify-between gap-2">
                  <div className="flex flex-col">
                    <span className="font-medium">{connection.account}</span>
                    <span className="text-muted-foreground text-xs">
                      {connection.system} {connection.accountType.toLowerCase()}, added{' '}
                      {dayOf(connection.addedAt)}
                    </span>
                  </div>
                  {connection.suspended ? (
                    <Badge variant="destructive">Suspended</Badge>
                  ) : connection.missingGrants?.length ? (
                    <Badge variant="destructive">Needs permissions</Badge>
                  ) : (
                    <Badge variant="secondary">Active</Badge>
                  )}
                </div>
                {!connection.suspended && connection.missingGrants && connection.missingGrants.length > 0 && (
                  <MissingGrants account={connection.account} accountType={connection.accountType} missing={connection.missingGrants} />
                )}
              </li>
            ))}
          </ul>
        )}
      </CardContent>
    </Card>
  )
}
