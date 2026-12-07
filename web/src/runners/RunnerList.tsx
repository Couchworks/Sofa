import { LoadFailed } from '@/components/LoadFailed'
import { Loading } from '@/components/Loading'
import { EmptyState } from '@/components/EmptyState'
import { useRuns } from '@/workItems/queries'
import { useRunnerBudgets, useRunners } from './queries'
import { RunnerItem } from './RunnerItem'

export function RunnerList({ workspaceId }: { workspaceId: string }) {
  const runners = useRunners(workspaceId)
  const running = useRuns(workspaceId, ['Running'])
  const budgets = useRunnerBudgets(workspaceId)

  if (runners.isPending) return <Loading what="your Runners" />
  if (runners.isError) return <LoadFailed error={runners.error} couldNot="Sofa could not list your Runners." onRetry={runners.refetch} />
  if (runners.data.length === 0) {
    return <EmptyState title="No Runners yet.">Add a Runner to start Runs on.</EmptyState>
  }

  return (
    <ul className="flex flex-col gap-3">
      {runners.data.map((runner) => (
        <li key={runner.id}>
          <RunnerItem
            workspaceId={workspaceId}
            runner={runner}
            running={running.data?.filter(({ run }) => run.runnerId === runner.id).length}
            budget={budgets.data?.find((budget) => budget.runnerId === runner.id)}
          />
        </li>
      ))}
    </ul>
  )
}
