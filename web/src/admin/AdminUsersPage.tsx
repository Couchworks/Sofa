import { EmptyState } from '@/components/EmptyState'
import { LoadFailed } from '@/components/LoadFailed'
import { Loading } from '@/components/Loading'
import { NotFound } from '@/components/NotFound'
import { Badge } from '@/components/ui/badge'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { Page } from '@/shell/Page'
import { useWorkspace } from '@/shell/queries'
import { useTeams, useUsers } from '@/team/queries'
import { AddUserCard } from './AddUserCard'

export function AdminUsersPage() {
  const { workspace } = useWorkspace()
  const users = useUsers(workspace?.isAdmin ? workspace.id : '')
  const teams = useTeams(workspace?.isAdmin ? workspace.id : '')
  const teamsOf = (userId: string) => (teams.data ?? []).filter((team) => team.users.some((member) => member.userId === userId)).map((team) => team.name)

  return (
    <Page title="Users" crumbs={[{ label: 'Admin' }]}>
      {workspace && !workspace.isAdmin && <NotFound problem="Only an Admin of the Workspace sees its Users." />}
      {workspace?.isAdmin && (
        <>
          {users.isPending && <Loading what="the Users" />}
          {users.isError && <LoadFailed error={users.error} couldNot="Sofa could not list the Users." onRetry={users.refetch} />}
          {users.data?.length === 0 && <EmptyState title="No Users yet.">Add one by their GitHub login.</EmptyState>}
          {users.data && users.data.length > 0 && (
            <div className="overflow-hidden rounded-lg border">
              <Table aria-label="Users">
                <TableHeader className="bg-muted/50">
                  <TableRow>
                    <TableHead>User</TableHead>
                    <TableHead>GitHub</TableHead>
                    <TableHead className="hidden sm:table-cell">Teams</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {users.data.map((user) => (
                    <TableRow key={user.userId}>
                      <TableCell>
                        <span className="flex flex-wrap items-center gap-2">
                          <span className="font-medium">{user.name}</span>
                          {user.isAdmin && <Badge variant="secondary">Admin</Badge>}
                        </span>
                        {user.email && <span className="text-muted-foreground block text-xs">{user.email}</span>}
                      </TableCell>
                      <TableCell>{user.gitHubLogin ?? <span className="text-muted-foreground">not linked</span>}</TableCell>
                      <TableCell className="hidden whitespace-normal sm:table-cell">{teamsOf(user.userId).join(', ') || '—'}</TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </div>
          )}
          <div className="max-w-xl">
            <AddUserCard workspaceId={workspace.id} />
          </div>
        </>
      )}
    </Page>
  )
}
