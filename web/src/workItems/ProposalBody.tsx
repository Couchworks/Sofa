import type { components } from '@/api/schema'
import { Markdown } from './Markdown'
import { sectionsOf } from './proposals'

type Proposal = components['schemas']['ProposalDetails']

export function ProposalBody({ proposal }: { proposal: Proposal }) {
  return (
    <dl className="flex flex-col gap-3">
      {sectionsOf(proposal).map((section) => (
        <div key={section.label} className="flex flex-col gap-1">
          <dt className="text-xs font-semibold">{section.label}</dt>
          <dd>
            <Markdown>{section.text}</Markdown>
          </dd>
        </div>
      ))}
    </dl>
  )
}
