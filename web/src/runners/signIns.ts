import type { components } from '@/api/schema'

type Runner = components['schemas']['RunnerDetails']

const warnBeforeTheSignInEndsMs = 3 * 24 * 60 * 60 * 1000

export function signInCommand(runnerId: string) {
  return `sofa runner login ${runnerId}`
}

export function signInWarningOf(runner: Runner, now: number): 'ended' | 'endsSoon' | null {
  const endsAt = runner.signIn?.signedIn && runner.signIn.endsAt ? new Date(runner.signIn.endsAt).getTime() : null
  if (endsAt === null || endsAt - now > warnBeforeTheSignInEndsMs) return null
  return endsAt <= now ? 'ended' : 'endsSoon'
}
