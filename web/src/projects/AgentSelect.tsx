import { type ComponentProps } from 'react'
import type { components } from '@/api/schema'
import { NativeSelect } from '@/components/NativeSelect'

type Agent = components['schemas']['AgentDetails']

export function AgentSelect({ agents, ...select }: ComponentProps<typeof NativeSelect> & { agents: Agent[] }) {
  return (
    <NativeSelect {...select}>
      {agents.map((agent) => (
        <option key={agent.id} value={agent.id}>
          {agent.name}
        </option>
      ))}
    </NativeSelect>
  )
}
