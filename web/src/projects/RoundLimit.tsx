import { type ComponentProps } from 'react'
import { Field } from '@/components/Field'
import { NativeSelect } from '@/components/NativeSelect'

const roundLimits = [0, 1, 2, 3]

export function RoundLimit({ id, label, meaning, ...select }: ComponentProps<typeof NativeSelect> & { id: string; label: string; meaning: string }) {
  return (
    <Field id={id} label={label} className="flex flex-col gap-1" hint={<p className="text-muted-foreground text-sm">{meaning}</p>}>
      <NativeSelect className="sm:w-32" {...select}>
        {roundLimits.map((rounds) => (
          <option key={rounds} value={rounds}>
            {rounds}
          </option>
        ))}
      </NativeSelect>
    </Field>
  )
}
