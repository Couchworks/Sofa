import { LoadFailed } from '@/components/LoadFailed'
import { Loading } from '@/components/Loading'
import { EmptyState } from '@/components/EmptyState'
import { Link } from '@tanstack/react-router'
import { Badge } from '@/components/ui/badge'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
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
        {workItems.isPending && <Loading what="the Work Items" />}
        {workItems.isError && <LoadFailed error={workItems.error} couldNot="Sofa could not list the Work Items." onRetry={workItems.refetch} />}
        {workItems.data?.length === 0 && <EmptyState title="No Work Items yet.">Label an issue for Sofa to bring a Request in.</EmptyState>}
        {workItems.data && workItems.data.length > 0 && (
          <ul aria-label="Work Items" className="flex flex-col divide-y">
            {workItems.data.map((workItem) => (
              <li key={workItem.key} className="grid gap-1 py-2 text-sm sm:grid-cols-[6rem_1fr_auto] sm:gap-4">
                <Link className="font-mono underline-offset-4 hover:underline" to="/work-items/$workItemKey" params={{ workItemKey: workItem.key }}>
                  {workItem.key}
                </Link>
                <span className="flex flex-col gap-1">
                  <Link className="underline-offset-4 hover:underline" to="/work-items/$workItemKey" params={{ workItemKey: workItem.key }}>
                    {workItem.title}
                  </Link>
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
