import { useState } from 'react'
import { CircleCheck, CircleDot, FileText, GitPullRequest, MessageCircleQuestion, SearchCheck, Split } from 'lucide-react'
import { Badge } from '@/components/ui/badge'
import { moment, workItem } from '../data'
import { set, useParams } from '../nav'
import { Facts, Link, Section, Tabs } from '../bits'
import { Shell } from '../Shell'
import {
  Children, Document, Findings, Header, PhaseRow, PlanChildren, PullRequest, Questions, RunRow, WaitActions, documentOf, nameOf, phasesOf,
} from './workItemParts'

export const workItemVariants = { A: 'Tabs', B: 'One page, section rail', C: 'Activity timeline' }

export function WorkItemScreen() {
  const params = useParams()
  const key = params.get('key') ?? 'WEB-11'
  const item = workItem(key)
  const variant = params.get('variant') ?? 'A'
  const projectKey = key.split('-')[0]
  const crumbs = [
    { label: 'Projects', to: { screen: 'projects' } },
    { label: projectKey, to: { screen: 'work-items', project: projectKey } },
    ...(item?.root ? [{ label: item.root.key, to: { screen: 'work-item', key: item.root.key } }] : []),
    { label: key },
  ]
  return (
    <Shell section="work-items" crumbs={crumbs}>
      {variant === 'A' && <TabsVariant item={item} />}
      {variant === 'B' && <RailVariant item={item} />}
      {variant === 'C' && <TimelineVariant item={item} />}
    </Shell>
  )
}

function TabsVariant({ item }: { item: any }) {
  const params = useParams()
  const spec = documentOf(item, 'Spec')
  const plan = documentOf(item, 'Plan')
  const tabs = [
    { key: 'overview', label: 'Overview' },
    ...(spec ? [{ key: 'spec', label: 'Spec' }] : []),
    ...(plan ? [{ key: 'plan', label: 'Plan' }] : []),
    ...(item.children.length ? [{ key: 'children', label: 'Children', count: item.children.length }] : []),
    ...(item.findings.length ? [{ key: 'findings', label: 'Findings', count: item.findings.length }] : []),
    ...(item.questions.length ? [{ key: 'questions', label: 'Questions', count: item.questions.length }] : []),
    ...(item.pullRequest ? [{ key: 'pull-request', label: 'Pull request' }] : []),
  ]
  const tab = params.get('tab') ?? 'overview'
  return (
    <>
      <Header item={item} />
      <Tabs tabs={tabs} current={tab} onChange={(next) => set({ tab: next })} />
      {tab === 'overview' && (
        <div className="grid grid-cols-1 gap-6 lg:grid-cols-[1fr_18rem]">
          <Section title="Flow" description="Each Phase, how it ended and its Runs. Open one to see its Runs.">
            <div className="flex flex-col">
              {phasesOf(item).map((phase) => (
                <PhaseRow key={phase.name} phase={phase} open={phase.current} />
              ))}
            </div>
          </Section>
          <aside className="flex flex-col gap-4">
            {item.part && (
              <Section title={`Part ${item.part.place} of ${item.root.key}`}>
                <p className="text-muted-foreground line-clamp-6 text-sm">{item.part.covers}</p>
              </Section>
            )}
            <Section title="Details">
              <Facts
                items={[
                  ['Opened', moment(item.openedAt)],
                  ['Done', moment(item.doneAt) || '—'],
                  ['Track', `${item.track ?? '—'}${item.trackChosenByAUser ? ', chosen by a User' : ''}`],
                  ['Branch', item.integrationBranch ?? `sofa/${item.key}`],
                ]}
              />
            </Section>
          </aside>
        </div>
      )}
      {tab === 'spec' && <Document markdown={spec?.markdown} />}
      {tab === 'plan' && (
        <div className="grid grid-cols-1 gap-6 lg:grid-cols-[1fr_20rem]">
          <Document markdown={plan?.markdown} />
          {plan?.end.children?.length > 0 && (
            <aside>
              <Section title="Splits into">
                <PlanChildren children={plan!.end.children} />
              </Section>
            </aside>
          )}
        </div>
      )}
      {tab === 'children' && <Children item={item} />}
      {tab === 'findings' && <Findings item={item} />}
      {tab === 'questions' && <Questions item={item} />}
      {tab === 'pull-request' && <PullRequest item={item} />}
    </>
  )
}

