import { Link } from '@tanstack/react-router'
import type { components } from '@/api/schema'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Markdown } from './Markdown'
import { onceDone } from './children'

type WorkItem = components['schemas']['WorkItemDetails']

export function PartCard({ root, part }: { root: string; part: NonNullable<WorkItem['part']> }) {
  return (
    <Card size="sm">
      <section aria-label={`Its part of ${root}`}>
        <CardHeader>
          <CardTitle>Its part of {root}</CardTitle>
          <CardDescription>What {root}’s approved plan leaves to this child; its spec and plan are {root}’s.</CardDescription>
        </CardHeader>
        <CardContent className="mt-3 flex flex-col gap-2 text-sm">
          <Markdown>{part.covers}</Markdown>
          {part.acceptanceCriteria.length > 0 && (
            <ul className="list-disc pl-5">
              {part.acceptanceCriteria.map((criterion) => (
                <li key={criterion}>{criterion}</li>
              ))}
            </ul>
          )}
          <p className="text-muted-foreground">
            {part.blockedBy.length === 0
              ? 'Nothing blocks it.'
              : `It starts ${onceDone(part.blockedBy)}.`}
          </p>
          <p className="text-muted-foreground">
            Its work is shown with the rest of {root}’s in{' '}
            <Link to="/work-items/$workItemKey/$tab" params={{ workItemKey: root, tab: 'validation' }} className="text-foreground underline underline-offset-4">
              {root}’s Validation guide
            </Link>
            .
          </p>
        </CardContent>
      </section>
    </Card>
  )
}
