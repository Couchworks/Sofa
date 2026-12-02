import type { ReactNode } from 'react'
import { Navigation } from './Navigation'
import { SignedIn } from './SignedIn'

export function Page({ title, children }: { title: string; children: ReactNode }) {
  return (
    <SignedIn>
      <main className="mx-auto flex min-h-svh w-full max-w-3xl flex-col gap-6 p-4">
        <Navigation />
        <h1 className="font-heading text-xl font-medium">{title}</h1>
        {children}
      </main>
    </SignedIn>
  )
}