function RailVariant({ item }: { item: any }) {
  const spec = documentOf(item, 'Spec')
  const plan = documentOf(item, 'Plan')
  const sections = [
    ['flow', 'Flow'],
    ...(plan ? [['plan', 'Plan']] : []),
    ...(spec ? [['spec', 'Spec']] : []),
    ...(item.children.length ? [['children', `Children · ${item.children.length}`]] : []),
    ...(item.findings.length ? [['findings', `Findings · ${item.findings.length}`]] : []),
    ...(item.questions.length ? [['questions', `Questions · ${item.questions.length}`]] : []),
    ...(item.pullRequest ? [['pull-request', 'Pull request']] : []),
  ]
  return (
    <div className="grid grid-cols-1 gap-8 lg:grid-cols-[11rem_1fr]">
      <nav aria-label="On this page" className="hidden lg:block">
        <ul className="sticky top-20 flex flex-col gap-1 border-l text-sm">
          {sections.map(([id, label]) => (
            <li key={id}>
              <a href={`#${id}`} className="text-muted-foreground hover:text-foreground -ml-px block border-l-2 border-transparent py-1 pl-3 hover:border-foreground">
                {label}
              </a>
            </li>
          ))}
        </ul>
      </nav>
      <div className="flex min-w-0 flex-col gap-10">
        <Header item={item} />
        <div id="flow" className="flex flex-col gap-3">
          <h2 className="font-heading font-medium">Flow</h2>
          <ol className="flex flex-wrap gap-2">
            {phasesOf(item).map((phase) => (
              <li key={phase.name} className={`flex items-center gap-1.5 rounded-full border px-3 py-1 text-sm ${phase.current ? 'border-destructive text-destructive' : phase.skipped ? 'text-muted-foreground border-dashed' : ''}`}>
                {phase.skipped ? <CircleDot className="size-3.5" /> : <CircleCheck className="size-3.5" />}
                {phase.name}
              </li>
            ))}
          </ol>
          <div className="flex flex-col">
            {phasesOf(item).filter((p) => !p.skipped).map((phase) => (
              <PhaseRow key={phase.name} phase={phase} />
            ))}
          </div>
        </div>
        {plan && (
          <div id="plan" className="flex flex-col gap-3">
            <h2 className="font-heading font-medium">Plan</h2>
            <Document markdown={plan.markdown} collapsed />
            {plan.end.children?.length > 0 && <PlanChildren children={plan.end.children} />}
          </div>
        )}
        {spec && (
          <div id="spec" className="flex flex-col gap-3">
            <h2 className="font-heading font-medium">Spec</h2>
            <Document markdown={spec.markdown} collapsed />
          </div>
        )}
        {item.children.length > 0 && (
          <div id="children" className="flex flex-col gap-3">
            <h2 className="font-heading font-medium">Children</h2>
            <Children item={item} />
          </div>
        )}
        {item.findings.length > 0 && (
          <div id="findings" className="flex flex-col gap-3">
            <h2 className="font-heading font-medium">Findings</h2>
            <Findings item={item} />
          </div>
        )}
        {item.questions.length > 0 && (
          <div id="questions" className="flex flex-col gap-3">
            <h2 className="font-heading font-medium">Questions</h2>
            <Questions item={item} />
          </div>
        )}
        {item.pullRequest && (
          <div id="pull-request" className="flex flex-col gap-3">
            <h2 className="font-heading font-medium">Pull request</h2>
            <PullRequest item={item} />
          </div>
        )}
      </div>
    </div>
  )
}

type Happening = { at: string; icon: any; title: React.ReactNode; body?: React.ReactNode }

