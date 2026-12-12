import { useMutation, useQueryClient } from '@tanstack/react-query'

/**
 * One act in the register often touches several pages (a fulfilled contract changes stock,
 * coffers, chronicle and tithe), so every write marks them all as stale.
 */
export function useRegisterMutation<TInput = void>(mutationFn: (input: TInput) => Promise<unknown>) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn,
    onSuccess: () => queryClient.invalidateQueries(),
  })
}
