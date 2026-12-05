import { Link } from '@tanstack/react-router'
import type { components } from '@/api/schema'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { workItemStates } from './words'

type RequestBlock = components['schemas']['RequestBlock']

export function BlockList({
  label,
  blocks,
  correction,
  onRemove,
  removing = false,
}: {
  label: string
  blocks: RequestBlock[]
  correction: string
  onRemove?: (block: RequestBlock) => void
  removing?: boolean
}) {
  return (
    <section aria-label={label} className="flex flex-col gap-1">
      <h2 className="text-sm font-medium">{label}</h2>
      <ul className="divide-y text-sm">
        {blocks.map((block) => (
          <li key={block.key} className="flex flex-wrap items-center gap-x-3 gap-y-1 py-1.5">
            <Link className="font-mono underline-offset-4 hover:underline" to="/work-items/$workItemKey" params={{ workItemKey: block.key }}>
              {block.key}
            </Link>
            <span className="min-w-0 flex-1">{block.title}</span>
            {block.ofACorrection && <Badge variant="secondary">{correction}</Badge>}
            <span className="text-muted-foreground">
              {block.state === 'Done' ? 'Merged' : `${workItemStates[block.state]}${block.phase ? ` in ${block.phase}` : ''}`}
            </span>
            {onRemove && (
              <Button size="sm" variant="ghost" aria-label={`Remove ${block.key}’s Block`} disabled={removing} onClick={() => onRemove(block)}>
                Remove
              </Button>
            )}
          </li>
        ))}
      </ul>
    </section>
  )
}
