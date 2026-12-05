import { useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import type { components } from '@/api/schema'
import { Field } from '@/components/Field'
import { Textarea } from '@/components/Textarea'
import { problemOf } from '@/lib/problems'
import { Button, buttonVariants } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle, DialogTrigger } from '@/components/ui/dialog'
import { useFilingACorrection } from './queries'

type WorkItem = components['schemas']['WorkItemDetails']

type Correcting = { whatToChange: string; failedChecks: string[] }

export function FileACorrection({ workspaceId, projectKey, workItem }: { workspaceId: string; projectKey: string; workItem: WorkItem }) {
  const [open, setOpen] = useState(false)
  const filing = useFilingACorrection()
  const form = useForm<Correcting>({ defaultValues: { whatToChange: '', failedChecks: [] } })
  const whatToChange = useWatch({ control: form.control, name: 'whatToChange' })
  const checks = workItem.guide?.checks ?? []
  const file = form.handleSubmit((values) =>
    filing.mutate(
      {
        params: { path: { workspaceId, key: projectKey, workItemKey: workItem.key } },
        body: { whatToChange: values.whatToChange.trim(), failedChecks: values.failedChecks.map(Number) },
      },
      { onSuccess: () => setOpen(false) },
    ),
  )

  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <DialogTrigger className={buttonVariants({ variant: 'outline' })}>File a Correction…</DialogTrigger>
      <DialogContent className="max-h-[90svh] overflow-y-auto sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>File a Correction of {workItem.key}</DialogTitle>
          <DialogDescription>
            Sofa files it as a new issue in its Request’s Repository, delegated by you and Blocked by {workItem.key}, so it builds on this work rather than
            redoing it.
          </DialogDescription>
        </DialogHeader>
        <form className="flex flex-col gap-4" onSubmit={(event) => void file(event)}>
          <Field id={`correction-${workItem.key}`} label="What should change?" className="grid gap-1.5">
            <Textarea autoFocus {...form.register('whatToChange')} />
          </Field>
          {checks.length > 0 && (
            <fieldset className="flex flex-col gap-2">
              <legend className="mb-1 text-sm font-medium">Which checks of its guide failed?</legend>
              {checks.map((check, at) => (
                <label key={check.criterion} className="flex items-start gap-2 text-sm">
                  <input type="checkbox" className="mt-0.5" value={String(at + 1)} {...form.register('failedChecks')} />
                  {check.criterion}
                </label>
              ))}
            </fieldset>
          )}
          {filing.error && (
            <p role="alert" className="text-destructive text-sm">
              {problemOf(filing.error, 'Sofa couldn’t file the Correction.')}
            </p>
          )}
          <div>
            <Button type="submit" disabled={filing.isPending || whatToChange.trim().length === 0}>
              File the Correction
            </Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  )
}
