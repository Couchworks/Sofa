export function documentTitleOf(pageTitle: string, waitingInTheInbox: number) {
  const waiting = waitingInTheInbox > 0 ? `(${waitingInTheInbox}) ` : ''
  return `${waiting}${pageTitle} · Sofa`
}
