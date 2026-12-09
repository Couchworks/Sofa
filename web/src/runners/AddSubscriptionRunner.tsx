import { useForm } from 'react-hook-form'
import { Field } from '@/components/Field'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import type { Vendor } from '@/lib/levels'
import { signInCommand } from './signIns'
import { useAddingASubscriptionRunner } from './queries'
import { RunnerNotAdded } from './RunnerNotAdded'
import { AddRunnerFooter } from './AddRunnerFooter'

type NewSubscriptionRunner = { name: string }

const eachVendorsPlan: Record<Vendor, { title: string; description: string; placeholder: string }> = {
  Anthropic: {
    title: 'Your Claude subscription',
    description:
      'A personal Runner on your own Claude subscription, for the Requests you delegate. You sign it in yourself on Sofa’s box; Sofa never sees the sign-in.',
    placeholder: 'My Max plan',
  },
  OpenAI: {
    title: 'Your ChatGPT plan',
    description:
      'A personal Runner on your own ChatGPT plan, for the Requests you delegate, running Codex. You sign it in yourself on Sofa’s box with a one-time code, so turn device code login on in ChatGPT’s security settings first; Sofa never sees the sign-in. It runs one Run at once, as its sign-in’s refresh token rotates.',
    placeholder: 'My Plus plan',
  },
}

export function AddSubscriptionRunner({ workspaceId, vendor }: { workspaceId: string; vendor: Vendor }) {
  const form = useForm<NewSubscriptionRunner>({ defaultValues: { name: '' } })
  const adding = useAddingASubscriptionRunner()
  const plan = eachVendorsPlan[vendor]
  const id = `${vendor.toLowerCase()}-subscription`
  const add = form.handleSubmit(({ name }) =>
    adding.mutate({ params: { path: { workspaceId } }, body: { name: name.trim(), runsAtOnce: null, vendor } }, { onSuccess: () => form.reset() }),
  )

  return (
    <Card>
      <CardHeader>
        <CardTitle>{plan.title}</CardTitle>
        <CardDescription>{plan.description}</CardDescription>
      </CardHeader>
      <form onSubmit={add}>
        <CardContent className="flex flex-col gap-4">
          <Field id={`${id}-name`} label="Name" className="flex flex-col gap-2" placeholder={plan.placeholder} {...form.register('name')} />
          {adding.isSuccess && (
            <Alert>
              <AlertTitle>{adding.data.name} is added</AlertTitle>
              <AlertDescription>
                Sign it in from a terminal on Sofa&apos;s box: <code className="font-mono">{signInCommand(adding.data.id)}</code>
              </AlertDescription>
            </Alert>
          )}
          {adding.isError && <RunnerNotAdded error={adding.error} />}
        </CardContent>
        <AddRunnerFooter adding={adding.isPending}>Add subscription Runner</AddRunnerFooter>
      </form>
    </Card>
  )
}
