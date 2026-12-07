import { Link } from '@tanstack/react-router'
import { useState } from 'react'
import { Bot, FolderKanban, Gauge, House, Inbox, ListChecks, Play, Plug, Plus, UserRound, Users } from 'lucide-react'
import {
  Sidebar,
  SidebarContent,
  SidebarFooter,
  SidebarGroup,
  SidebarGroupContent,
  SidebarGroupLabel,
  SidebarHeader,
  SidebarMenu,
  SidebarMenuBadge,
  SidebarMenuButton,
  SidebarMenuItem,
  useSidebar,
} from '@/components/ui/sidebar'
import { useInbox } from '@/inbox/queries'
import { NewProjectDialog } from '@/projects/NewProjectDialog'
import { LiveBadge } from './LiveBadge'
import { useWorkspace } from './queries'
import { UserMenu } from './UserMenu'

const pages = [
  { to: '/', label: 'Home', icon: House, exact: true },
  { to: '/inbox', label: 'Inbox', icon: Inbox },
  { to: '/work-items', label: 'Work Items', icon: ListChecks },
  { to: '/runs', label: 'Runs', icon: Play },
  { to: '/projects', label: 'Projects', icon: FolderKanban },
  { to: '/runners', label: 'Runners', icon: Bot },
  { to: '/usage', label: 'Usage', icon: Gauge },
] as const

const adminPages = [
  { to: '/admin/users', label: 'Users', icon: UserRound },
  { to: '/admin/teams', label: 'Teams', icon: Users },
  { to: '/admin/github', label: 'GitHub', icon: Plug },
] as const

export function AppSidebar() {
  const { workspace } = useWorkspace()
  const inbox = useInbox(workspace?.id)
  const { setOpenMobile } = useSidebar()
  const waiting = inbox.data?.length ?? 0
  const [creatingAProject, setCreatingAProject] = useState(false)
  const close = () => setOpenMobile(false)

  return (
    <>
      <Sidebar>
        <nav aria-label="Sofa" className="contents">
          <SidebarHeader>
            <span className="flex items-center gap-2 px-2 py-1 font-medium">
              <span aria-hidden className="bg-primary text-primary-foreground grid size-6 place-items-center rounded-md text-xs font-bold">
                S
              </span>
              {workspace?.name ?? 'Sofa'}
            </span>
          </SidebarHeader>
          <SidebarContent>
            <SidebarGroup>
              <SidebarGroupContent>
                <SidebarMenu>
                  {pages.map((page) => (
                    <SidebarMenuItem key={page.to}>
                      <SidebarMenuButton
                        render={
                          <Link
                            to={page.to}
                            onClick={close}
                            activeOptions={{ exact: 'exact' in page }}
                            activeProps={{ 'data-active': true, 'aria-current': 'page' }}
                          />
                        }
                      >
                        <page.icon />
                        <span>{page.label}</span>
                      </SidebarMenuButton>
                      {page.to === '/inbox' && waiting > 0 && <SidebarMenuBadge aria-label={`${waiting} waiting`}>{waiting}</SidebarMenuBadge>}
                    </SidebarMenuItem>
                  ))}
                  {workspace?.isAdmin && (
                    <SidebarMenuItem>
                      <SidebarMenuButton
                        onClick={() => {
                          close()
                          setCreatingAProject(true)
                        }}
                      >
                        <Plus />
                        <span>New Project</span>
                      </SidebarMenuButton>
                    </SidebarMenuItem>
                  )}
                </SidebarMenu>
              </SidebarGroupContent>
            </SidebarGroup>
            {workspace?.isAdmin && (
              <SidebarGroup>
                <SidebarGroupLabel>Admin</SidebarGroupLabel>
                <SidebarGroupContent>
                  <SidebarMenu>
                    {adminPages.map((page) => (
                      <SidebarMenuItem key={page.to}>
                        <SidebarMenuButton render={<Link to={page.to} onClick={close} activeProps={{ 'data-active': true, 'aria-current': 'page' }} />}>
                          <page.icon />
                          <span>{page.label}</span>
                        </SidebarMenuButton>
                      </SidebarMenuItem>
                    ))}
                  </SidebarMenu>
                </SidebarGroupContent>
              </SidebarGroup>
            )}
          </SidebarContent>
          <SidebarFooter>
            <LiveBadge />
            <UserMenu />
          </SidebarFooter>
        </nav>
      </Sidebar>
      {workspace?.isAdmin && <NewProjectDialog workspaceId={workspace.id} open={creatingAProject} onOpenChange={setCreatingAProject} />}
    </>
  )
}
