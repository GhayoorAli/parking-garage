import type { GarageStatus } from '../api.ts'

type Props = {
  status: GarageStatus | null
  error: string | null
}

/** Free spaces and capacity in large numbers, with a bar that fills as the garage does. */
export function Occupancy({ status, error }: Props) {
  if (!status) {
    return (
      <section aria-label="Occupancy" className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm sm:p-6 dark:border-slate-800 dark:bg-slate-900">
        <p className="text-slate-500 dark:text-slate-400">{error ?? 'Loading the garage status…'}</p>
      </section>
    )
  }

  const { capacity, freeSpaces } = status
  const occupied = capacity - freeSpaces
  const percentFull = capacity > 0 ? Math.round((occupied / capacity) * 100) : 0
  const barColor = percentFull >= 85 ? 'bg-red-500' : percentFull >= 60 ? 'bg-amber-500' : 'bg-emerald-500'

  return (
    <section aria-label="Occupancy" className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm sm:p-6 dark:border-slate-800 dark:bg-slate-900">
      <div className="flex items-end justify-between gap-4">
        <p className="flex items-baseline gap-2">
          <span className="text-5xl font-bold tracking-tight tabular-nums sm:text-6xl">{freeSpaces}</span>
          <span className="text-2xl font-medium text-slate-400 tabular-nums dark:text-slate-500">/ {capacity}</span>
          <span className="ml-1 text-sm font-medium text-slate-500 dark:text-slate-400">spaces free</span>
        </p>
        <p className="text-right text-sm text-slate-500 tabular-nums dark:text-slate-400">
          {occupied} occupied
          <br />
          {percentFull}% full
        </p>
      </div>

      <div
        role="progressbar"
        aria-label="Garage occupancy"
        aria-valuemin={0}
        aria-valuemax={capacity}
        aria-valuenow={occupied}
        aria-valuetext={`${occupied} of ${capacity} spaces occupied`}
        className="mt-4 h-3 overflow-hidden rounded-full bg-slate-200 dark:bg-slate-800"
      >
        <div
          className={`h-full rounded-full transition-[width,background-color] duration-500 ${barColor}`}
          style={{ width: `${percentFull}%` }}
        />
      </div>

      {error && (
        <p className="mt-3 text-sm text-red-700 dark:text-red-400">
          The status could not be refreshed: {error}
        </p>
      )}
    </section>
  )
}
