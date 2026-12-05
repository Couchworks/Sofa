import { Link } from '@tanstack/react-router'
import type { components } from '@/api/schema'
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card'
import { castOf, settingsOf } from './flow'

type Project = components['schemas']['ProjectDetails']

export function FlowCard({ project }: { project: Project }) {
  return (
    <Card>
      <CardHeader>
        <CardTitle>Flow</CardTitle>
        <CardDescription>The Phases its Work Items go through, in order. Open one to change its cast, round limit, Gate, Sandbox and instructions.</CardDescription>
      </CardHeader>
      <CardContent>
        <ol aria-label="Flow" className="flex flex-col divide-y">
          {project.phases.map((phase) => (
            <li key={phase.name} className="grid gap-1 py-2 text-sm sm:grid-cols-[6rem_1fr] sm:gap-4">
              {phase.name === 'Validate' ? (
                <>
                  <span className="font-medium">{phase.name}</span>
                  <span className="flex flex-col gap-1">
                    <span>No Runs: a User validates the root’s work</span>
                    <span className="text-muted-foreground">{project.validationMode ?? 'Gated'}, as its Validation mode says</span>
                  </span>
                </>
              ) : (
                <>
                  <Link className="font-medium underline-offset-4 hover:underline" to="/projects/$projectKey/settings/phases/$phase" params={{ projectKey: project.key, phase: phase.name }}>
                    {phase.name}
                  </Link>
                  <span className="flex flex-col gap-1">
                    <span>{castOf(phase, project.agents)}</span>
                    <span className="text-muted-foreground">{settingsOf(phase)}</span>
                  </span>
                </>
              )}
            </li>
          ))}
        </ol>
      </CardContent>
    </Card>
  )
}
