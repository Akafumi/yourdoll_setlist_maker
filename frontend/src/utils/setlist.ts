import type { EditableSetlistItem } from '@/types/models'

const TIME_PATTERN = /^(\d{1,3}):([0-5]\d)$/

export function isValidTimeText(value: string): boolean {
  return TIME_PATTERN.test(value.trim())
}

export function normalizeTimeText(value: string): string {
  const match = TIME_PATTERN.exec(value.trim())
  if (!match) return value.trim()
  const minutes = Number(match[1])
  const seconds = Number(match[2])
  return `${String(minutes).padStart(2, '0')}:${String(seconds).padStart(2, '0')}`
}

export function parseTimeToSeconds(value: string): number | null {
  const match = TIME_PATTERN.exec(value.trim())
  if (!match) return null
  return Number(match[1]) * 60 + Number(match[2])
}

export function formatSecondsToTime(totalSeconds: number): string {
  const safe = Math.max(0, Math.floor(totalSeconds))
  const minutes = Math.floor(safe / 60)
  const seconds = safe % 60
  return `${String(minutes).padStart(2, '0')}:${String(seconds).padStart(2, '0')}`
}

export function sumItemTimes(items: ReadonlyArray<{ timeText: string }>): string {
  let total = 0
  for (const item of items) {
    const sec = parseTimeToSeconds(item.timeText)
    if (sec !== null) {
      total += sec
    }
  }
  return formatSecondsToTime(total)
}

export function formatJapaneseDate(isoDate: string): string {
  const match = /^(\d{4})-(\d{1,2})-(\d{1,2})$/.exec(isoDate.trim())
  if (!match) return isoDate
  const month = match[2].padStart(2, '0')
  const day = match[3].padStart(2, '0')
  return `${match[1]}年${month}月${day}日`
}

export function formatOutputTimestamp(date: Date): string {
  const yyyy = date.getFullYear()
  const mm = String(date.getMonth() + 1).padStart(2, '0')
  const dd = String(date.getDate()).padStart(2, '0')
  const hh = String(date.getHours()).padStart(2, '0')
  const min = String(date.getMinutes()).padStart(2, '0')
  const ss = String(date.getSeconds()).padStart(2, '0')
  return `${yyyy}/${mm}/${dd} ${hh}:${min}:${ss}`
}

export function createUid(): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return crypto.randomUUID()
  }
  return `uid_${Date.now()}_${Math.random().toString(36).slice(2, 9)}`
}

/**
 * 自動入力フラグが有効な行について，1曲目を「音先」，2曲目以降を「連続」へ再計算します．
 */
export function recalculateAutoTriggers(items: EditableSetlistItem[]): EditableSetlistItem[] {
  return items.map((item, idx) => {
    if (!item.autoTrigger) return item
    return {
      ...item,
      triggerType: idx === 0 ? '音先' : '連続'
    }
  })
}

export function getTodayIsoDate(): string {
  const now = new Date()
  const yyyy = now.getFullYear()
  const mm = String(now.getMonth() + 1).padStart(2, '0')
  const dd = String(now.getDate()).padStart(2, '0')
  return `${yyyy}-${mm}-${dd}`
}
