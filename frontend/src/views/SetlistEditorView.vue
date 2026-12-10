<script setup lang="ts">
import { computed, onMounted, reactive, ref, watch } from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'
import { api } from '@/api/client'
import type { EditableSetlistItem, Song } from '@/types/models'
import {
  createUid,
  getTodayIsoDate,
  isValidTimeText,
  normalizeTimeText,
  recalculateAutoTriggers,
  sumItemTimes
} from '@/utils/setlist'

const route = useRoute()
const router = useRouter()

const editingId = computed(() => {
  const raw = route.params.id
  if (!raw) return null
  const num = Number(raw)
  return Number.isFinite(num) && num > 0 ? num : null
})

const isEditMode = computed(() => editingId.value !== null)

const basicForm = reactive({
  eventName: '',
  venue: '',
  eventDate: getTodayIsoDate(),
  performanceDuration: '',
  artistName: 'ゆあどーる',
  memberCount: '4人',
  micCount: '4本',
  notes: ''
})

const oneTimeForm = reactive({
  title: '',
  timeText: '',
  track: '1',
  audioRequest: '',
  lightingRequest: ''
})

const songs = ref<Song[]>([])
const songSearch = ref('')
const items = ref<EditableSetlistItem[]>([])

const loading = ref(true)
const saving = ref(false)
const errorMessage = ref('')
const oneTimeError = ref('')

const filteredSongs = computed(() => {
  const kw = songSearch.value.trim().toLowerCase()
  if (!kw) return songs.value
  return songs.value.filter((s) => s.title.toLowerCase().includes(kw))
})

const totalTimeText = computed(() => sumItemTimes(items.value))

async function loadInitialData() {
  loading.value = true
  errorMessage.value = ''

  try {
    const [songList, settings] = await Promise.all([api.getSongs(), api.getSettings()])
    songs.value = songList

    if (editingId.value !== null) {
      const detail = await api.getSetlist(editingId.value)
      basicForm.eventName = detail.eventName
      basicForm.venue = detail.venue
      basicForm.eventDate = detail.eventDate
      basicForm.performanceDuration = detail.performanceDuration
      basicForm.artistName = detail.artistName
      basicForm.memberCount = detail.memberCount
      basicForm.micCount = detail.micCount
      basicForm.notes = detail.notes

      items.value = detail.items.map((item, idx) => {
        const expectedAuto = idx === 0 ? '音先' : '連続'
        return {
          uid: createUid(),
          songId: item.songId,
          title: item.title,
          timeText: item.timeText,
          track: item.track,
          triggerType: item.triggerType,
          audioRequest: item.audioRequest,
          lightingRequest: item.lightingRequest,
          autoTrigger: item.triggerType === expectedAuto
        }
      })
    } else {
      basicForm.eventName = ''
      basicForm.venue = ''
      basicForm.eventDate = getTodayIsoDate()
      basicForm.performanceDuration = ''
      basicForm.artistName = settings.defaultArtistName
      basicForm.memberCount = settings.defaultMemberCount
      basicForm.micCount = settings.defaultMicCount
      basicForm.notes = settings.defaultNotes
      items.value = []
    }
  } catch (err) {
    errorMessage.value = err instanceof Error ? err.message : 'データの読み込みに失敗しました．'
  } finally {
    loading.value = false
  }
}

function addPresetSong(song: Song) {
  const isFirst = items.value.length === 0
  const next: EditableSetlistItem = {
    uid: createUid(),
    songId: song.id,
    title: song.title,
    timeText: song.timeText,
    track: '1',
    triggerType: isFirst ? '音先' : '連続',
    audioRequest: song.audioRequest,
    lightingRequest: song.lightingRequest,
    autoTrigger: true
  }
  items.value = recalculateAutoTriggers([...items.value, next])
}

