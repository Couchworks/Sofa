import { useState } from 'react'
import { Controller, useForm } from 'react-hook-form'
import type { components } from '@/api/schema'
import { useRepositories } from '@/admin/queries'
import { Dropdown } from '@/components/Dropdown'
import { Field } from '@/components/Field'
import { problemOf } from '@/lib/problems'
import { Alert, AlertTitle } from '@/components/ui/alert'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from '@/components/ui/card'
import { useChangingTheKnowledge } from './queries'
import { knowledgeFormOf, knowledgeSent, type KnowledgeForm } from './knowledge'

type Project = components['schemas']['ProjectDetails']

export function KnowledgeCard({ workspaceId, project, isAdmin }: { workspaceId: string; project: Project; isAdmin: boolean }) {
  const [editing, setEditing] = useState(false)
  const form = useForm<KnowledgeForm>({ defaultValues: knowledgeFormOf(project) })
  const repositories = useRepositories(workspaceId, editing ? project.code.connectionId : '')
  const changing = useChangingTheKnowledge()
  const knowledge = project.knowledge
  const path = { params: { path: { workspaceId, key: project.key } } }
  const save = form.handleSubmit((values) => changing.mutate({ ...path, body: knowledgeSent(values) }, { onSuccess: () => setEditing(false) }))
  const turnOff = () => changing.mutate({ ...path, body: { keeps: false, repository: null, decisionsFolder: null, glossaryFile: null } })

  return (
    <section aria-label="Knowledge">
      <Card>
        <CardHeader>
          <CardTitle>Knowledge</CardTitle>
          <CardDescription>
            What the Project decided and the Terms it uses, kept in a Repository as numbered decisions in a folder and a glossary file. Every Run reads them
            from the main branch.
          </CardDescription>
        </CardHeader>
        <CardContent className="flex flex-col gap-4">
          {editing ? (
            <>
              <Controller
                control={form.control}
                name="repository"
                render={({ field }) => (
                  <Field id={`knowledge-repository-${project.key}`} label="Repository" className="flex flex-col gap-2">
                    <Dropdown
                      options={(repositories.data ?? [{ fullName: field.value }]).map((repository) => ({ value: repository.fullName, label: repository.fullName }))}
                      value={field.value}
                      onValueChange={field.onChange}
                    />
                  </Field>
                )}
              />
              <Field id={`knowledge-decisions-${project.key}`} label="Decisions folder" {...form.register('decisionsFolder')} />
              <Field id={`knowledge-glossary-${project.key}`} label="Glossary file" {...form.register('glossaryFile')} />
            </>
          ) : knowledge ? (
            <dl className="grid grid-cols-[auto_1fr] gap-x-4 gap-y-2 text-sm">
              <dt className="text-muted-foreground">Repository</dt>
              <dd className="break-all">{knowledge.repository}</dd>
              <dt className="text-muted-foreground">Decisions</dt>
              <dd className="font-mono break-all">{knowledge.decisionsFolder}</dd>
              <dt className="text-muted-foreground">Glossary</dt>
              <dd className="font-mono break-all">{knowledge.glossaryFile}</dd>
            </dl>
          ) : (
            <p className="text-muted-foreground text-sm">Off: Runs read no decisions or glossary.</p>
          )}
          {changing.isError && (
            <Alert variant="destructive">
              <AlertTitle>{problemOf(changing.error, 'The Knowledge couldn’t be changed')}</AlertTitle>
            </Alert>
          )}
        </CardContent>
        {isAdmin && (
          <CardFooter className="mt-4 flex-wrap gap-2">
            {editing ? (
              <>
                <Button disabled={changing.isPending} onClick={() => void save()}>
                  Save Knowledge
                </Button>
                <Button variant="outline" onClick={() => setEditing(false)}>
                  Cancel
                </Button>
              </>
            ) : (
              <>
                <Button
                  variant="outline"
                  onClick={() => {
                    form.reset(knowledgeFormOf(project))
                    setEditing(true)
                  }}
                >
                  {knowledge ? 'Change Knowledge' : 'Turn Knowledge on'}
                </Button>
                {knowledge && (
                  <Button variant="outline" disabled={changing.isPending} onClick={turnOff}>
                    Turn Knowledge off
                  </Button>
                )}
              </>
            )}
          </CardFooter>
        )}
      </Card>
    </section>
  )
}
