import { Button } from '@/components/ui/button'
import { useLinkingGitHub } from './queries'

export function GitHubAccount({ login }: { login: string | null }) {
  const link = useLinkingGitHub()

  if (login) {
    return <p className="text-muted-foreground text-sm">Signs in with GitHub as {login}.</p>
  }

  return (
    <div className="flex flex-col gap-2">
      <Button variant="outline" disabled={link.isPending} onClick={() => link.mutate({})}>
        Link your GitHub account
      </Button>
      {link.isError && (
        <p role="alert" className="text-destructive text-sm">
          {link.error?.title ?? 'Linking couldn’t start.'}
        </p>
      )}
    </div>
  )
}
