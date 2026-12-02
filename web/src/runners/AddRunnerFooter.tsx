import type { ReactNode } from 'react'
import { Button } from '@/components/ui/button'
import { CardFooter } from '@/components/ui/card'

export function AddRunnerFooter({ adding, children }: { adding: boolean; children: ReactNode }) {
  return (
    <CardFooter className="mt-4">
      <Button type="submit" disabled={adding}>
        {children}
      </Button>
    </CardFooter>
  )
}
