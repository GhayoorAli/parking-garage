import { useEffect, useRef, useState } from 'react'
import { PlateInput } from './PlateInput.tsx'
import { ResultPanel, type ActionResult } from './ResultPanel.tsx'

type Props = {
  /** True while the entry request runs. */
  entering: boolean
  /** True while any request runs; the button is disabled then. */
  disabled: boolean
  /** The result of the last action: an entry here, or an exit from the car list. */
  result: ActionResult | null
  /** Enters the car and resolves to true when it succeeded. */
  onEnter: (plate: string) => Promise<boolean>
}

/** The plate input with the Enter button, and the result of the last action. */
export function ActionCard({ entering, disabled, result, onEnter }: Props) {
  const [plate, setPlate] = useState('')
  const inputRef = useRef<HTMLInputElement>(null)
  const resultRef = useRef<HTMLDivElement>(null)

  // An exit is started in the car list; bring its receipt into view (matters on a phone).
  useEffect(() => {
    if (result) resultRef.current?.scrollIntoView({ block: 'nearest', behavior: 'smooth' })
  }, [result])

  async function enter() {
    if (disabled) return

    const succeeded = await onEnter(plate)
    if (succeeded) setPlate('')
    inputRef.current?.focus()
  }

  return (
    <section
      aria-labelledby="action-heading"
      className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm sm:p-6 dark:border-slate-800 dark:bg-slate-900"
    >
      <h2 id="action-heading" className="text-lg font-semibold">
        Check a car in
      </h2>

      <form
        className="mt-4"
        onSubmit={(event) => {
          event.preventDefault()
          void enter()
        }}
      >
        <label htmlFor="plate" className="mb-2 block text-sm font-medium text-slate-600 dark:text-slate-300">
          License plate
        </label>
        <PlateInput id="plate" ref={inputRef} value={plate} onChange={setPlate} />
        <p className="mt-2 text-sm text-slate-500 dark:text-slate-400">
          Type it as printed on the plate, including the gaps. To check a car out, use Exit in the list.
        </p>

        <button
          type="submit"
          disabled={disabled}
          className="mt-4 inline-flex h-12 w-full items-center justify-center gap-2 rounded-xl bg-blue-600 px-4 text-base font-semibold text-white transition-colors hover:bg-blue-700 focus-visible:outline-[3px] focus-visible:outline-offset-2 focus-visible:outline-blue-600 disabled:cursor-not-allowed disabled:opacity-60 dark:bg-blue-500 dark:hover:bg-blue-400 dark:focus-visible:outline-blue-400"
        >
          {entering ? <Working label="Entering…" /> : 'Enter'}
        </button>
      </form>

      {/* Always in the page, so screen readers announce a result when it appears. */}
      <div ref={resultRef} aria-live="polite" className="mt-5 scroll-my-4 empty:mt-0">
        {result && <ResultPanel result={result} />}
      </div>
    </section>
  )
}

function Working({ label }: { label: string }) {
  return (
    <>
      <svg aria-hidden="true" viewBox="0 0 24 24" className="size-5 animate-spin" fill="none">
        <circle cx="12" cy="12" r="9" stroke="currentColor" strokeWidth="3" className="opacity-25" />
        <path d="M21 12a9 9 0 0 0-9-9" stroke="currentColor" strokeWidth="3" strokeLinecap="round" />
      </svg>
      {label}
    </>
  )
}
