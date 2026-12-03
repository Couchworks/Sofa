import { Controller, useForm, useWatch } from 'react-hook-form'
import type { components } from '@/api/schema'
import { Field } from '@/components/Field'
import { Dropdown } from '@/components/Dropdown'
import { problemOf } from '@/lib/problems'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { useAddingToATeam, useRemovingFromATeam, useUsers } from './queries'

type Team = components['schemas']['WorkspaceTeam']

type UserToAdd = { userId: string }

export function TeamCard({ workspaceId, team }: { workspaceId: string; team: Team }) {
  const users = useUsers(workspaceId)
  const form = useForm<UserToAdd>({ defaultValues: { userId: '' } })
  const adding = useWatch({ control: form.control, name: 'userId' })
  const add = useAddingToATeam()
  const remove = useRemovingFromATeam()
  const outside = users.data?.filter((user) => !team.users.some((inTeam) => inTeam.userId === user.userId)) ?? []
  const failed = add.error ?? remove.error

  return (
    <Card>
      <CardHeader>
        <CardTitle>{team.name}</CardTitle>
        <CardDescription>Everyone in the Team may spend its team Runners.</CardDescription>
      </CardHeader>
      <CardContent className="flex flex-col gap-4">
        <ul className="flex flex-col gap-2">
          {team.users.map((inTeam) => (
            <li key={inTeam.userId} className="flex items-center justify-between gap-2 text-sm">
              <span>
                {inTeam.name}
                {inTeam.gitHubLogin && <span className="text-muted-foreground"> · {inTeam.gitHubLogin}</span>}
              </span>
              <Button
                variant="outline"
                size="sm"
                disabled={remove.isPending}
                onClick={() => remove.mutate({ params: { path: { workspaceId, teamId: team.id, userId: inTeam.userId } } })}
              >
                Remove {inTeam.name}
              </Button>
            </li>
          ))}
        </ul>
        {outside.length > 0 && (
          <form
            className="flex items-end gap-2"
            onSubmit={form.handleSubmit(({ userId }) =>
              add.mutate({ params: { path: { workspaceId, teamId: team.id } }, body: { userId } }, { onSuccess: () => form.reset() }),
            )}
          >
            <Controller
              control={form.control}
              name="userId"
              render={({ field }) => (
                <Field id={`team-${team.id}-add`} label={`Add to ${team.name}`} className="flex flex-1 flex-col gap-1">
                  <Dropdown
                    options={[
                      { value: '', label: 'Choose a User…' },
                      ...outside.map((user) => ({ value: user.userId, label: user.gitHubLogin ? `${user.name} (${user.gitHubLogin})` : user.name })),
                    ]}
                    value={field.value}
                    onValueChange={field.onChange}
                  />
                </Field>
              )}
            />
            <Button type="submit" disabled={adding === '' || add.isPending}>
              Add
            </Button>
          </form>
        )}
        {failed && (
          <p role="alert" className="text-destructive text-sm">
            {problemOf(failed, 'The Team couldn’t be changed.')}
          </p>
        )}
      </CardContent>
    </Card>
  )
}
