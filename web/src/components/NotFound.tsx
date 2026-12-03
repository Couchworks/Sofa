import { Link } from '@tanstack/react-router'

export function NotFound({ problem }: { problem: string }) {
  return (
    <div className="flex flex-col items-start gap-2 text-sm">
      <p>{problem}</p>
      <Link to="/" className="underline underline-offset-4">
        Go to Home
      </Link>
    </div>
  )
}
