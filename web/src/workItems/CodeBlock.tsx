import type { ComponentProps } from 'react'

export function CodeBlock({ children, className }: ComponentProps<'pre'>) {
  return (
    <pre tabIndex={0} className={className}>
      {children}
    </pre>
  )
}
