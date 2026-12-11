// The EU number plate look: a blue band with the country letter, then the plate text.
// Plates are white in both light and dark mode, like the real thing.

/** The blue band on the left of a plate. */
export function PlateBand({ small = false }: { small?: boolean }) {
  return (
    <span
      aria-hidden="true"
      className={`flex shrink-0 flex-col items-center justify-end bg-[#003399] text-white ${
        small ? 'w-5 gap-0.5 pb-0.5' : 'w-11 gap-1 pb-2'
      }`}
    >
      {/* A ring of dots stands in for the EU stars. */}
      <span
        className={`rounded-full border border-dotted border-yellow-300 ${small ? 'size-2.5' : 'size-5 border-2'}`}
      />
      <span className={`font-sans leading-none font-bold ${small ? 'text-[9px]' : 'text-sm'}`}>D</span>
    </span>
  )
}

/** A small read-only plate, for lists and receipts. */
export function Plate({ text }: { text: string }) {
  return (
    <span className="inline-flex overflow-hidden rounded-md border-2 border-slate-900 bg-white align-middle shadow-sm dark:border-slate-400">
      <PlateBand small />
      <span className="px-2 py-0.5 font-mono text-base font-bold tracking-wider whitespace-nowrap text-slate-900">
        {text}
      </span>
    </span>
  )
}
