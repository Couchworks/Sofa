import { useRouter } from '@tanstack/react-router'
import { useEffect, useState } from 'react'
import { finishSigningIn } from '@/auth/session'
import { Centered } from '@/components/Centered'
import { Button } from '@/components/ui/button'
import { homePath } from '@/lib/paths'

export function SignedInPage() {
  const { history } = useRouter()
  const [failure, setFailure] = useState<string>()

  useEffect(() => {
    finishSigningIn().then(
      (page) => history.replace(page),
      (error: unknown) => setFailure(error instanceof Error ? error.message : String(error)),
    )
  }, [history])

  return (
    <Centered>
      {failure ? (
        <>
          <p role="alert" className="text-destructive text-sm">
            Signing in didn&apos;t finish: {failure}
          </p>
          <Button variant="outline" onClick={() => history.replace(homePath)}>
            Try again
          </Button>
        </>
      ) : (
        <p className="text-muted-foreground text-sm">Signing in…</p>
      )}
    </Centered>
  )
}
