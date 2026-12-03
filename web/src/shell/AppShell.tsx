import { Outlet } from '@tanstack/react-router'
import type { ReactNode } from 'react'
import { SidebarInset, SidebarProvider } from '@/components/ui/sidebar'
import { AppSidebar } from './AppSidebar'
import { SignedIn } from './SignedIn'

export function AppShell({ children }: { children?: ReactNode }) {
  return (
    <SignedIn>
      <SidebarProvider>
        <AppSidebar />
        <SidebarInset>
          {children ?? <Outlet />}
        </SidebarInset>
      </SidebarProvider>
    </SignedIn>
  )
}
