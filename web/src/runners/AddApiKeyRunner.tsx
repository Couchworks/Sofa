import { useForm } from 'react-hook-form'
import { Field } from '@/components/Field'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { useAddingAnApiKeyRunner } from './queries'
import { defaultRunsAtOnce } from './runsAtOnce'
import { RunnerNotAdded } from './RunnerNotAdded'
import { AddRunnerFooter } from './AddRunnerFooter'
import type { Vendor } from '@/lib/levels'

type NewApiKeyRunner = { name: string; apiKey: string }

const whatEachVendorsKeyLooksLike: Record<Vendor, string> = { Anthropic: 'sk-ant-…', OpenAI: 'sk-proj-…' }

const whereEachVendorsKeyGoes: Record<Vendor, string> = {
  Anthropic: 'It is kept encrypted and never shown again.',
  OpenAI: 'It is kept encrypted, never shown again, and never enters a Run’s container: each Run reaches OpenAI through a forwarder of its own that holds it.',
}

export function AddApiKeyRunner({ workspaceId, vendor, forTheTeam }: { workspaceId: string; vendor: Vendor; forTheTeam: boolean }) {
  const form = useForm<NewApiKeyRunner>({ defaultValues: { name: '', apiKey: '' } })
  const adding = useAddingAnApiKeyRunner()
  const id = `${forTheTeam ? 'team' : 'personal'}-${vendor.toLowerCase()}-key`
  const add = form.handleSubmit(({ name, apiKey }) =>
    adding.mutate(
      { params: { path: { workspaceId } }, body: { name: name.trim(), apiKey: apiKey.trim(), runsAtOnce: defaultRunsAtOnce, forTheTeam, vendor } },
      { onSuccess: () => form.reset() },
    ),
  )

  return (
    <Card>
      <CardHeader>
        <CardTitle>{forTheTeam ? `The Team’s ${vendor} API key` : `Your ${vendor} API key`}</CardTitle>
        <CardDescription>
          {forTheTeam
            ? `A team Runner on an ${vendor} API key, for anyone in the Team.`
            : `A personal Runner on your own ${vendor} API key, for the Requests you delegate.`}{' '}
          {whereEachVendorsKeyGoes[vendor]}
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
            placeholder={whatEachVendorsKeyLooksLike[vendor]}
            {...form.register('apiKey')}
          />
          {adding.isSuccess && (
            <Alert>
              <AlertTitle>{adding.data.name} is added</AlertTitle>
              <AlertDescription>Its key is saved and won’t be shown again.</AlertDescription>
            </Alert>
          )}
          {adding.isError && <RunnerNotAdded error={adding.error} />}
        </CardContent>
        <AddRunnerFooter adding={adding.isPending}>{forTheTeam ? 'Add team Runner' : 'Add API key Runner'}</AddRunnerFooter>
      </form>
    </Card>
  )
}
