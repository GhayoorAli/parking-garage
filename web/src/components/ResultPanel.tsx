import type { EntryResponse, ExitResponse } from '../api.ts'
import { formatDateTime, formatDuration, formatEuro, timeSpanToSeconds } from '../format.ts'
import { Plate } from './Plate.tsx'

export type ActionResult =
  | { kind: 'entered'; entry: EntryResponse }
  | { kind: 'exited'; exit: ExitResponse }
  | { kind: 'error'; title: string; message: string }

/** The outcome of the last action: success message, receipt, or error. */
export function ResultPanel({ result }: { result: ActionResult }) {
  if (result.kind === 'error') {
    return (
      <div className="flex gap-3 rounded-xl border border-red-200 bg-red-50 p-4 text-red-900 dark:border-red-900 dark:bg-red-950 dark:text-red-100">
        <Icon path="M12 9v4m0 4h.01M10.3 3.9 1.8 18a2 2 0 0 0 1.7 3h17a2 2 0 0 0 1.7-3L13.7 3.9a2 2 0 0 0-3.4 0Z" />
        <div>
          <p className="font-semibold">{result.title}</p>
          <p className="text-sm">{result.message}</p>
        </div>
      </div>
    )
  }

  if (result.kind === 'entered') {
    const { licensePlate, enteredAt } = result.entry
    return (
      <div className="flex gap-3 rounded-xl border border-emerald-200 bg-emerald-50 p-4 text-emerald-900 dark:border-emerald-900 dark:bg-emerald-950 dark:text-emerald-100">
        <Icon path="m5 13 4 4L19 7" />
        <div>
          <p className="font-semibold">Car entered</p>
          <p className="mt-1 flex flex-wrap items-center gap-x-2 gap-y-1 text-sm">
            <Plate text={licensePlate} />
            <span>at {formatDateTime(enteredAt)}</span>
          </p>
        </div>
      </div>
    )
  }

  const { licensePlate, enteredAt, exitedAt, duration, fee } = result.exit
  return (
    <div className="rounded-xl border border-dashed border-slate-300 bg-slate-50 p-4 dark:border-slate-700 dark:bg-slate-950">
      <div className="flex items-center justify-between gap-3">
        <p className="text-xs font-semibold tracking-widest text-slate-500 uppercase dark:text-slate-400">Receipt</p>
        <Plate text={licensePlate} />
      </div>

      <dl className="mt-3 space-y-1.5 text-sm">
        <Row label="Entered" value={formatDateTime(enteredAt)} />
        <Row label="Exited" value={formatDateTime(exitedAt)} />
        <Row label="Duration" value={formatDuration(timeSpanToSeconds(duration))} />
      </dl>

      <div className="mt-3 flex items-baseline justify-between border-t border-dashed border-slate-300 pt-3 dark:border-slate-700">
        <span className="font-semibold">Fee</span>
        <span className="text-2xl font-bold tabular-nums">{formatEuro(fee)}</span>
      </div>
    </div>
  )
}

function Row({ label, value }: { label: string; value: string }) {
  return (
    <div className="flex justify-between gap-4">
      <dt className="text-slate-500 dark:text-slate-400">{label}</dt>
      <dd className="text-right tabular-nums">{value}</dd>
    </div>
  )
}

function Icon({ path }: { path: string }) {
  return (
    <svg
      aria-hidden="true"
      viewBox="0 0 24 24"
      className="mt-0.5 size-5 shrink-0"
      fill="none"
      stroke="currentColor"
      strokeWidth="2"
      strokeLinecap="round"
      strokeLinejoin="round"
    >
      <path d={path} />
    </svg>
  )
}
