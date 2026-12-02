import type { components } from '@/api/schema'
import { momentOf } from '@/lib/moments'

type Runner = components['schemas']['RunnerDetails']

export function SignInState({ runner }: { runner: Runner }) {
  if (!runner.signIn?.signedIn) return <>Not signed in yet.</>
  return runner.signIn.endsAt ? <>Signed in until {momentOf(runner.signIn.endsAt)}.</> : <>Signed in.</>
}
