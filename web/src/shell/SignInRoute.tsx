import { getRouteApi } from '@tanstack/react-router'
import { SignInPage } from '@/auth/SignInPage'

const route = getRouteApi('/sign-in')

export function SignInRoute() {
  const { returnUrl, problem } = route.useSearch()
  return <SignInPage returnUrl={returnUrl ?? null} problem={problem ?? null} />
}
