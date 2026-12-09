import { Plus } from 'lucide-react'
import { useState } from 'react'
import { Dropdown } from '@/components/Dropdown'
import { Field } from '@/components/Field'
import { buttonVariants } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle, DialogTrigger } from '@/components/ui/dialog'
import { AddApiKeyRunner } from './AddApiKeyRunner'
import { AddSubscriptionRunner } from './AddSubscriptionRunner'
import type { Vendor } from '@/lib/levels'

type Kind = `${Vendor}Subscription` | `${'own' | 'team'}${Vendor}Key`

const keys: { value: Kind; label: string; vendor: Vendor; forTheTeam: boolean }[] = [
  { value: 'ownAnthropicKey', label: 'Your Anthropic API key', vendor: 'Anthropic', forTheTeam: false },
  { value: 'teamAnthropicKey', label: "The Team's Anthropic API key", vendor: 'Anthropic', forTheTeam: true },
  { value: 'ownOpenAIKey', label: 'Your OpenAI API key', vendor: 'OpenAI', forTheTeam: false },
  { value: 'teamOpenAIKey', label: "The Team's OpenAI API key", vendor: 'OpenAI', forTheTeam: true },
]

const subscriptions: { value: Kind; label: string; vendor: Vendor; forTheTeam: false }[] = [
  { value: 'AnthropicSubscription', label: 'Your Claude subscription', vendor: 'Anthropic', forTheTeam: false },
  { value: 'OpenAISubscription', label: 'Your ChatGPT plan', vendor: 'OpenAI', forTheTeam: false },
]

const kinds = [...subscriptions, ...keys]

export function AddARunner({ workspaceId, isAdmin }: { workspaceId: string; isAdmin: boolean }) {
  const [kind, setKind] = useState<Kind>('AnthropicSubscription')
  const key = keys.find((choice) => choice.value === kind)
  const subscription = subscriptions.find((choice) => choice.value === kind)

  return (
    <Dialog>
      <DialogTrigger className={buttonVariants({ size: 'sm' })}>
        <Plus aria-hidden />
        Add a Runner
      </DialogTrigger>
      <DialogContent className="max-h-[90svh] overflow-y-auto sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>Add a Runner</DialogTitle>
          <DialogDescription>A set of credentials Sofa may start Runs with.</DialogDescription>
        </DialogHeader>
        <Field id="runner-kind" label="Which kind">
          <Dropdown
            options={kinds.filter((choice) => isAdmin || !choice.forTheTeam).map(({ value, label }) => ({ value, label }))}
            value={kind}
            onValueChange={(chosen) => setKind(chosen as Kind)}
          />
        </Field>
        {key && <AddApiKeyRunner key={key.value} workspaceId={workspaceId} vendor={key.vendor} forTheTeam={key.forTheTeam} />}
        {subscription && <AddSubscriptionRunner key={subscription.value} workspaceId={workspaceId} vendor={subscription.vendor} />}
      </DialogContent>
    </Dialog>
  )
}
