import { cloneElement, type ComponentProps, type ReactElement, type ReactNode } from 'react'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'

type DescribedControl = { id?: string; 'aria-invalid'?: boolean; 'aria-describedby'?: string }

type FieldProps = Omit<ComponentProps<typeof Input>, 'className'> & {
  id: string
  label: string
  problem?: string
  className?: string
  hint?: ReactNode
  children?: ReactElement<DescribedControl>
}

export function Field({ label, problem, id, className = 'grid gap-1.5', hint, children, ...input }: FieldProps) {
  const problemId = problem ? `${id}-problem` : undefined
  const described = { id, 'aria-invalid': problem ? true : undefined, 'aria-describedby': problemId }
  return (
    <div className={className}>
      <Label htmlFor={id}>{label}</Label>
      {children ? cloneElement(children, described) : <Input {...described} {...input} />}
      {hint}
      {problem && (
        <p id={problemId} className="text-destructive text-xs">
          {problem}
        </p>
      )}
    </div>
  )
}
