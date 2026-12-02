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
        </CardContent>
      </section>
    </Card>
  )
}
