import type { ComponentProps } from 'react'
import { cn } from '@/lib/cn'

export function Table({ className, ...rest }: ComponentProps<'table'>) {
  return (
    <div className="overflow-x-auto">
      <table
        className={cn(
          'w-full border-collapse text-left [&_td]:border-b [&_td]:border-rule/50 [&_td]:px-2 [&_td]:py-1.5 [&_th]:border-b-2 [&_th]:border-rule [&_th]:px-2 [&_th]:font-title [&_th]:text-sm',
          className,
        )}
        {...rest}
      />
    </div>
  )
}
