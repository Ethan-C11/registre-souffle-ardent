import { cva, type VariantProps } from 'class-variance-authority'
import type { ComponentProps } from 'react'
import { cn } from '@/lib/cn'

const buttonVariants = cva('font-title transition-colors disabled:cursor-default disabled:opacity-50', {
  variants: {
    variant: {
      seal: 'rounded-sm bg-wax px-4 py-1.5 text-wax-ink shadow-md hover:brightness-115',
      quill: 'rounded-sm border border-rule px-3 py-1 hover:bg-page-deep',
      link: 'text-wax underline decoration-rule underline-offset-4 hover:decoration-wax',
    },
    size: { md: 'text-base', sm: 'text-sm' },
  },
  defaultVariants: { variant: 'seal', size: 'md' },
})

type ButtonProps = ComponentProps<'button'> & VariantProps<typeof buttonVariants>

export function Button({ className, variant, size, type = 'button', ...rest }: ButtonProps) {
  return <button type={type} className={cn(buttonVariants({ variant, size }), className)} {...rest} />
}
