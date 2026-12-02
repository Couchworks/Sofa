import { Badge } from '@/components/ui/badge'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { useGitHubApp } from './queries'
import { CreatedApp } from './CreatedApp'
import { NewApp } from './NewApp'

export function GitHubAppCard({ workspaceId }: { workspaceId: string }) {
  const app = useGitHubApp(workspaceId)

  return (
    <Card>
      <CardHeader>
        <CardTitle>GitHub App</CardTitle>
        <CardDescription>
          Sofa reaches GitHub through an App of its own. Each organisation or account it is installed on becomes a
          Connection.
        </CardDescription>
      </CardHeader>
      {app.isPending && (
        <CardContent>
          <Badge variant="secondary">Checking…</Badge>
        </CardContent>
      )}
      {app.isError && (
        <CardContent>
          <Badge variant="destructive">Unreachable</Badge>
        </CardContent>
      )}
      {app.data &&
        (app.data.created ? (
          <CreatedApp app={app.data} workspaceId={workspaceId} />
        ) : (
          <NewApp app={app.data} workspaceId={workspaceId} />
        ))}
    </Card>
  )
}
