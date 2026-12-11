// All calls to the Parking Garage API. Times are ISO 8601 strings in UTC.

export type EntryResponse = {
  licensePlate: string
  enteredAt: string
}

export type ExitResponse = {
  licensePlate: string
  enteredAt: string
  exitedAt: string
  /** .NET TimeSpan format: "02:15:00", or "1.01:00:00" for 1 day 1 hour. */
  duration: string
  fee: number
}

export type CarInside = {
  licensePlate: string
  enteredAt: string
}

export type GarageStatus = {
  capacity: number
  freeSpaces: number
  carsInside: CarInside[]
}

/** An error response from the API. The message is the ProblemDetails detail or title. */
export class ApiError extends Error {
  status: number

  constructor(message: string, status: number) {
    super(message)
    this.name = 'ApiError'
    this.status = status
  }
}

export function enterCar(licensePlate: string): Promise<EntryResponse> {
  return post('/entries', { licensePlate })
}

export function exitCar(licensePlate: string): Promise<ExitResponse> {
  return post('/exits', { licensePlate })
}

export function getStatus(): Promise<GarageStatus> {
  return request('/status')
}

function post<T>(path: string, body: unknown): Promise<T> {
  return request(path, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  })
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  let response: Response
  try {
    response = await fetch(path, init)
  } catch {
    throw new ApiError('The server could not be reached.', 0)
  }

  if (!response.ok) {
    // Errors are ProblemDetails; fall back to the status if the body is something else.
    const problem = await response.json().catch(() => null)
    const message = problem?.detail ?? problem?.title ?? `Request failed (${response.status}).`
    throw new ApiError(message, response.status)
  }

  return response.json()
}
