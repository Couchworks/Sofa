import { Dropdown } from '@/components/Dropdown'
import { Field } from '@/components/Field'

const roundLimits = ['0', '1', '2', '3'].map((rounds) => ({ value: rounds, label: rounds }))

export function RoundLimit({
  id,
  label,
  meaning,
  rounds,
  onRoundsChange,
}: {
  id: string
  label: string
  meaning: string
  rounds: number
  onRoundsChange: (rounds: number) => void
}) {
  return (
    <Field id={id} label={label} className="flex flex-col gap-1" hint={<p className="text-muted-foreground text-sm">{meaning}</p>}>
      <Dropdown className="sm:w-32" options={roundLimits} value={String(rounds)} onValueChange={(chosen) => onRoundsChange(Number(chosen))} />
    </Field>
  )
}
