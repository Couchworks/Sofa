import { LoadFailed } from '@/components/LoadFailed'
import { Loading } from '@/components/Loading'
import { Page } from '@/shell/Page'
import { useWorkspace } from '@/shell/queries'
import { useRun } from './queries'
import { RunView } from './RunView'

export function RunPage({ runId }: { runId: string }) {
  const { workspace } = useWorkspace()
  const named = useRun(workspace?.id ?? '', runId)
  const workItemKey = named.data?.workItemKey
  const title = named.data ? `${named.data.agentName ?? 'A'} Run in ${named.data.run.phase}` : 'Run'

  return (
    <Page
      title={title}
      crumbs={[
        { label: 'Runs', link: { to: '/runs' } },
        ...(workItemKey ? [{ label: workItemKey, link: { to: '/work-items/$workItemKey' as const, params: { workItemKey } } }] : []),
      ]}
    >
      {named.isPending && <Loading what="the Run" lines={6} />}
      {named.isError && <LoadFailed error={named.error} couldNot="Sofa could not read that Run." onRetry={named.refetch} />}
      {workspace && named.data && <RunView workspaceId={workspace.id} named={named.data} />}
    </Page>
  )
}
