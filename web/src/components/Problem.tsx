import { problemOf } from '@/lib/problems'

export function Problem({ error, fallback }: { error: unknown; fallback: string }) {
  return (
    <p role="alert" className="text-destructive text-sm">
      {problemOf(error, fallback)}
    </p>
  )
}
