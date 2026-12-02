import type { components } from '@/api/schema'
import { Badge } from '@/components/ui/badge'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Markdown } from './Markdown'
import { momentOf } from '@/lib/moments'

type WorkItem = components['schemas']['WorkItemDetails']

export function QuestionsCard({ workItem, nameOf }: { workItem: WorkItem; nameOf: (userId: string | null | undefined) => string }) {
  if (workItem.questions.length === 0) return null
  return (
    <Card>
      <CardHeader>
        <CardTitle>Questions</CardTitle>
        <CardDescription>What its Runs asked, and the answers they got.</CardDescription>
      </CardHeader>
      <CardContent>
        <ul aria-label="Questions" className="flex flex-col gap-3">
          {workItem.questions.map((question) => (
            <li key={question.id} className="flex flex-col gap-1 text-sm">
              <span className="text-muted-foreground text-xs">
                {question.phase} asked on {momentOf(question.askedAt)}
              </span>
              <Markdown>{question.text}</Markdown>
              {question.answer ? (
                <div className="border-l-2 pl-3">
                  <Markdown>{question.answer}</Markdown>
                  <span className="text-muted-foreground block text-xs">
                    answered by {nameOf(question.answeredByUserId)}
                    {question.answeredAt && ` on ${momentOf(question.answeredAt)}`}
                  </span>
                </div>
              ) : (
                <Badge variant="destructive">Not answered yet</Badge>
              )}
            </li>
          ))}
        </ul>
      </CardContent>
    </Card>
  )
}
