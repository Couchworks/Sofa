import { cn } from 'cn'
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select'

type Option = { value: string; label: string }

type DropdownProps = {
  id?: string
  options: Option[]
  value: string
  onValueChange: (value: string) => void
  className?: string
  disabled?: boolean
  'aria-invalid'?: boolean
  'aria-describedby'?: string
}

export function Dropdown({ options, value, onValueChange, className, disabled, ...trigger }: DropdownProps) {
  return (
    <Select items={options} value={value} onValueChange={(chosen) => onValueChange(chosen ?? '')} disabled={disabled}>
      <SelectTrigger className={cn('w-full min-w-0', className)} {...trigger}>
        <SelectValue />
      </SelectTrigger>
      <SelectContent>
        {options.map((option) => (
          <SelectItem key={option.value} value={option.value}>
            {option.label}
          </SelectItem>
        ))}
      </SelectContent>
    </Select>
  )
}