function addOneTimeSong() {
  oneTimeError.value = ''

  if (!oneTimeForm.title.trim()) {
    oneTimeError.value = '限定曲のタイトルを入力してください．'
    return
  }
  if (!isValidTimeText(oneTimeForm.timeText)) {
    oneTimeError.value = '限定曲のTIMEは mm:ss 形式 (例: 03:45) で入力してください．'
    return
  }

  const isFirst = items.value.length === 0
  const next: EditableSetlistItem = {
    uid: createUid(),
    songId: null,
    title: oneTimeForm.title.trim(),
    timeText: normalizeTimeText(oneTimeForm.timeText),
    track: oneTimeForm.track.trim() || '1',
    triggerType: isFirst ? '音先' : '連続',
    audioRequest: oneTimeForm.audioRequest.trim(),
    lightingRequest: oneTimeForm.lightingRequest.trim(),
    autoTrigger: true
  }

  items.value = recalculateAutoTriggers([...items.value, next])
  oneTimeForm.title = ''
  oneTimeForm.timeText = ''
  oneTimeForm.track = '1'
  oneTimeForm.audioRequest = ''
  oneTimeForm.lightingRequest = ''
}

function moveItem(index: number, delta: number) {
  const target = index + delta
  if (target < 0 || target >= items.value.length) return
  const next = [...items.value]
  const [moved] = next.splice(index, 1)
  next.splice(target, 0, moved)
  items.value = recalculateAutoTriggers(next)
}

function removeItem(index: number) {
  const next = items.value.filter((_, idx) => idx !== index)
  items.value = recalculateAutoTriggers(next)
}

function onTriggerInput(item: EditableSetlistItem) {
  item.autoTrigger = false
}

async function submitSetlist() {
  errorMessage.value = ''

  if (!basicForm.eventName.trim()) {
    errorMessage.value = 'イベント名を入力してください．'
    return
  }
  if (!basicForm.venue.trim()) {
    errorMessage.value = '会場を入力してください．'
    return
  }
  if (!basicForm.eventDate) {
    errorMessage.value = '出演日を選択してください．'
    return
  }
  if (!basicForm.performanceDuration.trim()) {
    errorMessage.value = '演奏時間を入力してください．'
    return
  }
  if (!basicForm.artistName.trim()) {
    errorMessage.value = 'アーティスト名を入力してください．'
    return
  }
  if (!basicForm.memberCount.trim()) {
    errorMessage.value = 'メンバー数を入力してください．'
    return
  }
  if (!basicForm.micCount.trim()) {
    errorMessage.value = 'マイク本数を入力してください．'
    return
  }
  if (items.value.length === 0) {
    errorMessage.value = 'セトリに1曲以上追加してください．'
    return
  }

  for (let i = 0; i < items.value.length; i++) {
    const row = items.value[i]
    if (!row.title.trim()) {
      errorMessage.value = `${i + 1}曲目のタイトルを入力してください．`
      return
    }
    if (!isValidTimeText(row.timeText)) {
      errorMessage.value = `${i + 1}曲目のTIMEは mm:ss 形式で入力してください．`
      return
    }
  }

  const payload = {
    eventName: basicForm.eventName.trim(),
    venue: basicForm.venue.trim(),
    eventDate: basicForm.eventDate,
    performanceDuration: basicForm.performanceDuration.trim(),
    artistName: basicForm.artistName.trim(),
    memberCount: basicForm.memberCount.trim(),
    micCount: basicForm.micCount.trim(),
    notes: basicForm.notes.trim(),
    items: items.value.map((row) => ({
      songId: row.songId,
      title: row.title.trim(),
      timeText: normalizeTimeText(row.timeText),
      track: row.track.trim() || '1',
      triggerType: row.triggerType.trim(),
      audioRequest: row.audioRequest.trim(),
      lightingRequest: row.lightingRequest.trim()
    }))
  }

  saving.value = true
  try {
    const saved =
      editingId.value !== null
        ? await api.updateSetlist(editingId.value, payload)
        : await api.createSetlist(payload)
    await router.push(`/setlists/${saved.id}/preview`)
  } catch (err) {
    errorMessage.value = err instanceof Error ? err.message : 'セトリの保存に失敗しました．'
  } finally {
    saving.value = false
  }
}

