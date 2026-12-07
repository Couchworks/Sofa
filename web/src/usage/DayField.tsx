import { Field } from '@/components/Field'
import { isADay } from './usageSearch'

export function DayField({ id, label, day, onDayChange }: { id: string; label: string; day: string; onDayChange: (day: string) => void }) {
  return (
    <Field
      id={id}
      label={label}
      className="grid gap-1.5 sm:w-36"
      defaultValue={day}
      placeholder="YYYY-MM-DD"
      inputMode="numeric"
      autoComplete="off"
      onChange={(event) => {
        if (isADay(event.target.value)) onDayChange(event.target.value)
      }}
    />
  )
}
