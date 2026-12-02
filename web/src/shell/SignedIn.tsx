import { useQuery } from '@tanstack/react-query'
import { type ReactNode, useEffect } from 'react'
import { signedInUser, startSigningIn } from '@/auth/session'
import { Centered } from '@/components/Centered'
import { LiveUpdates } from '@/live/LiveUpdates'

export function SignedIn({ children }: { children: ReactNode }) {
  const session = useQuery({ queryKey: ['session'], queryFn: signedInUser })
  const signedOut = session.isSuccess && session.data === null

  useEffect(() => {
    if (signedOut) {
      void startSigningIn()
    }
  }, [signedOut])

  if (!session.data) {
    return (
      <Centered>
        <p className="text-muted-foreground text-sm">Signing in…</p>
      </Centered>
    )
  }

  return <LiveUpdates>{children}</LiveUpdates>
}
