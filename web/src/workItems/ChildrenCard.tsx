import type { components } from '@/api/schema'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { waitOf } from './children'
import { isWaitingOnAUser } from './words'
import { workItemPath } from '@/lib/paths'

type ChildOfAWorkItem = components['schemas']['ChildOfAWorkItem']

export function ChildrenCard({ projectKey, items, integrationBranch }: { projectKey: string; items: ChildOfAWorkItem[]; integrationBranch?: string | null }) {
  return (
    <Card>
      <CardHeader>
        <CardTitle>Children</CardTitle>
        <CardDescription>
          The child Work Items its approved plan split it into, each built and reviewed on its own
          {integrationBranch ? (
            <>
              {' '}
              and merged by Sofa into its Integration branch, <code className="font-mono">{integrationBranch}</code>
            </>
          ) : null}
          .
        </CardDescription>
      </CardHeader>
      <CardContent>
        <table aria-label="Children" className="w-full text-left text-sm">
          <thead className="text-muted-foreground text-xs">
            <tr>
              <th className="py-1 font-medium">Key</th>
              <th className="py-1 font-medium">Title</th>
              <th className="py-1 font-medium">Phase</th>
              <th className="py-1 font-medium">What it waits for</th>
              <th className="py-1 font-medium">Pull request</th>
            </tr>
          </thead>
          <tbody className="divide-y">
            {items.map((child) => (
              <tr key={child.id}>
                <td className="py-2 pr-2 font-mono">
                  <a className="underline-offset-4 hover:underline" href={workItemPath(projectKey, child.key)}>
                    {child.key}
                  </a>
                </td>
                <td className="py-2 pr-2">{child.title}</td>
                <td className="py-2 pr-2">{child.phase ?? '—'}</td>
                <td className={`py-2 pr-2 ${isWaitingOnAUser(child.state) ? 'text-destructive' : ''}`}>{waitOf(child)}</td>
                <td className="py-2">
                  {child.pullRequest ? (
                    <a className="underline-offset-4 hover:underline" href={child.pullRequest.url}>
                      {child.pullRequest.repository}#{String(child.pullRequest.number)}
                    </a>
                  ) : (
                    '—'
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </CardContent>
    </Card>
  )
}
