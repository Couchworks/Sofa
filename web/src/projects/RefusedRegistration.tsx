import type { components } from '@/api/schema'
import { problemOf } from '@/lib/problems'
import { Alert, AlertAction, AlertDescription, AlertTitle } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { useRetryingARegistration } from './queries'

type Agent = components['schemas']['AgentDetails']

export function RefusedRegistration({
  workspaceId,
  projectKey,
  agent,
}: {
  workspaceId: string
  projectKey: string
  agent: Agent
}) {
  const retrying = useRetryingARegistration()

  return (
    <Alert variant="destructive">
      <AlertTitle>Identity refused to register {agent.name}, so its Runs are refused</AlertTitle>
      <AlertDescription>
        {agent.registrationRefusedBecause}
        {retrying.isError && <p role="alert">{problemOf(retrying.error, 'Sofa couldn’t ask Identity again.')}</p>}
      </AlertDescription>
      <AlertAction>
        <Button
          type="button"
          variant="outline"
          disabled={retrying.isPending}
          onClick={() => retrying.mutate({ params: { path: { workspaceId, key: projectKey, agentId: agent.id } } })}
        >
          Retry
        </Button>
      </AlertAction>
    </Alert>
  )
}
