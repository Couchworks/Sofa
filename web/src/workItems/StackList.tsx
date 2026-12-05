import { Link } from '@tanstack/react-router'
import type { components } from '@/api/schema'
import { standingInTheStack } from './stack'

type StackedRequest = components['schemas']['StackedRequest']

export function StackList({ label, requests }: { label: string; requests: StackedRequest[] }) {
  return (
    <section aria-label={label} className="flex flex-col gap-1">
      <h2 className="text-sm font-medium">{label}</h2>
      <ol className="divide-y text-sm">
        {requests.map((request) => (
          <li key={request.key} className="flex flex-wrap items-baseline gap-x-3 gap-y-1 py-1.5">
            <Link className="font-mono underline-offset-4 hover:underline" to="/work-items/$workItemKey" params={{ workItemKey: request.key }}>
              {request.key}
            </Link>
            <span className="min-w-0 flex-1">{request.title}</span>
            <span className="text-muted-foreground">{standingInTheStack(request)}</span>
          </li>
        ))}
      </ol>
    </section>
  )
}
