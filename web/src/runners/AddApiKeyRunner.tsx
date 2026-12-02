import { useForm } from 'react-hook-form'
import { problemOf } from '@/lib/problems'
import { Field } from '@/components/Field'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from '@/components/ui/card'
import { useAddingAnApiKeyRunner } from './queries'
import { defaultRunsAtOnce } from './runsAtOnce'

type NewApiKeyRunner = { name: string; apiKey: string }

export function AddApiKeyRunner({ workspaceId, forTheTeam }: { workspaceId: string; forTheTeam: boolean }) {
  const form = useForm<NewApiKeyRunner>({ defaultValues: { name: '', apiKey: '' } })
  const adding = useAddingAnApiKeyRunner()
  const id = forTheTeam ? 'team-key' : 'personal-key'
  const add = form.handleSubmit(({ name, apiKey }) =>
    adding.mutate(
      { params: { path: { workspaceId } }, body: { name: name.trim(), apiKey: apiKey.trim(), runsAtOnce: defaultRunsAtOnce, forTheTeam } },
      { onSuccess: () => form.reset() },
    ),
  )

  return (
    <Card>
      <CardHeader>
        <CardTitle>{forTheTeam ? 'The Team’s API key' : 'Your API key'}</CardTitle>
        <CardDescription>
          {forTheTeam
            ? 'A team Runner on an Anthropic API key, for anyone in the Team.'
            : 'A personal Runner on your own Anthropic API key, for the Requests you delegate.'}{' '}
          The key is kept encrypted and never shown again.
        </CardDescription>
      </CardHeader>
      <form onSubmit={add}>
        <CardContent className="flex flex-col gap-4">
          <Field id={`${id}-name`} label="Name" className="flex flex-col gap-2" {...form.register('name')} />
          <Field
            id={`${id}-api-key`}
            label="API key"
            className="flex flex-col gap-2"
            type="password"
            autoComplete="off"
            placeholder="sk-ant-…"
            {...form.register('apiKey')}
          />
          {adding.isSuccess && (
            <Alert>
              <AlertTitle>{adding.data.name} is added</AlertTitle>
              <AlertDescription>Its key is saved and won’t be shown again.</AlertDescription>
            </Alert>
          )}
          {adding.isError && (
            <Alert variant="destructive">
              <AlertTitle>{problemOf(adding.error, 'The Runner couldn’t be added')}</AlertTitle>
            </Alert>
          )}
        </CardContent>
        <CardFooter className="mt-4">
          <Button type="submit" disabled={adding.isPending}>
            {forTheTeam ? 'Add team Runner' : 'Add API key Runner'}
          </Button>
        </CardFooter>
      </form>
    </Card>
  )
}
