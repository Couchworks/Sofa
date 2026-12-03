import { Outlet } from '@tanstack/react-router'
import { ThemeProvider } from 'next-themes'
import { Toaster } from '@/components/ui/sonner'
import { TooltipProvider } from '@/components/ui/tooltip'
import { themeKey } from './theme'
import { RouteAnnouncer } from './RouteAnnouncer'

export function Root() {
  return (
    <ThemeProvider attribute="class" defaultTheme="system" enableSystem storageKey={themeKey} disableTransitionOnChange>
      <TooltipProvider>
        <Outlet />
        <RouteAnnouncer />
        <Toaster position="bottom-right" />
      </TooltipProvider>
    </ThemeProvider>
  )
}