function happeningsOf(item: any): Happening[] {
  const happenings: Happening[] = []
  for (const phase of phasesOf(item)) {
    if (phase.runs.length) {
      happenings.push({
        at: phase.runs[0].startedAt,
        icon: CircleDot,
        title: <>{phase.name} started · {phase.runs.length} Runs</>,
        body: (
          <div className="flex flex-col">
            {phase.runs.map((run: any) => (
              <RunRow key={run.runId} run={run} />
            ))}
          </div>
        ),
      })
    }
    for (const end of phase.ends) {
      const document = phase.name === 'Spec' || phase.name === 'Plan' ? documentOf(item, phase.name) : null
      happenings.push({
        at: end.endedAt,
        icon: phase.name === 'Plan' && end.children?.length ? Split : FileText,
        title: (
          <>
            {phase.name} ended <span className="font-mono">{end.outcome}</span>
            {end.ranOutOfRounds && <Badge variant="destructive" className="ml-2">ran out of rounds</Badge>}
          </>
        ),
        body: document?.end === end ? <Document markdown={document.markdown} collapsed /> : undefined,
      })
      if (end.decidedAt)
        happenings.push({ at: end.decidedAt, icon: CircleCheck, title: <>{nameOf(end.decidedByUserId)} approved the {phase.name}</> })
    }
  }
  for (const question of item.questions) {
    happenings.push({ at: question.askedAt, icon: MessageCircleQuestion, title: <>A {question.phase} Run asked a Question</>, body: <p className="text-muted-foreground line-clamp-3 text-sm">{question.text}</p> })
    if (question.answeredAt) happenings.push({ at: question.answeredAt, icon: MessageCircleQuestion, title: <>{nameOf(question.answeredByUserId)} answered</>, body: <p className="text-muted-foreground line-clamp-3 text-sm">{question.answer}</p> })
  }
  for (const finding of item.findings)
    happenings.push({ at: finding.raisedAt, icon: SearchCheck, title: <>{finding.reviewerName} raised #{finding.number}: {finding.title}</>, body: <p className="text-muted-foreground text-sm">{finding.settledAs}: {finding.reason?.slice(0, 200)}…</p> })
  if (item.pullRequest && item.doneAt) happenings.push({ at: item.doneAt, icon: GitPullRequest, title: <>Pull request #{item.pullRequest.number} merged; done</> })
  return happenings.sort((a, b) => Date.parse(b.at) - Date.parse(a.at))
}

function TimelineVariant({ item }: { item: any }) {
  const [all, setAll] = useState(false)
  const happenings = happeningsOf(item)
  const shown = all ? happenings : happenings.slice(0, 8)
  return (
    <div className="grid grid-cols-1 gap-8 lg:grid-cols-[1fr_20rem]">
      <div className="flex min-w-0 flex-col gap-6">
        <Header item={item} />
        <ol className="relative flex flex-col gap-5 border-l pl-6">
          {shown.map((happening, index) => (
            <li key={index} className="relative flex flex-col gap-2">
              <happening.icon className="bg-background text-muted-foreground absolute top-0.5 -left-[2.05rem] size-4" />
              <p className="text-sm">
                <span className="font-medium">{happening.title}</span>
                <span className="text-muted-foreground"> · {moment(happening.at)}</span>
              </p>
              {happening.body}
            </li>
          ))}
        </ol>
        {!all && happenings.length > 8 && (
          <button className="self-start text-sm underline underline-offset-4" onClick={() => setAll(true)}>
            Show {happenings.length - 8} earlier
          </button>
        )}
      </div>
      <aside className="flex flex-col gap-6 lg:sticky lg:top-20 lg:self-start">
        <Section title="Where it is">
          <ol className="flex flex-col gap-1 text-sm">
            {phasesOf(item).map((phase) => (
              <li key={phase.name} className={`flex items-center gap-2 ${phase.skipped ? 'text-muted-foreground' : ''}`}>
                <span className={`size-2 rounded-full ${phase.current ? 'bg-destructive' : phase.ends.length ? 'bg-emerald-500' : 'bg-muted-foreground/30'}`} />
                {phase.name}
                {phase.skipped && <span className="text-xs">skipped</span>}
              </li>
            ))}
          </ol>
        </Section>
        {item.waiting && <WaitActions item={item} />}
        {item.children.length > 0 && (
          <Section title="Children">
            <ul className="flex flex-col gap-1 text-sm">
              {item.children.map((child: any) => (
                <li key={child.key}>
                  <Link to={{ screen: 'work-item', key: child.key }} className="font-mono">{child.key}</Link> {child.title.replace(`${item.key}: `, '')}
                </li>
              ))}
            </ul>
          </Section>
        )}
        {item.pullRequest && <PullRequest item={item} />}
      </aside>
    </div>
  )
}
