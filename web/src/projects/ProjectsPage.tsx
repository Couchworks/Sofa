import { FormProvider, useForm } from 'react-hook-form'
import { Page } from '@/shell/Page'
import { problemOf } from '@/lib/problems'
import { useWorkspace } from '@/shell/queries'
import { Field } from '@/components/Field'
import { Alert, AlertTitle } from '@/components/ui/alert'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from '@/components/ui/card'
import { projectPath } from '@/lib/paths'
import { noBinding } from './binding'
import { type BindingForm, BindingFields } from './BindingFields'
import { useCreatingAProject, useProjects } from './queries'

export function ProjectsPage() {
  const { workspace } = useWorkspace()
  return (
    <Page title="Projects">
      {workspace && <ProjectList workspaceId={workspace.id} />}
      {workspace?.isAdmin && <NewProjectCard workspaceId={workspace.id} />}
    </Page>
  )
}

function ProjectList({ workspaceId }: { workspaceId: string }) {
  const projects = useProjects(workspaceId)

  if (projects.isPending) return <Badge variant="secondary">Loading…</Badge>
  if (projects.isError) return <Badge variant="destructive">Unreachable</Badge>
  if (projects.data.length === 0) {
    return <p className="text-muted-foreground text-sm">No Projects yet.</p>
  }

  return (
    <ul className="flex flex-col gap-2">
      {projects.data.map((project) => (
        <li key={project.id}>
          <a href={projectPath(project.key)} className="flex flex-wrap items-baseline gap-2 hover:underline">
            <span className="font-mono font-medium">{project.key}</span>
            <span>{project.name}</span>
            <span className="text-muted-foreground text-xs">
              issues in {project.requestRepository} labelled {project.requestLabel}
            </span>
          </a>
        </li>
      ))}
    </ul>
  )
}

type NewProject = BindingForm & { key: string; name: string }

function NewProjectCard({ workspaceId }: { workspaceId: string }) {
  const form = useForm<NewProject>({ defaultValues: { key: '', name: '', binding: noBinding } })
  const creating = useCreatingAProject()
  const create = form.handleSubmit(({ key, name, binding }) =>
    creating.mutate({ params: { path: { workspaceId } }, body: { key: key.trim(), name: name.trim(), binding } }),
  )

  return (
    <Card>
      <CardHeader>
        <CardTitle>New Project</CardTitle>
        <CardDescription>
          Its key names its Work Items, such as DEMO-1, and never changes. It starts with milestone 1&apos;s Flow and its
          Triager, Lead and Builder.
        </CardDescription>
      </CardHeader>
      <FormProvider {...form}>
        <form onSubmit={create}>
          <CardContent className="flex flex-col gap-4">
            <Field
              id="project-key"
              label="Key"
              className="flex flex-col gap-2"
              placeholder="DEMO"
              {...form.register('key', { onChange: (event) => form.setValue('key', event.target.value.toUpperCase()) })}
            />
            <Field id="project-name" label="Name" className="flex flex-col gap-2" {...form.register('name')} />
            <BindingFields workspaceId={workspaceId} />
            {creating.isError && (
              <Alert variant="destructive">
                <AlertTitle>{problemOf(creating.error, 'The Project couldn’t be created')}</AlertTitle>
              </Alert>
            )}
          </CardContent>
          <CardFooter className="mt-4">
            <Button type="submit" disabled={creating.isPending}>
              Create
            </Button>
          </CardFooter>
        </form>
      </FormProvider>
    </Card>
  )
}
