import { useSearchParams } from 'react-router'
import { QueryView } from '@/components/QueryView'
import { Button } from '@/components/ui/Button'
import { WeekPicker } from '@/components/WeekPicker'
import { useWeekReport } from '@/features/report/api'
import { ReportScroll } from '@/features/report/ReportScroll'
import { parseDate, toIsoDate, weekStart } from '@/lib/tamriel-date'

export function ReportPage() {
  const [params, setParams] = useSearchParams()
  const chosen = params.get('semaine')
  const week = toIsoDate(weekStart(chosen ? parseDate(chosen) : new Date()))
  const report = useWeekReport(week)

  return (
    <>
      <div className="mb-5 flex flex-wrap justify-between gap-3 print:hidden">
        <WeekPicker value={week} onChange={(next) => setParams({ semaine: next }, { replace: true })} />
        <Button disabled={!report.data} onClick={() => window.print()}>
          Tirer une copie scellée
        </Button>
      </div>
      <QueryView query={report}>{(data) => <ReportScroll report={data} />}</QueryView>
    </>
  )
}
