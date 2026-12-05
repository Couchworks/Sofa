import { useState } from 'react'
import type { components } from '@/api/schema'
import { Button, buttonVariants } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle, DialogTrigger } from '@/components/ui/dialog'
import { StackList } from './StackList'

type WorkItem = components['schemas']['WorkItemDetails']
type StackedRequest = components['schemas']['StackedRequest']

export function AcceptTheStack({
  workItem,
  below,
  accepting,
  onAccept,
}: {
  workItem: WorkItem
  below: StackedRequest[]
  accepting: boolean
  onAccept: () => void
}) {
  const [open, setOpen] = useState(false)
  const keys = [workItem.key, ...below.map((request) => request.key)]
  const together = `${keys.slice(0, -1).join(', ')} and ${keys[keys.length - 1]}`

  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <DialogTrigger className={buttonVariants()}>Accept…</DialogTrigger>
      <DialogContent className="max-h-[90svh] overflow-y-auto sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>Accept {workItem.key} and its Stack</DialogTitle>
          <DialogDescription>
            {workItem.key} holds the work of the Requests below it, so accepting it accepts {below.length === 1 ? 'this one' : 'these'} too, by the same Accept.
            Sofa merges {workItem.key}’s pull request alone, which brings them all into the main branch in one merge, and closes theirs naming it. Withdrawing
            the Accept withdraws it from all of them.
          </DialogDescription>
        </DialogHeader>
        <StackList label="Accepted with it" requests={below} />
        <div>
          <Button
            disabled={accepting}
            onClick={() => {
              onAccept()
              setOpen(false)
            }}
          >
            Accept {together}
          </Button>
        </div>
      </DialogContent>
    </Dialog>
  )
}
