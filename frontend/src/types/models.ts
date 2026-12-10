export interface Song {
  id: number
  title: string
  timeText: string
  audioRequest: string
  lightingRequest: string
  createdAt: string
  updatedAt: string
}

export interface SongUpsertPayload {
  title: string
  timeText: string
  audioRequest: string
  lightingRequest: string
}

export interface AppSettings {
  defaultArtistName: string
  defaultMemberCount: string
  defaultMicCount: string
  defaultNotes: string
  updatedAt: string
}

export interface AppSettingsUpdatePayload {
  defaultArtistName: string
  defaultMemberCount: string
  defaultMicCount: string
  defaultNotes: string
}

export interface SetlistItemDto {
  id: number
  sortOrder: number
  songId: number | null
  title: string
  timeText: string
  track: string
  triggerType: string
  audioRequest: string
  lightingRequest: string
}

export interface SetlistSummary {
  id: number
  eventName: string
  venue: string
  eventDate: string
  performanceDuration: string
  artistName: string
  itemCount: number
  updatedAt: string
}

export interface SetlistDetail {
  id: number
  eventName: string
  venue: string
  eventDate: string
  performanceDuration: string
  artistName: string
  memberCount: string
  micCount: string
  notes: string
  createdAt: string
  updatedAt: string
  items: SetlistItemDto[]
}

export interface SetlistItemPayload {
  songId: number | null
  title: string
  timeText: string
  track: string
  triggerType: string
  audioRequest: string
  lightingRequest: string
}

export interface SetlistUpsertPayload {
  eventName: string
  venue: string
  eventDate: string
  performanceDuration: string
  artistName: string
  memberCount: string
  micCount: string
  notes: string
  items: SetlistItemPayload[]
}

export interface EditableSetlistItem {
  uid: string
  songId: number | null
  title: string
  timeText: string
  track: string
  triggerType: string
  audioRequest: string
  lightingRequest: string
  autoTrigger: boolean
}
