import { useForm } from 'react-hook-form'
import { Field } from '@/components/Field'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from '@/components/ui/card'
import { useAddingAUser } from './queries'

type AddedByLogin = { gitHubLogin: string }

export function AddUserCard({ workspaceId }: { workspaceId: string }) {
  const { register, handleSubmit, reset } = useForm<AddedByLogin>({ defaultValues: { gitHubLogin: '' } })
  const adding = useAddingAUser()

  const add = handleSubmit(({ gitHubLogin }) =>
    adding.mutate({ params: { path: { workspaceId } }, body: { gitHubLogin: gitHubLogin.trim() } }, { onSuccess: () => reset() }),
  )

  return (
    <Card>
      <CardHeader>
        <CardTitle>Add a User</CardTitle>
        <CardDescription>By their GitHub login. They join this Workspace when they first sign in with GitHub.</CardDescription>
      </CardHeader>
      <form onSubmit={add}>
        <CardContent className="flex flex-col gap-4">
          <Field
            id="github-login"
            label="GitHub login"
            className="flex flex-col gap-2"
            placeholder="octocat"
            {...register('gitHubLogin', { required: true })}
          />
          {adding.isSuccess && (
            <Alert>
              <AlertTitle>{adding.data.gitHubLogin} is added</AlertTitle>
              <AlertDescription>They join when they sign in with GitHub.</AlertDescription>
            </Alert>
          )}
          {adding.isError && (
            <Alert variant="destructive">
              <AlertTitle>{adding.error?.title ?? 'They couldn’t be added'}</AlertTitle>
            </Alert>
          )}
        </CardContent>
        <CardFooter className="mt-4">
          <Button type="submit" disabled={adding.isPending}>
            Add
          </Button>
        </CardFooter>
      </form>
    </Card>
  )
}
