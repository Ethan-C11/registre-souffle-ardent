import type { ComponentProps, ReactNode } from 'react'
import { cn } from '@/lib/cn'

const control =
  'w-full border-0 border-b border-rule bg-transparent px-1 py-0.5 font-body text-ink placeholder:text-ink-faded/70'

export function Field({ label, className, children }: { label: string; className?: string; children: ReactNode }) {
  return (
    <label className={cn('flex flex-col gap-0.5', className)}>
      <span className="text-sm text-ink-faded italic">{label}</span>
      {children}
    </label>
  )
}

export function Input({ className, ...rest }: ComponentProps<'input'>) {
  return <input className={cn(control, className)} {...rest} />
}

/** A sum of septims, to the hundredth. */
export function MoneyInput(props: ComponentProps<'input'>) {
  return <Input type="number" min={0} step="0.01" {...props} />
}

export function Select({ className, ...rest }: ComponentProps<'select'>) {
  return <select className={cn(control, '*:bg-page', className)} {...rest} />
}

export function Textarea({ className, ...rest }: ComponentProps<'textarea'>) {
  return <textarea className={cn(control, 'min-h-16', className)} {...rest} />
}

export function Checkbox({ label, ...rest }: ComponentProps<'input'> & { label: string }) {
  return (
    <label className="flex items-center gap-2">
      <input type="checkbox" className="size-4 accent-wax" {...rest} />
      {label}
    </label>
  )
}
