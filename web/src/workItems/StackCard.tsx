import type { components } from '@/api/schema'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { StackList } from './StackList'

type WorkItem = components['schemas']['WorkItemDetails']

export function StackCard({ workItem }: { workItem: WorkItem }) {
  const stack = workItem.stack
  if (!stack || (stack.below.length === 0 && stack.above.length === 0)) return null

  return (
    <Card size="sm">
      <CardHeader>
        <CardTitle>Stack</CardTitle>
        <CardDescription>
          Accepting {workItem.key} accepts every Request below it not yet accepted, and Sofa merges its pull request alone, bringing them in with it. Accepting
          one below it merges that one alone, and those above keep waiting.
        </CardDescription>
      </CardHeader>
      <CardContent className="mt-3 flex flex-col gap-4">
        {stack.below.length > 0 && <StackList label="Below it" requests={stack.below} />}
        {stack.above.length > 0 && <StackList label="Above it" requests={stack.above} />}
      </CardContent>
    </Card>
  )
}
