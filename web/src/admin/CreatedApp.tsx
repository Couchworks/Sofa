import type { components } from '@/api/schema'
import { Alert, AlertTitle } from '@/components/ui/alert'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { CardContent, CardFooter } from '@/components/ui/card'
import { useInstallingTheGitHubApp } from './queries'

type GitHubAppStatus = components['schemas']['GitHubAppStatus']

export function CreatedApp({ app, workspaceId }: { app: GitHubAppStatus; workspaceId: string }) {
  const installation = useInstallingTheGitHubApp()

  return (
    <>
      <CardContent className="flex items-center justify-between gap-2">
        <a className="font-medium underline-offset-4 hover:underline" href={app.htmlUrl ?? undefined}>
          {app.name}
        </a>
        <Badge>Created</Badge>
      </CardContent>
      {installation.isError && (
        <CardContent>
          <Alert variant="destructive">
            <AlertTitle>{installation.error?.title ?? 'The installation couldn’t be started'}</AlertTitle>
          </Alert>
        </CardContent>
      )}
      <CardFooter>
        <Button
          disabled={installation.isPending}
          onClick={() => installation.mutate({ params: { path: { workspaceId } } })}
        >
          Install on GitHub
        </Button>
      </CardFooter>
    </>
  )
}
