import { Fragment } from 'react'
import { Link, type LinkOptions } from '@tanstack/react-router'
import { Breadcrumb, BreadcrumbItem, BreadcrumbLink, BreadcrumbList, BreadcrumbPage, BreadcrumbSeparator } from '@/components/ui/breadcrumb'

export type Crumb = { label: string; link?: LinkOptions }

export function Breadcrumbs({ crumbs }: { crumbs: Crumb[] }) {
  return (
    <Breadcrumb className="min-w-0">
      <BreadcrumbList className="flex-nowrap">
        {crumbs.map((crumb, index) => {
          const last = index === crumbs.length - 1
          const shownOnPhones = index >= crumbs.length - 2
          return (
            <Fragment key={index}>
              {index > 0 && <BreadcrumbSeparator className={index === crumbs.length - 1 ? '' : 'hidden sm:block'} />}
              <BreadcrumbItem className={`min-w-0 ${shownOnPhones ? '' : 'hidden sm:inline-flex'}`}>
                {last || !crumb.link ? (
                  <BreadcrumbPage className="truncate">{crumb.label}</BreadcrumbPage>
                ) : (
                  <BreadcrumbLink className="truncate" render={<Link {...crumb.link} />}>
                    {crumb.label}
                  </BreadcrumbLink>
                )}
              </BreadcrumbItem>
            </Fragment>
          )
        })}
      </BreadcrumbList>
    </Breadcrumb>
  )
}
