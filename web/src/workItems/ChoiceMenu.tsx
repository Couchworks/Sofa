import { ChevronDown } from 'lucide-react'
import { buttonVariants } from '@/components/ui/button'
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuGroup,
  DropdownMenuLabel,
  DropdownMenuRadioGroup,
  DropdownMenuRadioItem,
  DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu'

type Props = {
  named: string
  whatItChanges: string
  explanation: string
  value: string
  choices: [string, string][]
  disabled: boolean
  onChoose: (value: string) => void
}

export function ChoiceMenu({ named, whatItChanges, explanation, value, choices, disabled, onChoose }: Props) {
  return (
    <DropdownMenu>
      <DropdownMenuTrigger className={buttonVariants({ variant: 'outline', size: 'xs' })} disabled={disabled}>
        {named}
        <span className="sr-only">: {whatItChanges}</span>
        <ChevronDown aria-hidden />
      </DropdownMenuTrigger>
      <DropdownMenuContent align="start" className="min-w-72">
        <DropdownMenuGroup>
          <DropdownMenuLabel>{explanation}</DropdownMenuLabel>
          <DropdownMenuRadioGroup value={value} onValueChange={onChoose}>
            {choices.map(([choice, label]) => (
              <DropdownMenuRadioItem key={choice} value={choice}>
                {label}
              </DropdownMenuRadioItem>
            ))}
          </DropdownMenuRadioGroup>
        </DropdownMenuGroup>
      </DropdownMenuContent>
    </DropdownMenu>
  )
}
