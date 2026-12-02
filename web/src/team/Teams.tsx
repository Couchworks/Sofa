import { Badge } from '@/components/ui/badge'
import { useTeams } from './queries'
import { TeamCard } from './TeamCard'

export function Teams({ workspaceId }: { workspaceId: string }) {
  const teams = useTeams(workspaceId)

  if (teams.isPending) return <Badge variant="secondary">Loading…</Badge>
  if (teams.isError) return <Badge variant="destructive">Unreachable</Badge>

  return (
    <>
      {teams.data.map((team) => (
        <TeamCard key={team.id} workspaceId={workspaceId} team={team} />
      ))}
    </>
  )
}
