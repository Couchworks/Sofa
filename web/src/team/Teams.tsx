import { LoadFailed } from '@/components/LoadFailed'
import { Loading } from '@/components/Loading'
import { useTeams } from './queries'
import { TeamCard } from './TeamCard'

export function Teams({ workspaceId }: { workspaceId: string }) {
  const teams = useTeams(workspaceId)

  if (teams.isPending) return <Loading what="the Teams" />
  if (teams.isError) return <LoadFailed error={teams.error} couldNot="Sofa could not list the Teams." onRetry={teams.refetch} />

  return (
    <>
      {teams.data.map((team) => (
        <TeamCard key={team.id} workspaceId={workspaceId} team={team} />
      ))}
    </>
  )
}
