export function ActionError({ errors }: { errors: (Error | null)[] }) {
  const error = errors.find(Boolean)
  if (!error) return null
  return (
    <p role="alert" className="mb-3 text-wax">
      {error.message}
    </p>
  )
}
