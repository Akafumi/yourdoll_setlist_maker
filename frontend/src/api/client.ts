import type {
  AppSettings,
  AppSettingsUpdatePayload,
  SetlistDetail,
  SetlistSummary,
  SetlistUpsertPayload,
  Song,
  SongUpsertPayload
} from '@/types/models'

export class ApiError extends Error {
  status: number
  details: string[]

  constructor(message: string, status: number, details: string[] = []) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.details = details
  }
}

async function requestJson<T>(url: string, init?: RequestInit): Promise<T> {
  const response = await fetch(url, {
    headers: {
      'Content-Type': 'application/json',
      ...(init?.headers ?? {})
    },
    ...init
  })

  if (!response.ok) {
    let message = `APIエラー (${response.status})`
    const details: string[] = []
    try {
      const data = await response.json()
      if (data?.title) {
        message = data.title
      }
      if (data?.errors && typeof data.errors === 'object') {
        for (const messages of Object.values(data.errors)) {
          if (Array.isArray(messages)) {
            for (const msg of messages) {
              details.push(String(msg))
            }
          }
        }
      } else if (data?.detail) {
        details.push(String(data.detail))
      }
    } catch {
      // JSONでないエラー応答は無視
    }
    throw new ApiError(details[0] ?? message, response.status, details)
  }

  if (response.status === 204) {
    return undefined as T
  }

  return (await response.json()) as T
}

export const api = {
  getSongs(query = ''): Promise<Song[]> {
    const qs = query.trim() ? `?q=${encodeURIComponent(query.trim())}` : ''
    return requestJson<Song[]>(`/api/songs${qs}`)
  },
  getSong(id: number): Promise<Song> {
    return requestJson<Song>(`/api/songs/${id}`)
  },
  createSong(payload: SongUpsertPayload): Promise<Song> {
    return requestJson<Song>('/api/songs', {
      method: 'POST',
      body: JSON.stringify(payload)
    })
  },
  updateSong(id: number, payload: SongUpsertPayload): Promise<Song> {
    return requestJson<Song>(`/api/songs/${id}`, {
      method: 'PUT',
      body: JSON.stringify(payload)
    })
  },
  deleteSong(id: number): Promise<void> {
    return requestJson<void>(`/api/songs/${id}`, {
      method: 'DELETE'
    })
  },
  getSettings(): Promise<AppSettings> {
    return requestJson<AppSettings>('/api/settings')
  },
  updateSettings(payload: AppSettingsUpdatePayload): Promise<AppSettings> {
    return requestJson<AppSettings>('/api/settings', {
      method: 'PUT',
      body: JSON.stringify(payload)
    })
  },
  getSetlists(): Promise<SetlistSummary[]> {
    return requestJson<SetlistSummary[]>('/api/setlists')
  },
  getSetlist(id: number): Promise<SetlistDetail> {
    return requestJson<SetlistDetail>(`/api/setlists/${id}`)
  },
  createSetlist(payload: SetlistUpsertPayload): Promise<SetlistDetail> {
    return requestJson<SetlistDetail>('/api/setlists', {
      method: 'POST',
      body: JSON.stringify(payload)
    })
  },
  updateSetlist(id: number, payload: SetlistUpsertPayload): Promise<SetlistDetail> {
    return requestJson<SetlistDetail>(`/api/setlists/${id}`, {
      method: 'PUT',
      body: JSON.stringify(payload)
    })
  },
  deleteSetlist(id: number): Promise<void> {
    return requestJson<void>(`/api/setlists/${id}`, {
      method: 'DELETE'
    })
  },
  duplicateSetlist(id: number): Promise<SetlistDetail> {
    return requestJson<SetlistDetail>(`/api/setlists/${id}/duplicate`, {
      method: 'POST'
    })
  }
}
