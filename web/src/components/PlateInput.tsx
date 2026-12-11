import type { Ref } from 'react'
import { PlateBand } from './Plate.tsx'

type Props = {
  id: string
  value: string
  onChange: (value: string) => void
  ref?: Ref<HTMLInputElement>
}

/** A text input that looks like an EU number plate. */
export function PlateInput({ id, value, onChange, ref }: Props) {
  return (
    <div className="flex overflow-hidden rounded-xl border-[3px] border-slate-900 bg-white shadow-sm focus-within:outline-[3px] focus-within:outline-offset-2 focus-within:outline-blue-600 dark:border-slate-400 dark:focus-within:outline-blue-400">
      <PlateBand />
      <input
        id={id}
        ref={ref}
        type="text"
        value={value}
        onChange={(event) => onChange(event.target.value)}
        placeholder="M-AB 1234"
        maxLength={20}
        autoComplete="off"
        autoCapitalize="characters"
        spellCheck={false}
        className="w-full min-w-0 bg-white px-3 py-3 font-mono text-2xl font-bold tracking-widest text-slate-900 uppercase outline-none placeholder:text-slate-300 sm:px-4 sm:text-4xl"
      />
    </div>
  )
}