onMounted(loadInitialData)
watch(() => route.params.id, loadInitialData)
</script>

<template>
  <div>
    <h1 class="page-title">{{ isEditMode ? 'セットリスト編集' : 'セットリスト作成' }}</h1>

    <div v-if="loading" class="card empty-state">読み込み中...</div>

    <template v-else>
      <div v-if="errorMessage" class="alert alert-error">{{ errorMessage }}</div>

      <!-- 1. 公演基本情報 -->
      <section class="card">
        <h2 class="section-title">1. 公演基本情報</h2>
        <div class="form-grid">
          <div class="field full">
            <label for="ev-name">イベント名<span class="required-mark">*</span></label>
            <input
              id="ev-name"
              v-model="basicForm.eventName"
              type="text"
              class="input"
              placeholder="例: 『 Live A.b.M Vol.4-Spellbound Halloween Party SP』"
            />
          </div>

          <div class="field">
            <label for="ev-venue">会場<span class="required-mark">*</span></label>
            <input
              id="ev-venue"
              v-model="basicForm.venue"
              type="text"
              class="input"
              placeholder="例: 秋葉原シンフォニア"
            />
          </div>

          <div class="field">
            <label for="ev-date">出演日<span class="required-mark">*</span></label>
            <input id="ev-date" v-model="basicForm.eventDate" type="date" class="input" />
          </div>

          <div class="field">
            <label for="ev-duration">演奏時間<span class="required-mark">*</span></label>
            <input
              id="ev-duration"
              v-model="basicForm.performanceDuration"
              type="text"
              class="input"
              placeholder="例: 15分"
            />
          </div>

          <div class="field">
            <label for="ev-artist">アーティスト名<span class="required-mark">*</span></label>
            <input id="ev-artist" v-model="basicForm.artistName" type="text" class="input" />
          </div>

          <div class="field">
            <label for="ev-members">メンバー数 (デフォルト変更可)<span class="required-mark">*</span></label>
            <input id="ev-members" v-model="basicForm.memberCount" type="text" class="input" />
          </div>

          <div class="field">
            <label for="ev-mics">マイク本数 (デフォルト変更可)<span class="required-mark">*</span></label>
            <input id="ev-mics" v-model="basicForm.micCount" type="text" class="input" />
          </div>

          <div class="field full">
            <label for="ev-notes">その他・要望等 (デフォルト変更可)</label>
            <textarea id="ev-notes" v-model="basicForm.notes" class="textarea" rows="3" />
          </div>
        </div>
      </section>

      <!-- 2. 曲の追加 (持ち曲リスト選択 + 当日限定曲フォーム) -->
      <section class="card">
        <h2 class="section-title">2. 曲の追加</h2>
        <div class="add-split">
          <!-- 左: 持ち曲リスト (曲名のみ) -->
          <div class="preset-panel">
            <div class="panel-head">
              <h3>持ち曲リストから選択 (曲順にクリック)</h3>
              <RouterLink to="/songs/new" class="mini-link">+ 持ち曲マスタ登録</RouterLink>
            </div>
            <input
              v-model="songSearch"
              type="search"
              class="input search-box"
              placeholder="曲名で絞り込み"
            />
            <div v-if="songs.length === 0" class="empty-box">
              持ち曲が未登録です．「+ 持ち曲マスタ登録」から先に登録できます．
            </div>
            <div v-else-if="filteredSongs.length === 0" class="empty-box">
              一致する持ち曲がありません．
            </div>
            <div v-else class="song-chip-list">
              <button
                v-for="song in filteredSongs"
                :key="song.id"
                type="button"
                class="song-pick-btn"
                @click="addPresetSong(song)"
              >
                <span class="plus-badge">+</span>
                <span>{{ song.title }}</span>
              </button>
            </div>
          </div>

          <!-- 右: その日限定曲の追加 -->
          <div class="onetime-panel">
            <h3>その日にしか使わない曲を追加 (マスタには保存しません)</h3>
            <div v-if="oneTimeError" class="alert alert-error">{{ oneTimeError }}</div>
            <div class="form-grid">
              <div class="field">
                <label for="ot-title">タイトル<span class="required-mark">*</span></label>
                <input
                  id="ot-title"
                  v-model="oneTimeForm.title"
                  type="text"
                  class="input"
                  placeholder="例: コラボ曲"
                />
              </div>

              <div class="field">
                <label for="ot-time">TIME (mm:ss)<span class="required-mark">*</span></label>
                <input
                  id="ot-time"
                  v-model="oneTimeForm.timeText"
                  type="text"
                  class="input"
                  placeholder="例: 03:45"
                />
              </div>

              <div class="field">
                <label for="ot-track">track</label>
                <input id="ot-track" v-model="oneTimeForm.track" type="text" class="input" placeholder="1" />
              </div>

              <div class="field full">
                <label for="ot-audio">音響への要望</label>
                <textarea id="ot-audio" v-model="oneTimeForm.audioRequest" class="textarea" rows="2" />
              </div>

              <div class="field full">
                <label for="ot-lighting">照明への要望</label>
                <textarea id="ot-lighting" v-model="oneTimeForm.lightingRequest" class="textarea" rows="2" />
              </div>
            </div>
            <button type="button" class="btn btn-danger full-btn" @click="addOneTimeSong">
              ⊕ 曲追加 (当日のセトリのみへ追加)
            </button>
          </div>
        </div>
      </section>

      <!-- 3. 選択済みセトリ一覧・編集 -->
      <section class="card">
        <div class="list-head">
          <h2 class="section-title">3. 曲順リスト (当セトリ内で直接編集可能)</h2>
          <div class="total-time-badge">合計 TIME: {{ totalTimeText }} ({{ items.length }}項目)</div>
        </div>

        <div class="notice-bar">
          リスト順 (MC，SE等込み) に追加してください．同じ曲を複数回選ぶこともでき，この表での編集は持ち曲マスタを変更しません．
        </div>

        <datalist id="trigger-presets">
          <option value="音先" />
          <option value="連続" />
          <option value="板付" />
          <option value="MC後" />
          <option value="暗転先" />
        </datalist>

        <div v-if="items.length === 0" class="empty-box">
          まだ曲が選択されていません．上の「持ち曲リスト」または「その日にしか使わない曲」から追加してください．
        </div>

        <div v-else class="table-wrap">
          <table class="setlist-edit-table">
            <thead>
              <tr>
                <th>#</th>
                <th>タイトル</th>
                <th>TIME</th>
                <th>track</th>
                <th>キッカケ</th>
                <th>音響への要望</th>
                <th>照明への要望</th>
                <th>操作</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="(row, index) in items" :key="row.uid">
                <td class="num-cell">{{ index + 1 }}</td>
                <td>
                  <input v-model="row.title" type="text" class="input" />
                  <span v-if="row.songId === null" class="badge-onetime">当日限定</span>
                </td>
                <td>
                  <input v-model="row.timeText" type="text" class="input time-col" placeholder="04:06" />
                </td>
                <td>
                  <input v-model="row.track" type="text" class="input track-col" />
                </td>
                <td>
                  <input
                    v-model="row.triggerType"
                    type="text"
                    list="trigger-presets"
                    class="input trigger-col"
                    @input="onTriggerInput(row)"
                  />
                </td>
                <td>
                  <textarea v-model="row.audioRequest" class="textarea req-col" rows="2" />
                </td>
                <td>
                  <textarea v-model="row.lightingRequest" class="textarea req-col" rows="2" />
                </td>
                <td class="row-actions">
                  <button
                    type="button"
                    class="btn btn-outline btn-sm"
                    :disabled="index === 0"
                    title="上へ"
                    @click="moveItem(index, -1)"
                  >
                    ↑
                  </button>
                  <button
                    type="button"
                    class="btn btn-outline btn-sm"
                    :disabled="index === items.length - 1"
                    title="下へ"
                    @click="moveItem(index, 1)"
                  >
                    ↓
                  </button>
                  <button
                    type="button"
                    class="btn btn-danger btn-sm"
                    title="削除"
                    @click="removeItem(index)"
                  >
                    ×
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>

        <div class="bottom-actions">
          <RouterLink to="/" class="btn btn-outline">← メインへ戻る</RouterLink>
          <button type="button" class="btn btn-primary" :disabled="saving" @click="submitSetlist">
            ✓ 作成して出力画面へ
          </button>
        </div>
      </section>
    </template>
  </div>
