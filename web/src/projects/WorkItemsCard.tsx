import { problemOf } from '@/lib/problems'
import { Badge } from '@/components/ui/badge'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { workItemPath } from '@/lib/paths'
import { useWorkItems } from '@/workItems/queries'
import { isWaitingOnAUser, workItemStates } from '@/workItems/words'

export function WorkItemsCard({ workspaceId, projectKey }: { workspaceId: string; projectKey: string }) {
  const workItems = useWorkItems(workspaceId, projectKey)

  return (
    <Card>
      <CardHeader>
        <CardTitle>Work Items</CardTitle>
        <CardDescription>Each Request labelled for Sofa becomes one, newest first.</CardDescription>
      </CardHeader>
      <CardContent>
        {workItems.isPending && <Badge variant="secondary">Loading…</Badge>}
        {workItems.isError && (
          <p role="alert" className="text-destructive text-sm">
            {problemOf(workItems.error, 'Sofa could not list the Work Items.')}
          </p>
        )}
        {workItems.data?.length === 0 && (
          <p className="text-muted-foreground text-sm">None yet: label an issue to bring a Request in.</p>
        )}
        {workItems.data && workItems.data.length > 0 && (
          <ul aria-label="Work Items" className="flex flex-col divide-y">
            {workItems.data.map((workItem) => (
              <li key={workItem.key} className="grid gap-1 py-2 text-sm sm:grid-cols-[6rem_1fr_auto] sm:gap-4">
                <a className="font-mono underline-offset-4 hover:underline" href={workItemPath(projectKey, workItem.key)}>
                  {workItem.key}
                </a>
                <span className="flex flex-col gap-1">
                  <a className="underline-offset-4 hover:underline" href={workItemPath(projectKey, workItem.key)}>
                    {workItem.title}
                  </a>
                  <span className="flex flex-wrap items-center gap-1">
                    <Badge variant={isWaitingOnAUser(workItem.state) ? 'destructive' : workItem.state === 'Done' ? 'secondary' : 'outline'}>
                      {workItemStates[workItem.state]}
                    </Badge>
                    {workItem.phase && workItem.state !== 'Done' && <Badge variant="outline">{workItem.phase}</Badge>}
                    {workItem.track && <Badge variant="outline">{workItem.track} Track</Badge>}
                    {workItem.rootKey && <Badge variant="outline">child of {workItem.rootKey}</Badge>}
                  </span>
                </span>
                <span className="text-muted-foreground flex flex-col sm:items-end">
                  <a className="underline-offset-4 hover:underline" href={workItem.request.url}>
                    {workItem.request.repository}#{String(workItem.request.number)}
                  </a>
                  {workItem.delegatedBy ? <span>delegated by {workItem.delegatedBy.name}</span> : <span>no delegating User yet</span>}
                </span>
              </li>
            ))}
          </ul>
        )}
      </CardContent>
    </Card>
  )
}
