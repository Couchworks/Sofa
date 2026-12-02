import { signOut } from '@/auth/session'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { useMe } from './queries'
import { GitHubAccount } from './GitHubAccount'

type Me = ReturnType<typeof useMe>

export function SignedInUser({ me }: { me: Me }) {
  return (
    <Card className="w-full max-w-sm">
      <CardHeader>
        <CardTitle>{me.data?.name ?? 'Signed in'}</CardTitle>
        <CardDescription>
          {me.data
            ? (me.data.email ?? me.data.gitHubLogin)
            : me.isError
              ? 'Sofa could not say who you are.'
              : 'Finding out who you are…'}
        </CardDescription>
      </CardHeader>
      <CardContent className="grid gap-4">
        {me.data?.workspaces.map((workspace) => (
          <div key={workspace.id} className="flex flex-wrap items-center gap-2 text-sm">
            <span className="font-medium">{workspace.name}</span>
            {workspace.isAdmin && <Badge variant="secondary">Admin</Badge>}
            {workspace.teams.map((team) => (
              <Badge key={team.id} variant="outline">
                {team.name}
              </Badge>
            ))}
          </div>
        ))}
        {me.data && <GitHubAccount login={me.data.gitHubLogin} />}
        <Button variant="outline" onClick={() => void signOut()}>
          Sign out
        </Button>
      </CardContent>
    </Card>
  )
}
