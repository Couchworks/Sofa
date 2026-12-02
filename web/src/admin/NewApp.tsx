import { useForm } from 'react-hook-form'
import type { components } from '@/api/schema'
import { Field } from '@/components/Field'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { CardContent, CardFooter } from '@/components/ui/card'
import { useCreatingTheGitHubApp } from './queries'

type GitHubAppStatus = components['schemas']['GitHubAppStatus']

type NewGitHubApp = { organisation: string; name: string }

export function NewApp({ app, workspaceId }: { app: GitHubAppStatus; workspaceId: string }) {
  const { register, handleSubmit } = useForm<NewGitHubApp>({ defaultValues: { organisation: '', name: '' } })
  const creation = useCreatingTheGitHubApp()

  const create = handleSubmit(({ organisation, name }) =>
    creation.mutate({
      params: { path: { workspaceId } },
      body: { organisation: organisation.trim() || null, name: name.trim() || null },
    }),
  )

  return (
    <form onSubmit={create}>
      <CardContent className="flex flex-col gap-4">
        {!app.gitHubCanReachPublicAddress && (
          <Alert>
            <AlertTitle>GitHub can’t reach {app.publicAddress}</AlertTitle>
            <AlertDescription>
              The App will be created with its webhooks off. Run Sofa behind a public address, such as a tunnel, before
              creating it to receive GitHub’s events.
            </AlertDescription>
          </Alert>
        )}
        <Field
          id="organisation"
          label="Organisation"
          className="flex flex-col gap-2"
          placeholder="Leave empty for your own account"
          {...register('organisation')}
        />
        <Field id="name" label="Name on GitHub" className="flex flex-col gap-2" placeholder="Sofa and the organisation’s name" {...register('name')} />
        {creation.isError && (
          <Alert variant="destructive">
            <AlertTitle>{creation.error?.title ?? 'The App couldn’t be started'}</AlertTitle>
          </Alert>
        )}
      </CardContent>
      <CardFooter className="mt-4">
        <Button type="submit" disabled={creation.isPending}>
          Create on GitHub
        </Button>
      </CardFooter>
    </form>
  )
}
