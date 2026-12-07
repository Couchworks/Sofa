import { costOf, tokenCountOf, tokensOf } from '@/lib/figures'
import { useWorkItemFigures } from './queries'

const runsOf = (count: number) => `${String(count)} Run${count === 1 ? '' : 's'}`

export function WorkItemSpent({
  workspaceId,
  projectKey,
  workItemKey,
  hasChildren,
}: {
  workspaceId: string
  projectKey: string
  workItemKey: string
  hasChildren: boolean
}) {
  const figures = useWorkItemFigures(workspaceId, projectKey, workItemKey)
  if (!figures.data) return null

  const runs = Number(figures.data.runs)
  const withoutFigures = Number(figures.data.runsWithoutFigures)
  const { total } = figures.data
  if (runs === 0) return null

  const childrens = hasChildren ? ', its children’s included' : ''
  if (!total) return <span>{`${runsOf(runs)}${childrens}, with no figures`}</span>

  return (
    <span>
      {`spent ${costOf(total)} and ${tokenCountOf(tokensOf(total))} tokens over ${runsOf(runs)}${childrens}`}
      {withoutFigures > 0 ? `, ${String(withoutFigures)} with no figures` : ''}
    </span>
  )
}
