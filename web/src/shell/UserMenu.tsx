import { ChevronsUpDown } from 'lucide-react'
import { useTheme } from 'next-themes'
import { signOut } from '@/auth/session'
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuGroup,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuRadioGroup,
  DropdownMenuRadioItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu'
import { SidebarMenu, SidebarMenuButton, SidebarMenuItem } from '@/components/ui/sidebar'
import { useLinkingGitHub, useMe } from './queries'
import { themes } from './theme'

export function UserMenu() {
  const me = useMe()
  const { theme, setTheme } = useTheme()
  const linking = useLinkingGitHub()
  const name = me.data?.name ?? 'Signed in'

  return (
    <SidebarMenu>
      <SidebarMenuItem>
        <DropdownMenu>
          <DropdownMenuTrigger render={<SidebarMenuButton size="lg" />}>
            <span aria-hidden className="bg-muted grid size-8 shrink-0 place-items-center rounded-full text-xs font-medium">
              {name.slice(0, 1)}
            </span>
            <span className="grid flex-1 text-left text-sm leading-tight">
              <span className="truncate font-medium">{name}</span>
              <span className="text-muted-foreground truncate text-xs">{me.data?.gitHubLogin ? `@${me.data.gitHubLogin}` : me.data?.email}</span>
            </span>
            <span className="sr-only">: theme and signing out</span>
            <ChevronsUpDown aria-hidden className="ml-auto size-4" />
          </DropdownMenuTrigger>
          <DropdownMenuContent side="top" align="start" className="min-w-64">
            <DropdownMenuGroup>
              <DropdownMenuLabel className="flex flex-col">
                <span className="text-foreground font-medium">{name}</span>
                {me.data?.email && <span>{me.data.email}</span>}
                <span>{me.data?.gitHubLogin ? `Signs in with GitHub as ${me.data.gitHubLogin}.` : 'No GitHub account linked yet.'}</span>
              </DropdownMenuLabel>
              {me.data && !me.data.gitHubLogin && (
                <DropdownMenuItem disabled={linking.isPending} onClick={() => linking.mutate({})}>
                  Link your GitHub account
                </DropdownMenuItem>
              )}
            </DropdownMenuGroup>
            <DropdownMenuSeparator />
            <DropdownMenuGroup>
              <DropdownMenuLabel>Theme</DropdownMenuLabel>
              <DropdownMenuRadioGroup value={theme ?? 'system'} onValueChange={(value) => setTheme(String(value))}>
                {themes.map((choice) => (
                  <DropdownMenuRadioItem key={choice.value} value={choice.value}>
                    {choice.label}
                  </DropdownMenuRadioItem>
                ))}
              </DropdownMenuRadioGroup>
            </DropdownMenuGroup>
            <DropdownMenuSeparator />
            <DropdownMenuItem onClick={() => void signOut()}>Sign out</DropdownMenuItem>
          </DropdownMenuContent>
        </DropdownMenu>
      </SidebarMenuItem>
    </SidebarMenu>
  )
}
