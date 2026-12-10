import { describe, expect, it } from 'vitest'
import {
  formatJapaneseDate,
  formatOutputTimestamp,
  isValidTimeText,
  normalizeTimeText,
  recalculateAutoTriggers,
  sumItemTimes
} from '@/utils/setlist'
import type { EditableSetlistItem } from '@/types/models'

describe('setlist utilities', () => {
  it('validates and normalizes mm:ss time strings', () => {
    expect(isValidTimeText('04:06')).toBe(true)
    expect(isValidTimeText('4:06')).toBe(true)
    expect(isValidTimeText('04:60')).toBe(false)
    expect(isValidTimeText('abc')).toBe(false)
    expect(normalizeTimeText('4:06')).toBe('04:06')
  })

  it('sums item times accurately', () => {
    const total = sumItemTimes([
      { timeText: '00:44' },
      { timeText: '03:28' },
      { timeText: '03:33' },
      { timeText: '04:06' },
      { timeText: '01:00' }
    ])
    expect(total).toBe('12:51')
  })

  it('formats ISO date to Japanese display format', () => {
    expect(formatJapaneseDate('2026-10-17')).toBe('2026年10月17日')
    expect(formatJapaneseDate('2026-12-09')).toBe('2026年12月09日')
    expect(formatJapaneseDate('2026-01-05')).toBe('2026年01月05日')
  })

  it('formats output timestamp', () => {
    const dt = new Date(2026, 9, 16, 23, 49, 0)
    expect(formatOutputTimestamp(dt)).toBe('2026/10/16 23:49:00')
  })

  it('recalculates triggers only for autoTrigger rows', () => {
    const items: EditableSetlistItem[] = [
      {
        uid: '1',
        songId: 1,
        title: '曲A',
        timeText: '03:00',
        track: '1',
        triggerType: '連続',
        audioRequest: '',
        lightingRequest: '',
        autoTrigger: true
      },
      {
        uid: '2',
        songId: 2,
        title: '曲B',
        timeText: '03:30',
        track: '1',
        triggerType: '板付',
        audioRequest: '',
        lightingRequest: '',
        autoTrigger: false
      },
      {
        uid: '3',
        songId: 3,
        title: '曲C',
        timeText: '04:00',
        track: '1',
        triggerType: '音先',
        audioRequest: '',
        lightingRequest: '',
        autoTrigger: true
      }
    ]

    const updated = recalculateAutoTriggers(items)
    expect(updated[0].triggerType).toBe('音先')
    expect(updated[1].triggerType).toBe('板付')
    expect(updated[2].triggerType).toBe('連続')
  })
})
