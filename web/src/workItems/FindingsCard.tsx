import { Link } from '@tanstack/react-router'
import type { components } from '@/api/schema'
import { Badge } from '@/components/ui/badge'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { Markdown } from './Markdown'
import { isAFixStillOpen, issueOf, settlementOf, whoRaised } from './findings'

type WorkItem = components['schemas']['WorkItemDetails']

export function FindingsCard({ workItem, nameOf }: { workItem: WorkItem; nameOf: (userId: string | null | undefined) => string }) {
  const findings = workItem.findings ?? []
  if (findings.length === 0) return null
  return (
    <Card>
      <CardHeader>
        <CardTitle>Findings</CardTitle>
        <CardDescription>What its Reviewers raised, and how the Lead’s triage, or a User, settled each.</CardDescription>
      </CardHeader>
      <CardContent>
        <ul aria-label="Findings" className="flex flex-col gap-4">
          {findings.map((finding) => (
            <li key={finding.number} className="flex flex-col gap-1 text-sm">
              <p className="flex flex-wrap items-center gap-2 font-medium">
                <span>
                  Finding {String(finding.number)}: {finding.title}
                </span>
                {finding.blocking && <Badge variant="destructive">blocking</Badge>}
              </p>
              <span className="text-muted-foreground text-xs">
                {whoRaised(finding)}
              </span>
              <Markdown>{finding.detail}</Markdown>
              <div className="flex flex-col gap-1 border-l-2 pl-3">
                <span className="flex flex-wrap items-center gap-2">
                  <Badge variant={isAFixStillOpen(finding) ? 'destructive' : 'outline'}>{settlementOf(finding)}</Badge>
                  {finding.followUpUrl && (
                    <a className="underline underline-offset-4" href={finding.followUpUrl}>
                      {issueOf(finding.followUpUrl)}
                    </a>
                  )}
                  {finding.followUpKey && (
                    <Link className="font-mono underline underline-offset-4" to="/work-items/$workItemKey" params={{ workItemKey: finding.followUpKey }}>
                      {finding.followUpKey}
                    </Link>
                  )}
                  {finding.settledByUserId && <span className="text-muted-foreground text-xs">by {nameOf(finding.settledByUserId)}</span>}
                </span>
                {finding.reason && <span>{finding.reason}</span>}
              </div>
            </li>
          ))}
        </ul>
      </CardContent>
    </Card>
  )
}
