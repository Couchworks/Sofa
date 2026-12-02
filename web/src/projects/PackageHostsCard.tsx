import { useState } from 'react'
import { useForm } from 'react-hook-form'
import type { components } from '@/api/schema'
import { Field } from '@/components/Field'
import { problemOf } from '@/lib/problems'
import { Textarea } from '@/components/Textarea'
import { Alert, AlertTitle } from '@/components/ui/alert'
import { Badge } from '@/components/ui/badge'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from '@/components/ui/card'
import { hostsOf } from './packageHosts'
import { useChangingThePackageHosts } from './queries'

type Project = components['schemas']['ProjectDetails']

const registriesImplementAlwaysReaches = ['registry.npmjs.org', 'api.nuget.org', 'pypi.org', 'files.pythonhosted.org']

type PackageHostsForm = { hosts: string }

export function PackageHostsCard({ workspaceId, project, isAdmin }: { workspaceId: string; project: Project; isAdmin: boolean }) {
  const [editing, setEditing] = useState(false)
  const form = useForm<PackageHostsForm>({ defaultValues: { hosts: '' } })
  const hosts = useChangingThePackageHosts()
  const hostsFieldId = `package-hosts-${project.key}`
  const startEditing = () => {
    form.reset({ hosts: project.packageHosts.join('\n') })
    setEditing(true)
  }
  const save = form.handleSubmit((values) =>
    hosts.mutate({ params: { path: { workspaceId, key: project.key } }, body: { hosts: hostsOf(values.hosts) } }, { onSuccess: () => setEditing(false) }),
  )

  return (
    <section aria-label="Package hosts">
      <Card>
        <CardHeader>
          <CardTitle>Package hosts</CardTitle>
          <CardDescription>
            Implement and Integrate download packages from {registriesImplementAlwaysReaches.join(', ')}, and from the hosts listed here. No other Phase reaches any of them.
          </CardDescription>
        </CardHeader>
        <CardContent className="flex flex-col gap-2">
          {editing ? (
            <Field id={hostsFieldId} label="Hosts, one a line" className="flex flex-col gap-2">
              <Textarea rows={4} {...form.register('hosts')} />
            </Field>
          ) : project.packageHosts.length === 0 ? (
            <p className="text-muted-foreground text-sm">No hosts of its own.</p>
          ) : (
            <ul className="flex flex-wrap gap-2">
              {project.packageHosts.map((host) => (
                <li key={host}>
                  <Badge variant="outline">{host}</Badge>
                </li>
              ))}
            </ul>
          )}
          {hosts.isError && (
            <Alert variant="destructive">
              <AlertTitle>{problemOf(hosts.error, 'The package hosts couldn’t be changed')}</AlertTitle>
            </Alert>
          )}
        </CardContent>
        {isAdmin && (
          <CardFooter className="mt-4 gap-2">
            {editing ? (
              <>
                <Button disabled={hosts.isPending} onClick={() => void save()}>
                  Save package hosts
                </Button>
                <Button variant="outline" onClick={() => setEditing(false)}>
                  Cancel
                </Button>
              </>
            ) : (
              <Button variant="outline" onClick={startEditing}>
                Change package hosts
              </Button>
            )}
          </CardFooter>
        )}
      </Card>
    </section>
  )
}
