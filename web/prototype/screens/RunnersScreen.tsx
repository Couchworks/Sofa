import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { moment, runners, runs } from '../data'
import { Shell } from '../Shell'

export function RunnersScreen() {
  return (
    <Shell section="runners" crumbs={[{ label: 'Runners' }]} actions={<Button size="sm">Add a Runner</Button>} wide={false}>
      <ul className="flex flex-col gap-3">
        {runners.map((runner) => {
          const ran = runs.filter((r) => r.runnerId === runner.id)
          return (
            <li key={runner.id} className="flex flex-col gap-3 rounded-lg border p-4">
              <div className="flex flex-wrap items-center gap-2">
                <span className="font-medium">{runner.name}</span>
                <Badge variant="outline">{runner.owner.kind === 'User' ? 'Personal' : 'Team'}</Badge>
                <Badge variant="outline">{runner.kind}</Badge>
                <span className="ml-auto flex items-center gap-1.5 text-sm">
                  <span className={`size-2 rounded-full ${runner.signIn?.signedIn ? 'bg-emerald-500' : 'bg-destructive'}`} />
                  {runner.signIn?.signedIn ? `Signed in until ${moment(runner.signIn.endsAt)}` : 'Signed out'}
                </span>
              </div>
              <div className="grid grid-cols-3 gap-2 text-sm">
                <div className="rounded-md border p-2"><p className="text-muted-foreground text-xs">Running</p><p className="text-lg font-medium tabular-nums">0 of {runner.runsAtOnce}</p></div>
                <div className="rounded-md border p-2"><p className="text-muted-foreground text-xs">Waiting for it</p><p className="text-lg font-medium tabular-nums">0</p></div>
                <div className="rounded-md border p-2"><p className="text-muted-foreground text-xs">Runs so far</p><p className="text-lg font-medium tabular-nums">{ran.length}</p></div>
              </div>
              <details className="text-sm">
                <summary className="text-muted-foreground cursor-pointer">Sign it in again, or change its Runs at once</summary>
                <code className="bg-muted mt-2 block rounded px-2 py-1 text-xs">sofa runner login {runner.id}</code>
              </details>
            </li>
          )
        })}
      </ul>
    </Shell>
  )
}
