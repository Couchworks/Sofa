import type { components } from '@/api/schema'

type Finding = components['schemas']['FindingDetails']
type Settlement = NonNullable<Finding['settledAs']>

const settlements: Record<Settlement, string> = {
  Fix: 'Fix',
  FollowUp: 'Follow-up',
  Dismiss: 'Dismissed',
}

export function placeOf(finding: Finding) {
  if (!finding.file) return null
  const from = finding.fromLine == null ? null : Number(finding.fromLine)
  const to = finding.toLine == null ? null : Number(finding.toLine)
  if (from !== null && to !== null && to > from) return `${finding.file}, lines ${from} to ${to}`
  if (from !== null) return `${finding.file}, line ${from}`
  return finding.file
}

export function whoRaised(finding: Finding) {
  const place = placeOf(finding)
  return [`Round ${String(finding.round)}`, `by the ${finding.reviewerName ?? 'Reviewer'}`, place && `at ${place}`].filter(Boolean).join(' · ')
}

export function isAFixStillOpen(finding: Finding) {
  return finding.settledAs === 'Fix' && finding.fixRound == null
}

export function settlementOf(finding: Finding) {
  if (!finding.settledAs) return 'Not settled yet'
  if (finding.settledAs === 'Fix') return finding.fixRound == null ? 'Fix, still open' : `Fix, made in fix round ${String(finding.fixRound)}`
  return settlements[finding.settledAs]
}

export function issueOf(url: string) {
  const match = /^https:\/\/github\.com\/([^/]+\/[^/]+)\/issues\/(\d+)$/.exec(url)
  return match ? `${match[1]}#${match[2]}` : url
}
