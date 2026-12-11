import { useCallback, useEffect, useState } from 'react'
import { ApiError, enterCar, exitCar, getStatus, type GarageStatus } from './api.ts'
import { ActionCard } from './components/ActionCard.tsx'
import { CarsInside } from './components/CarsInside.tsx'
import { Occupancy } from './components/Occupancy.tsx'
import type { ActionResult } from './components/ResultPanel.tsx'

const refreshEveryMs = 15_000

function App() {
  const [status, setStatus] = useState<GarageStatus | null>(null)
  const [statusError, setStatusError] = useState<string | null>(null)
  const [entering, setEntering] = useState(false)
  const [exitingPlate, setExitingPlate] = useState<string | null>(null)
  const [result, setResult] = useState<ActionResult | null>(null)

  const refreshStatus = useCallback(
    () =>
      getStatus().then(
        (newStatus) => {
          setStatus(newStatus)
          setStatusError(null)
        },
        (error: unknown) => setStatusError(messageOf(error)),
      ),
    [],
  )

  // Load the status now, then every 15 seconds.
  useEffect(() => {
    void refreshStatus()
    const timer = setInterval(() => void refreshStatus(), refreshEveryMs)
    return () => clearInterval(timer)
  }, [refreshStatus])

  const busy = entering || exitingPlate !== null

  async function enter(plate: string): Promise<boolean> {
    setEntering(true)
    try {
      setResult({ kind: 'entered', entry: await enterCar(plate) })
      return true
    } catch (error) {
      setResult({ kind: 'error', title: errorTitle(error), message: messageOf(error) })
      return false
    } finally {
      setEntering(false)
      void refreshStatus()
    }
  }

  async function exit(plate: string) {
    if (busy) return

    setExitingPlate(plate)
    try {
      setResult({ kind: 'exited', exit: await exitCar(plate) })
    } catch (error) {
      setResult({ kind: 'error', title: errorTitle(error), message: messageOf(error) })
    } finally {
      setExitingPlate(null)
      void refreshStatus()
    }
  }

  return (
    <div className="mx-auto flex min-h-dvh max-w-5xl flex-col gap-5 px-4 py-6 sm:gap-6 sm:px-6 sm:py-10">
      <header className="flex flex-col gap-5 sm:gap-6">
        <div className="flex items-center gap-3">
          <span
            aria-hidden="true"
            className="flex size-10 items-center justify-center rounded-xl bg-blue-600 text-xl font-bold text-white"
          >
            P
          </span>
          <h1 className="text-2xl font-bold tracking-tight sm:text-3xl">Parking Garage</h1>
        </div>
        <Occupancy status={status} error={statusError} />
      </header>

      <main className="grid items-start gap-5 sm:gap-6 lg:grid-cols-2">
        <ActionCard entering={entering} disabled={busy} result={result} onEnter={enter} />
        <CarsInside
          cars={status?.carsInside ?? []}
          exitingPlate={exitingPlate}
          disabled={busy}
          onExit={(plate) => void exit(plate)}
        />
      </main>
    </div>
  )
}

/** The heading of the error box: the API's title for the failed rule. */
function errorTitle(error: unknown): string {
  return error instanceof ApiError ? error.title : 'Something went wrong'
}

function messageOf(error: unknown): string {
  return error instanceof Error ? error.message : 'Something went wrong.'
}

export default App
