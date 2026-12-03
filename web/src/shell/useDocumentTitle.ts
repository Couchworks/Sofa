import { useEffect } from 'react'
import { useInbox } from '@/inbox/queries'
import { documentTitleOf } from './documentTitle'
import { useWorkspace } from './queries'

export function useDocumentTitle(pageTitle: string) {
  const { workspace } = useWorkspace()
  const waiting = useInbox(workspace?.id).data?.length ?? 0

  useEffect(() => {
    document.title = documentTitleOf(pageTitle, waiting)
  }, [pageTitle, waiting])
}
