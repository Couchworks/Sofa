import { useState } from 'react'
import type { components } from '@/api/schema'
import { Alert, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { signInWarningOf } from './signIns'

type Runner = components['schemas']['RunnerDetails']

export function SignInWarning({ runner }: { runner: Runner }) {
  const [now] = useState(() => Date.now())
  const warning = signInWarningOf(runner, now)
  if (!warning) return null
  return (
    <Alert variant="destructive">
      <AlertTitle>{warning === 'ended' ? 'Its sign-in has ended' : 'Its sign-in ends soon'}</AlertTitle>
      <AlertDescription>Its Runs are refused once it ends. Sign it in again from a terminal on Sofa&apos;s box.</AlertDescription>
    </Alert>
  )
}