</template>

<style scoped>
.add-split {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 20px;
}

@media (max-width: 860px) {
  .add-split {
    grid-template-columns: 1fr;
  }
}

.preset-panel,
.onetime-panel {
  border: 1px solid #cbd5e1;
  border-radius: 8px;
  padding: 14px;
  background: #f8fafc;
}

.panel-head {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 8px;
  margin-bottom: 10px;
}

.panel-head h3,
.onetime-panel h3 {
  margin: 0 0 10px;
  font-size: 0.98rem;
  color: #0f172a;
}

.panel-head h3 {
  margin-bottom: 0;
}

.mini-link {
  font-size: 0.82rem;
  color: #2563eb;
  font-weight: 700;
  white-space: nowrap;
}

.search-box {
  margin-bottom: 10px;
}

.song-chip-list {
  display: flex;
  flex-direction: column;
  gap: 6px;
  max-height: 310px;
  overflow-y: auto;
  padding-right: 4px;
}

.song-pick-btn {
  display: flex;
  align-items: center;
  gap: 8px;
  width: 100%;
  padding: 8px 10px;
  background: #ffffff;
  border: 1px solid #94a3b8;
  border-radius: 6px;
  cursor: pointer;
  text-align: left;
  font-weight: 600;
  color: #1e293b;
  transition: background-color 0.12s, border-color 0.12s;
}

