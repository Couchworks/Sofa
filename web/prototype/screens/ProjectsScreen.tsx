import { Button } from '@/components/ui/button'
import { projects, waitsOnAUser, workItems } from '../data'
import { Link } from '../bits'
import { Shell } from '../Shell'

export function ProjectsScreen() {
  return (
    <Shell section="projects" crumbs={[{ label: 'Projects' }]} actions={<Button size="sm">New Project</Button>}>
      <div className="grid gap-4 sm:grid-cols-2">
        {projects.map((project) => {
          const items = workItems.filter((w) => w.projectKey === project.key)
          const waiting = items.filter((w) => waitsOnAUser(w.state)).length
          const open = items.filter((w) => w.state !== 'Done').length
          return (
            <Link key={project.key} to={{ screen: 'work-items', project: project.key }} className="hover:bg-muted/40 flex flex-col gap-3 rounded-lg border p-4 hover:no-underline">
              <div className="flex items-baseline gap-2">
                <span className="font-mono font-medium">{project.key}</span>
                <span>{project.name}</span>
              </div>
              <p className="text-muted-foreground text-xs">issues in {project.requestRepository} labelled {project.requestLabel}</p>
              <div className="flex gap-4 text-sm">
                <span><span className="font-medium tabular-nums">{open}</span> under way</span>
                <span className={waiting ? 'text-destructive' : ''}><span className="font-medium tabular-nums">{waiting}</span> waiting for a User</span>
                <span className="text-muted-foreground"><span className="tabular-nums">{items.length}</span> in all</span>
              </div>
            </Link>
          )
        })}
      </div>
    </Shell>
  )
}
