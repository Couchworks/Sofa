import { SignedIn } from './SignedIn'
import { Home } from './Home'

export function HomePage() {
  return (
    <SignedIn>
      <Home />
    </SignedIn>
  )
}
