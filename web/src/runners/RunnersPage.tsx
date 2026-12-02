import { useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import type { components } from '@/api/schema'
import { Page } from '@/shell/Page'
import { problemOf } from '@/lib/problems'
import { useWorkspace } from '@/shell/queries'
import { Field } from '@/components/Field'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { useAddingAnApiKeyRunner, useAddingASubscriptionRunner, useLimitingRunsAtOnce, useRunners } from './queries'

type Runner = components['schemas']['RunnerDetails']

const defaultRunsAtOnce = 2
const warnBeforeTheSignInEndsMs = 3 * 24 * 60 * 60 * 1000
const signInEnds = new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' })

function signInCommand(runnerId: string) {
  return `sofa runner login ${runnerId}`
}

export function RunnersPage() {
  const { workspace } = useWorkspace()
  if (!workspace) return <Page title="Runners">{null}</Page>

  return (
    <Page title="Runners">
      <RunnerList workspaceId={workspace.id} />
      <AddSubscriptionRunner workspaceId={workspace.id} />
      <AddApiKeyRunner workspaceId={workspace.id} forTheTeam={false} />
      {workspace.isAdmin && <AddApiKeyRunner workspaceId={workspace.id} forTheTeam />}
    </Page>
  )
}

function RunnerList({ workspaceId }: { workspaceId: string }) {
  const runners = useRunners(workspaceId)

  if (runners.isPending) return <Badge variant="secondary">Loading…</Badge>
  if (runners.isError) return <Badge variant="destructive">Unreachable</Badge>
  if (runners.data.length === 0) {
    return <p className="text-muted-foreground text-sm">No Runners yet: add one below to start Runs on.</p>
  }

  return (
    <ul className="flex flex-col gap-3">
      {runners.data.map((runner) => (
        <li key={runner.id}>
          <RunnerItem workspaceId={workspaceId} runner={runner} />
        </li>
      ))}
    </ul>
  )
}

type RunsAtOnce = { runsAtOnce: string }

function RunnerItem({ workspaceId, runner }: { workspaceId: string; runner: Runner }) {
  const form = useForm<RunsAtOnce>({ defaultValues: { runsAtOnce: String(runner.runsAtOnce) } })
  const runsAtOnce = useWatch({ control: form.control, name: 'runsAtOnce' })
  const limiting = useLimitingRunsAtOnce()
  const id = `runner-${runner.id}`
  const limit = form.handleSubmit((values) =>
    limiting.mutate({ params: { path: { workspaceId, runnerId: runner.id } }, body: { runsAtOnce: Number(values.runsAtOnce) } }),
  )

  return (
    <Card size="sm">
      <CardHeader>
        <CardTitle className="flex flex-wrap items-center gap-2">
          {runner.name}
          <Badge variant="outline">{runner.owner.kind === 'Team' ? 'Team' : 'Personal'}</Badge>
          <Badge variant="outline">{runner.kind === 'Subscription' ? 'Subscription' : 'API key'}</Badge>
        </CardTitle>
        <CardDescription>{runner.kind === 'ApiKey' ? 'Its API key is saved, and never shown again.' : <SignInState runner={runner} />}</CardDescription>
      </CardHeader>
      <CardContent className="mt-2 flex flex-col gap-3">
        {runner.kind === 'Subscription' && <SignInWarning runner={runner} />}
        {runner.kind === 'Subscription' && (
          <div className="flex flex-col gap-1">
            <span className="text-muted-foreground text-xs">Sign it in from a terminal on Sofa&apos;s box:</span>
            <code className="bg-muted rounded px-2 py-1 font-mono text-xs break-all">{signInCommand(runner.id)}</code>
          </div>
        )}
        <form className="flex items-end gap-2" onSubmit={limit}>
          <Field id={`${id}-runs-at-once`} label="Runs at once" className="flex flex-col gap-1">
            <Input type="number" min={1} className="w-24" {...form.register('runsAtOnce')} />
          </Field>
          <Button type="submit" variant="outline" disabled={Number(runsAtOnce) === runner.runsAtOnce || limiting.isPending}>
            Save
          </Button>
        </form>
        {limiting.isError && (
          <p role="alert" className="text-destructive text-sm">
            {problemOf(limiting.error, 'The limit couldn’t be changed.')}
          </p>
        )}
      </CardContent>
    </Card>
  )
}

function SignInState({ runner }: { runner: Runner }) {
  if (!runner.signIn?.signedIn) return <>Not signed in yet.</>
  return runner.signIn.endsAt ? <>Signed in until {signInEnds.format(new Date(runner.signIn.endsAt))}.</> : <>Signed in.</>
}

function signInEndsSoon(runner: Runner, now: number) {
  const endsAt = runner.signIn?.signedIn && runner.signIn.endsAt ? new Date(runner.signIn.endsAt).getTime() : null
  return endsAt !== null && endsAt - now <= warnBeforeTheSignInEndsMs
}

function SignInWarning({ runner }: { runner: Runner }) {
  const [now] = useState(() => Date.now())
  if (!signInEndsSoon(runner, now)) return null
  const ended = new Date(runner.signIn!.endsAt!).getTime() <= now
  return (
    <Alert variant="destructive">
      <AlertTitle>{ended ? 'Its sign-in has ended' : 'Its sign-in ends soon'}</AlertTitle>
      <AlertDescription>Its Runs are refused once it ends. Sign it in again from a terminal on Sofa&apos;s box.</AlertDescription>
    </Alert>
  )
}

type NewSubscriptionRunner = { name: string }

function AddSubscriptionRunner({ workspaceId }: { workspaceId: string }) {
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

type NewApiKeyRunner = { name: string; apiKey: string }

function AddApiKeyRunner({ workspaceId, forTheTeam }: { workspaceId: string; forTheTeam: boolean }) {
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