.song-pick-btn:hover {
  background: #e0f2fe;
  border-color: #0284c7;
}

.plus-badge {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 22px;
  height: 22px;
  border-radius: 999px;
  background: #dc4c46;
  color: #ffffff;
  font-weight: 700;
  flex-shrink: 0;
}

.full-btn {
  width: 100%;
  margin-top: 12px;
}

.list-head {
  display: flex;
  flex-wrap: wrap;
  justify-content: space-between;
  align-items: center;
  gap: 10px;
  margin-bottom: 10px;
}

.list-head .section-title {
  margin-bottom: 0;
}

.total-time-badge {
  background: #1e293b;
  color: #ffffff;
  padding: 5px 12px;
  border-radius: 999px;
  font-size: 0.9rem;
  font-weight: 700;
}

.table-wrap {
  overflow-x: auto;
}

.setlist-edit-table {
  width: 100%;
  border-collapse: collapse;
  font-size: 0.88rem;
}

.setlist-edit-table th,
.setlist-edit-table td {
  border: 1px solid #cbd5e1;
  padding: 6px;
  vertical-align: top;
}

.setlist-edit-table th {
  background: #b8bdf6;
  color: #111827;
  text-align: center;
  white-space: nowrap;
}

.num-cell {
  text-align: center;
  font-weight: 700;
  width: 34px;
  vertical-align: middle !important;
}

.time-col {
  width: 78px;
}

.track-col {
  width: 60px;
}

.trigger-col {
  width: 96px;
}

.req-col {
  min-width: 170px;
}

.badge-onetime {
  display: inline-block;
  margin-top: 4px;
  padding: 1px 6px;
  border-radius: 4px;
  background: #fef08a;
  color: #854d0e;
  font-size: 0.72rem;
  font-weight: 700;
}

.row-actions {
  display: flex;
  gap: 4px;
  white-space: nowrap;
}

.bottom-actions {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 12px;
  margin-top: 16px;
}

.empty-box,
.empty-state {
  padding: 18px;
  text-align: center;
  color: #64748b;
  background: #ffffff;
  border: 1px dashed #cbd5e1;
  border-radius: 6px;
}
</style>
