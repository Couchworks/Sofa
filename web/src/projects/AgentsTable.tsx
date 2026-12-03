import { useState } from 'react'
import type { components } from '@/api/schema'
import { Badge } from '@/components/ui/badge'
import { Sheet, SheetContent, SheetDescription, SheetHeader, SheetTitle } from '@/components/ui/sheet'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { AgentCard } from './AgentCard'

type Agent = components['schemas']['AgentDetails']

const registrations = { Registered: 'Registered', Pending: 'Registering…', Refused: 'Not registered' } as const

export function AgentsTable({ workspaceId, projectKey, agents }: { workspaceId: string; projectKey: string; agents: Agent[] }) {
  const [openId, setOpenId] = useState<string>()
  const open = agents.find((agent) => agent.id === openId)

  return (
    <section aria-label="Agents" className="flex flex-col gap-3">
      <div>
        <h2 className="font-heading text-base font-medium">Agents</h2>
        <p className="text-muted-foreground text-sm">Who works in this Project's Phases. Open one to change its role, model and instructions.</p>
      </div>
      <div className="overflow-hidden rounded-lg border">
        <Table aria-label="Agents">
          <TableHeader className="bg-muted/50">
            <TableRow>
              <TableHead>Agent</TableHead>
              <TableHead>Role</TableHead>
              <TableHead>Model</TableHead>
              <TableHead className="hidden sm:table-cell">Registration</TableHead>
            </TableRow>
          </TableHeader>
          <TableBody>
            {agents.map((agent) => (
              <TableRow key={agent.id}>
                <TableCell>
                  <button type="button" className="font-medium underline-offset-4 hover:underline" onClick={() => setOpenId(agent.id)}>
                    {agent.name}
                  </button>
                </TableCell>
                <TableCell>{agent.role}</TableCell>
                <TableCell className="font-mono text-xs">{agent.model}</TableCell>
                <TableCell className="hidden sm:table-cell">
                  <Badge variant={agent.registration === 'Refused' ? 'destructive' : agent.registration === 'Pending' ? 'outline' : 'secondary'}>
                    {registrations[agent.registration]}
                  </Badge>
                </TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </div>
      <Sheet open={Boolean(open)} onOpenChange={(opened) => !opened && setOpenId(undefined)}>
        <SheetContent className="w-full overflow-y-auto sm:max-w-lg">
          {open && (
            <>
              <SheetHeader>
                <SheetTitle>{open.name}</SheetTitle>
                <SheetDescription>Its role, model and instructions in {projectKey}.</SheetDescription>
              </SheetHeader>
              <div className="px-4 pb-4">
                <AgentCard key={open.id} workspaceId={workspaceId} projectKey={projectKey} agent={open} />
              </div>
            </>
          )}
        </SheetContent>
      </Sheet>
    </section>
  )
}
