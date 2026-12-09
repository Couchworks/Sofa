import type { ComponentProps } from 'react'
import { Controller, type Control, type FieldPath, type FieldValues } from 'react-hook-form'
import { Dropdown } from '@/components/Dropdown'
import { Field } from '@/components/Field'

type DropdownFieldProps<Form extends FieldValues> = {
  control: Control<Form>
  name: FieldPath<Form>
  id: string
  label: string
  options: ComponentProps<typeof Dropdown>['options']
}

export function DropdownField<Form extends FieldValues>({ control, name, id, label, options }: DropdownFieldProps<Form>) {
  return (
    <Controller
      control={control}
      name={name}
      render={({ field }) => (
        <Field id={id} label={label} className="flex flex-col gap-1">
          <Dropdown options={options} value={field.value} onValueChange={field.onChange} />
        </Field>
      )}
    />
  )
}
