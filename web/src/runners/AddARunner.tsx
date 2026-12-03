import { Plus } from 'lucide-react'
import { useState } from 'react'
import { NativeSelect } from '@/components/NativeSelect'
import { buttonVariants } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle, DialogTrigger } from '@/components/ui/dialog'
import { Label } from '@/components/ui/label'
import { AddApiKeyRunner } from './AddApiKeyRunner'
import { AddSubscriptionRunner } from './AddSubscriptionRunner'

type Kind = 'subscription' | 'apiKey' | 'teamApiKey'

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
        <Label className="flex flex-col items-start gap-1.5">
          Which kind
          <NativeSelect value={kind} onChange={(event) => setKind(event.target.value as Kind)}>
            <option value="subscription">Your Claude subscription</option>
            <option value="apiKey">Your Anthropic API key</option>
            {isAdmin && <option value="teamApiKey">The Team's Anthropic API key</option>}
          </NativeSelect>
        </Label>
        {kind === 'subscription' && <AddSubscriptionRunner workspaceId={workspaceId} />}
        {kind === 'apiKey' && <AddApiKeyRunner workspaceId={workspaceId} forTheTeam={false} />}
        {kind === 'teamApiKey' && <AddApiKeyRunner workspaceId={workspaceId} forTheTeam />}
      </DialogContent>
    </Dialog>
  )
}
