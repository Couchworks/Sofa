import { expect, test } from 'vitest'
import type { components } from '@/api/schema'
import { signInCommand, signInWarningOf } from './signIns'

type Runner = components['schemas']['RunnerDetails']

const now = Date.parse('2026-12-01T12:00:00Z')
const day = 24 * 60 * 60 * 1000
const signedInUntil = (endsAt: string | null) => ({ signIn: { signedIn: true, endsAt } }) as Runner

test('a subscription Runner is signed in from a terminal by its id', () => {
  expect(signInCommand('r1')).toBe('sofa runner login r1')
})

test('a sign-in ending within three days is warned of, and one ended is said to have ended', () => {
  expect(signInWarningOf(signedInUntil(new Date(now + 4 * day).toISOString()), now)).toBeNull()
  expect(signInWarningOf(signedInUntil(new Date(now + 3 * day).toISOString()), now)).toBe('endsSoon')
  expect(signInWarningOf(signedInUntil(new Date(now).toISOString()), now)).toBe('ended')
  expect(signInWarningOf(signedInUntil(new Date(now - day).toISOString()), now)).toBe('ended')
})

test('a Runner not signed in, or signed in with no end, is not warned of', () => {
  expect(signInWarningOf({ signIn: null } as Runner, now)).toBeNull()
  expect(signInWarningOf({ signIn: { signedIn: false, endsAt: new Date(now).toISOString() } } as Runner, now)).toBeNull()
  expect(signInWarningOf(signedInUntil(null), now)).toBeNull()
})
