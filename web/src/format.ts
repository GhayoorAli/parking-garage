// Formatting for display. The garage is in Germany, so dates and money use de-DE.

const dateTime = new Intl.DateTimeFormat('de-DE', { dateStyle: 'medium', timeStyle: 'medium' })
const euro = new Intl.NumberFormat('de-DE', { style: 'currency', currency: 'EUR' })

/** "2026-12-11T05:12:45+00:00" → "11.12.2026, 06:12:45" (local time). */
export function formatDateTime(iso: string): string {
  return dateTime.format(new Date(iso))
}

/** 4 → "4,00 €" */
export function formatEuro(amount: number): string {
  return euro.format(amount)
}

/** Seconds in a .NET TimeSpan string: "02:15:00" or "1.01:00:00" (1 day 1 hour). */
export function timeSpanToSeconds(timeSpan: string): number {
  const match = /^(?:(\d+)\.)?(\d+):(\d+):(\d+)/.exec(timeSpan)
  if (!match) return 0

  const [days, hours, minutes, seconds] = match.slice(1).map((part) => Number(part ?? 0))
  return days * 86400 + hours * 3600 + minutes * 60 + seconds
}

/**
 * 5400 → "1 h 30 min". Days are shown when there are any: "1 d 1 h 0 min".
 * With seconds (for the live timer): "1 h 30 min 05 s".
 */
export function formatDuration(totalSeconds: number, withSeconds = false): string {
  const total = Math.max(0, Math.floor(totalSeconds))
  const days = Math.floor(total / 86400)
  const hours = Math.floor((total % 86400) / 3600)
  const minutes = Math.floor((total % 3600) / 60)
  const seconds = total % 60

  const parts: string[] = []
  if (days > 0) parts.push(`${days} d`)
  if (days > 0 || hours > 0) parts.push(`${hours} h`)
  parts.push(`${minutes} min`)
  if (withSeconds) parts.push(`${String(seconds).padStart(2, '0')} s`)

  return parts.join(' ')
}
