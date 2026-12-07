import type { components } from '@/api/schema'
import { Badge } from '@/components/ui/badge'
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs'
import { Contribution } from './Contribution'
import { Markdown } from './Markdown'
import { RunActions } from './RunActions'
import { RunFacts } from './RunFacts'
import { RunSpent } from './RunSpent'
import { isUnderWay } from './runs'
import { TranscriptView } from './TranscriptView'
import { runStates } from './words'

type NamedRun = components['schemas']['NamedRun']

export function RunView({ workspaceId, named }: { workspaceId: string; named: NamedRun }) {
  const { run } = named
  const running = isUnderWay(run)
  const contributed = run.state === 'Finished' && Boolean(run.outcome) && !run.question

  return (
    <div className="grid grid-cols-1 gap-6 lg:grid-cols-[1fr_18rem]">
      <div className="flex min-w-0 flex-col gap-4">
        <div className="-mt-4 flex flex-wrap items-center gap-2 text-sm">
          <Badge variant={run.state === 'Finished' ? 'secondary' : running ? 'default' : 'destructive'}>
            {runStates[run.state]}
            {run.outcome ? `: ${run.outcome}` : ''}
          </Badge>
          {run.why && <span className="text-muted-foreground">{run.why}</span>}
        </div>
        <RunActions workspaceId={workspaceId} run={run} />
        <Tabs defaultValue={contributed ? 'contribution' : run.question ? 'question' : 'transcript'}>
          <TabsList>
            {contributed && <TabsTrigger value="contribution">Contribution</TabsTrigger>}
            {run.question && <TabsTrigger value="question">Question</TabsTrigger>}
            <TabsTrigger value="transcript">Transcript</TabsTrigger>
            <TabsTrigger value="brief">Brief</TabsTrigger>
          </TabsList>
          {contributed && (
            <TabsContent value="contribution" className="focus-visible:ring-ring/50 rounded-md pt-4 outline-none focus-visible:ring-3">
              <Contribution workspaceId={workspaceId} runId={run.id} />
            </TabsContent>
          )}
          {run.question && (
            <TabsContent value="question" className="focus-visible:ring-ring/50 rounded-md pt-4 outline-none focus-visible:ring-3">
              <Markdown>{run.question.text}</Markdown>
            </TabsContent>
          )}
          <TabsContent value="transcript" className="focus-visible:ring-ring/50 rounded-md pt-4 outline-none focus-visible:ring-3">
            <TranscriptView workspaceId={workspaceId} runId={run.id} running={running} />
          </TabsContent>
          <TabsContent value="brief" className="focus-visible:ring-ring/50 rounded-md pt-4 outline-none focus-visible:ring-3">
            <Markdown>{run.brief ?? '_No Brief kept._'}</Markdown>
          </TabsContent>
        </Tabs>
      </div>
      <aside>
        <RunFacts named={named} />
        <RunSpent run={run} />
      </aside>
    </div>
  )
}
