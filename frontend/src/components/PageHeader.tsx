import type { ReactNode } from 'react'

type PageHeaderProps = { title: string; motto?: string; children?: ReactNode }

export function PageHeader({ title, motto, children }: PageHeaderProps) {
  return (
    <header className="mb-6 flex flex-wrap items-end justify-between gap-3 border-b-4 border-double border-rule pb-2">
      <div>
        <h1 className="text-3xl">{title}</h1>
        {motto && <p className="text-ink-faded italic">{motto}</p>}
      </div>
      {children}
    </header>
  )
}
