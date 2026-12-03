import { Plus } from 'lucide-react'
import { useState } from 'react'
import { Dropdown } from '@/components/Dropdown'
import { Field } from '@/components/Field'
import { buttonVariants } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle, DialogTrigger } from '@/components/ui/dialog'
import { AddApiKeyRunner } from './AddApiKeyRunner'
import { AddSubscriptionRunner } from './AddSubscriptionRunner'

type Kind = 'subscription' | 'apiKey' | 'teamApiKey'

const kinds: { value: Kind; label: string }[] = [
  { value: 'subscription', label: 'Your Claude subscription' },
  { value: 'apiKey', label: 'Your Anthropic API key' },
  { value: 'teamApiKey', label: "The Team's Anthropic API key" },
]

export function AddARunner({ workspaceId, isAdmin }: { workspaceId: string; isAdmin: boolean }) {
  const [kind, setKind] = useState<Kind>('subscription')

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
          <Dropdown options={isAdmin ? kinds : kinds.filter((choice) => choice.value !== 'teamApiKey')} value={kind} onValueChange={(chosen) => setKind(chosen as Kind)} />
        </Field>
        {kind === 'subscription' && <AddSubscriptionRunner workspaceId={workspaceId} />}
        {kind === 'apiKey' && <AddApiKeyRunner workspaceId={workspaceId} forTheTeam={false} />}
        {kind === 'teamApiKey' && <AddApiKeyRunner workspaceId={workspaceId} forTheTeam />}
      </DialogContent>
    </Dialog>
  )
}
