import type { ComponentProps } from 'react'
import { Field } from '@/components/Field'
import { Textarea } from '@/components/Textarea'

export function InstructionsField({ id, ...textarea }: { id: string } & ComponentProps<typeof Textarea>) {
  return (
    <Field id={id} label="Instructions" className="flex flex-col gap-1">
      <Textarea {...textarea} />
    </Field>
  )
}
