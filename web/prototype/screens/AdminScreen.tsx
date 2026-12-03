import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { connections, gitHubApp, teams, users } from '../data'
import { set, useParams } from '../nav'
import { Section, Tabs } from '../bits'
import { Shell } from '../Shell'

export function AdminScreen() {
  const params = useParams()
  const tab = params.get('tab') ?? 'users'
  return (
    <Shell section="admin" crumbs={[{ label: 'Admin' }, { label: tab === 'github' ? 'GitHub' : tab === 'teams' ? 'Teams' : 'Users' }]} wide={false}>
      <Tabs tabs={[{ key: 'users', label: 'Users', count: users.length }, { key: 'teams', label: 'Teams', count: teams.length }, { key: 'github', label: 'GitHub' }]} current={tab} onChange={(next) => set({ tab: next })} />
      {tab === 'users' && (
        <Section title="Users of the Workspace" actions={<Button size="sm">Add a User</Button>}>
          <ul className="divide-y rounded-lg border">
            {users.map((user) => (
              <li key={user.userId} className="flex items-center gap-3 px-4 py-3 text-sm">
                <span className="bg-muted grid size-8 place-items-center rounded-full text-xs font-medium">{user.name[0]}</span>
                <span className="flex-1">{user.name}<span className="text-muted-foreground block text-xs">@{user.gitHubLogin} · {user.email}</span></span>
                {user.isAdmin && <Badge variant="outline">Admin</Badge>}
              </li>
            ))}
          </ul>
        </Section>
      )}
      {tab === 'teams' && teams.map((team) => (
        <Section key={team.id} title={team.name} description="Everyone in the Team may spend its team Runners." actions={<Button size="sm" variant="outline">Add a member</Button>}>
          <ul className="divide-y rounded-lg border">
            {(team.users ?? team.members ?? []).map((member: any) => (
              <li key={member.userId ?? member.id} className="flex items-center gap-3 px-4 py-3 text-sm">
                <span className="flex-1">{member.name}</span>
                <Button size="xs" variant="outline">Remove</Button>
              </li>
            ))}
          </ul>
        </Section>
      ))}
      {tab === 'github' && (
        <>
          <Section title="GitHub App" description="Sofa reaches GitHub through an App of its own.">
            <div className="flex items-center gap-3 rounded-lg border p-4 text-sm">
              <span className="flex-1 font-medium">{gitHubApp?.name ?? 'Sofa'}</span>
              <Badge variant="secondary">Created</Badge>
              <Button size="sm" variant="outline">Install on GitHub</Button>
            </div>
          </Section>
          <Section title="Connections" description="Each account the App is installed on.">
            <ul className="divide-y rounded-lg border">
              {connections.map((connection) => (
                <li key={connection.id} className="flex items-center gap-3 px-4 py-3 text-sm">
                  <span className="flex-1">{connection.account}<span className="text-muted-foreground block text-xs">GitHub {connection.accountType?.toLowerCase() ?? 'account'}</span></span>
                  <Badge variant="secondary">{connection.suspended ? 'Suspended' : 'Active'}</Badge>
                </li>
              ))}
            </ul>
          </Section>
        </>
      )}
    </Shell>
  )
}
