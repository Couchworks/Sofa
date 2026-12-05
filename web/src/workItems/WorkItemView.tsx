import { LoadFailed } from '@/components/LoadFailed'
import { Loading } from '@/components/Loading'
import { NotFound } from '@/components/NotFound'
import { useUserNames } from '@/team/queries'
import { ChildrenCard } from './ChildrenCard'
import { FindingsCard } from './FindingsCard'
import { PhaseDocument } from './PhaseDocument'
import { PullRequestCard } from './PullRequestCard'
import { QuestionsCard } from './QuestionsCard'
import { useWorkItem } from './queries'
import type { Section } from './sections'
import { SectionTabs } from './SectionTabs'
import { ValidationSection } from './ValidationSection'
import { WaitBanner } from './WaitBanner'
import { WorkItemHeader } from './WorkItemHeader'
import { WorkItemOverview } from './WorkItemOverview'

export function WorkItemView({
  workspaceId,
  projectKey,
  workItemKey,
  section,
}: {
  workspaceId: string
  projectKey: string
  workItemKey: string
  section: Section | undefined
}) {
  const workItem = useWorkItem(workspaceId, projectKey, workItemKey)
  const nameOf = useUserNames(workspaceId)

  if (workItem.isPending) return <Loading what="the Work Item" lines={8} />
  if (workItem.isError) return <LoadFailed error={workItem.error} couldNot="Sofa could not read that Work Item." onRetry={workItem.refetch} />
  if (!section) return <NotFound problem={`${workItemKey} has no such section.`} />

  const item = workItem.data
  return (
    <>
      <WorkItemHeader workspaceId={workspaceId} projectKey={projectKey} item={item} nameOf={nameOf} />
      <WaitBanner workspaceId={workspaceId} projectKey={projectKey} item={item} />
      <SectionTabs item={item} current={section} />
      {section === 'overview' && <WorkItemOverview workspaceId={workspaceId} projectKey={projectKey} item={item} nameOf={nameOf} />}
      {section === 'spec' && <PhaseDocument workspaceId={workspaceId} item={item} phase="Spec" />}
      {section === 'plan' && <PhaseDocument workspaceId={workspaceId} item={item} phase="Plan" />}
      {section === 'validation' && <ValidationSection workspaceId={workspaceId} projectKey={projectKey} item={item} nameOf={nameOf} />}
      {section === 'children' && item.children && <ChildrenCard items={item.children} integrationBranch={item.integrationBranch} />}
      {section === 'findings' && <FindingsCard workItem={item} nameOf={nameOf} />}
      {section === 'questions' && <QuestionsCard workItem={item} nameOf={nameOf} />}
      {section === 'pull-request' && <PullRequestCard workItem={item} />}
    </>
  )
}
