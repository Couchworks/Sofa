import type { ComponentProps } from 'react'
import type { components } from '@/api/schema'
import { Dropdown } from '@/components/Dropdown'

type Agent = components['schemas']['AgentDetails']

export function AgentSelect({ agents, ...dropdown }: Omit<ComponentProps<typeof Dropdown>, 'options'> & { agents: Agent[] }) {
  return <Dropdown options={agents.map((agent) => ({ value: agent.id, label: agent.name }))} {...dropdown} />
}
