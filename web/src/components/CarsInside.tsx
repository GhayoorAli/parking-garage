import { useEffect, useState } from 'react'
import type { CarInside } from '../api.ts'
import { formatDateTime, formatDuration } from '../format.ts'
import { Plate } from './Plate.tsx'

type Props = {
  cars: CarInside[]
  /** The plate whose exit is running right now, if any. */
  exitingPlate: string | null
  /** True while any request runs; the Exit buttons are disabled then. */
  disabled: boolean
  onExit: (plate: string) => void
}

/** Letters and digits only, so "m-ab" and "MAB" both find "M AB 123". */
function searchKey(text: string): string {
  return text.toUpperCase().replace(/[^\p{L}\p{N}]/gu, '')
}

/** The cars currently inside, oldest first: search, live "parked for" timer, Exit per car. */
export function CarsInside({ cars, exitingPlate, disabled, onExit }: Props) {
  const [search, setSearch] = useState('')

  // One clock for the whole list; every row calculates its own duration from it.
  const [now, setNow] = useState(() => Date.now())

  useEffect(() => {
    const timer = setInterval(() => setNow(Date.now()), 1000)
    return () => clearInterval(timer)
  }, [])

  const key = searchKey(search)
  const shown = key ? cars.filter((car) => searchKey(car.licensePlate).includes(key)) : cars

  return (
    <section
      aria-labelledby="cars-heading"
      className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm sm:p-6 dark:border-slate-800 dark:bg-slate-900"
    >
      <div className="flex items-center justify-between gap-3">
        <h2 id="cars-heading" className="text-lg font-semibold">
          Cars inside
        </h2>
        <span className="rounded-full bg-slate-100 px-2.5 py-0.5 text-sm font-medium text-slate-600 tabular-nums dark:bg-slate-800 dark:text-slate-300">
          {cars.length}
        </span>
      </div>

      {cars.length === 0 ? (
        <div className="mt-4 rounded-xl border border-dashed border-slate-300 px-4 py-10 text-center dark:border-slate-700">
          <p className="font-medium">The garage is empty</p>
          <p className="mt-1 text-sm text-slate-500 dark:text-slate-400">Cars that enter will show up here.</p>
        </div>
      ) : (
        <>
          <label htmlFor="car-search" className="sr-only">
            Search by license plate
          </label>
          <input
            id="car-search"
            type="search"
            value={search}
            onChange={(event) => setSearch(event.target.value)}
            placeholder="Search by license plate"
            autoComplete="off"
            spellCheck={false}
            className="mt-4 h-11 w-full rounded-xl border border-slate-300 bg-white px-3 text-base placeholder:text-slate-400 focus-visible:outline-[3px] focus-visible:outline-offset-2 focus-visible:outline-blue-600 dark:border-slate-600 dark:bg-slate-800 dark:placeholder:text-slate-500 dark:focus-visible:outline-blue-400"
          />

          {/* Tells screen readers how many cars match while typing. */}
          <p aria-live="polite" className="mt-2 text-sm text-slate-500 dark:text-slate-400">
            {key ? `${shown.length} of ${cars.length} cars match` : 'Oldest first'}
          </p>

          {shown.length === 0 ? (
            <p className="mt-2 rounded-xl border border-dashed border-slate-300 px-4 py-8 text-center text-sm dark:border-slate-700">
              No car inside matches “{search.trim()}”.
            </p>
          ) : (
            // The list scrolls inside the card, so a full garage doesn't make the page endless.
            <ul className="relative mt-1 max-h-[32rem] divide-y divide-slate-200 overflow-y-auto pr-1 dark:divide-slate-800">
              {shown.map((car) => (
                <li key={car.licensePlate} className="flex items-center justify-between gap-3 py-3">
                  <div className="min-w-0">
                    <Plate text={car.licensePlate} />
                    <p className="mt-1 text-sm text-slate-500 dark:text-slate-400">
                      <span className="block whitespace-nowrap tabular-nums">Entered {formatDateTime(car.enteredAt)}</span>
                      <span className="block whitespace-nowrap">
                        Parked for{' '}
                        <span className="font-medium text-slate-700 tabular-nums dark:text-slate-200">
                          {formatDuration((now - new Date(car.enteredAt).getTime()) / 1000, true)}
                        </span>
                      </span>
                    </p>
                  </div>
                  <button
                    type="button"
                    disabled={disabled}
                    onClick={() => onExit(car.licensePlate)}
                    aria-label={`Exit ${car.licensePlate}`}
                    className="h-10 shrink-0 rounded-lg border border-slate-300 bg-white px-4 text-sm font-semibold text-slate-900 transition-colors hover:bg-slate-100 focus-visible:outline-[3px] focus-visible:outline-offset-2 focus-visible:outline-blue-600 disabled:cursor-not-allowed disabled:opacity-60 dark:border-slate-600 dark:bg-slate-800 dark:text-slate-100 dark:hover:bg-slate-700 dark:focus-visible:outline-blue-400"
                  >
                    {exitingPlate === car.licensePlate ? 'Exiting…' : 'Exit'}
                  </button>
                </li>
              ))}
            </ul>
          )}
        </>
      )}
    </section>
  )
}
