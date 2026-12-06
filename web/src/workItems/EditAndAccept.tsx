import { useState } from 'react'
import { useForm } from 'react-hook-form'
import type { components } from '@/api/schema'
import { Field } from '@/components/Field'
import { Textarea } from '@/components/Textarea'
import { Input } from '@/components/ui/input'
import { problemOf } from '@/lib/problems'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle, DialogTrigger } from '@/components/ui/dialog'
import { editOf, fieldsOf, headingOf, type ProposalFields } from './proposals'
import { useAcceptingAProposal } from './queries'

type Proposal = components['schemas']['ProposalDetails']

type FieldOfAProposal = { name: keyof ProposalFields; label: string; long?: boolean; optional?: boolean }

const fieldsOfADecision: FieldOfAProposal[] = [
  { name: 'title', label: 'Title' },
  { name: 'context', label: 'Context', long: true },
  { name: 'decision', label: 'Decision', long: true },
  { name: 'consideredOptions', label: 'Considered options', long: true },
  { name: 'consequences', label: 'Consequences', long: true },
]

const fieldsOfATerm: FieldOfAProposal[] = [
  { name: 'name', label: 'Name' },
  { name: 'definition', label: 'Definition', long: true },
  { name: 'avoid', label: 'Words to avoid, separated by commas', optional: true },
  { name: 'section', label: 'Section of the glossary' },
]

type Props = { workspaceId: string; proposal: Proposal; label: string; size?: 'sm' | 'default'; onAccepted?: () => void }

export function EditAndAccept({ workspaceId, proposal, label, size = 'default', onAccepted }: Props) {
  const [open, setOpen] = useState(false)
  const accepting = useAcceptingAProposal()
  const form = useForm<ProposalFields>({ defaultValues: fieldsOf(proposal) })
  const heading = headingOf(proposal)
  const accept = form.handleSubmit((fields) =>
    accepting.mutate(
      { params: { path: { workspaceId, proposalId: proposal.id } }, body: editOf(proposal, fields) },
      {
        onSuccess: () => {
          setOpen(false)
          onAccepted?.()
        },
      },
    ),
  )

  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <DialogTrigger aria-label={`${label} ${heading}`} render={<Button variant="outline" size={size} />}>
        {label}
      </DialogTrigger>
      <DialogContent className="max-h-[90svh] overflow-y-auto sm:max-w-2xl">
        <DialogHeader>
          <DialogTitle>Edit and accept</DialogTitle>
          <DialogDescription>{heading}. Accepting it edited accepts it on its own, as you leave it here.</DialogDescription>
        </DialogHeader>
        <form aria-label={`Edit ${heading}`} className="flex flex-col gap-4" onSubmit={(event) => void accept(event)}>
          {(proposal.decision ? fieldsOfADecision : fieldsOfATerm).map((field) => {
            const control = form.register(field.name, { validate: (value) => field.optional || value.trim().length > 0 || `Give it its ${field.label.toLowerCase()}.` })
            return (
              <Field key={field.name} id={`${proposal.id}-${field.name}`} label={field.label} problem={form.formState.errors[field.name]?.message}>
                {field.long ? <Textarea {...control} /> : <Input {...control} />}
              </Field>
            )
          })}
          {accepting.error && (
            <p role="alert" className="text-destructive text-sm">
              {problemOf(accepting.error, 'Sofa couldn’t accept it.')}
            </p>
          )}
          <div>
            <Button type="submit" disabled={accepting.isPending}>
              Accept as edited
            </Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  )
}
