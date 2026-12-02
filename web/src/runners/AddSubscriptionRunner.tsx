import { useForm } from 'react-hook-form'
import { problemOf } from '@/lib/problems'
import { Field } from '@/components/Field'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from '@/components/ui/card'
import { signInCommand } from './signIns'
import { useAddingASubscriptionRunner } from './queries'
import { defaultRunsAtOnce } from './runsAtOnce'

type NewSubscriptionRunner = { name: string }

export function AddSubscriptionRunner({ workspaceId }: { workspaceId: string }) {
  const form = useForm<NewSubscriptionRunner>({ defaultValues: { name: '' } })
  const adding = useAddingASubscriptionRunner()
  const add = form.handleSubmit(({ name }) =>
    adding.mutate(
      { params: { path: { workspaceId } }, body: { name: name.trim(), runsAtOnce: defaultRunsAtOnce } },
      { onSuccess: () => form.reset() },
    ),
  )

  return (
    <Card>
      <CardHeader>
        <CardTitle>Your subscription</CardTitle>
        <CardDescription>
          A personal Runner on your own Claude subscription, for the Requests you delegate. You sign it in yourself on Sofa&apos;s box;
          Sofa never sees the sign-in.
        </CardDescription>
      </CardHeader>
      <form onSubmit={add}>
        <CardContent className="flex flex-col gap-4">
          <Field id="subscription-name" label="Name" className="flex flex-col gap-2" placeholder="My Max plan" {...form.register('name')} />
          {adding.isSuccess && (
            <Alert>
              <AlertTitle>{adding.data.name} is added</AlertTitle>
              <AlertDescription>
                Sign it in from a terminal on Sofa&apos;s box: <code className="font-mono">{signInCommand(adding.data.id)}</code>
              </AlertDescription>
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
            Add subscription Runner
          </Button>
        </CardFooter>
      </form>
    </Card>
  )
}
