import { useState } from 'react'
import type { components } from '@/api/schema'
import { heldBackOf, onTheGateOf } from './proposals'
import { useProposalsOfAWorkItem } from './queries'

type WorkItem = components['schemas']['WorkItemDetails']

export function useProposalsAtTheGate(workspaceId: string, projectKey: string, workItem: WorkItem, runId: string) {
  const proposals = useProposalsOfAWorkItem(workspaceId, projectKey, workItem.key, workItem.phase === 'Plan')
  const [unticked, setUnticked] = useState<string[]>([])
  const onTheGate = onTheGateOf(proposals.data ?? [], runId)

  return {
    onTheGate,
    unticked,
    heldBack: heldBackOf(onTheGate, unticked),
    toggle: (proposalId: string) => setUnticked((was) => (was.includes(proposalId) ? was.filter((id) => id !== proposalId) : [...was, proposalId])),
    holdBack: (proposalId: string) => setUnticked((was) => [...new Set([...was, proposalId])]),
  }
}
