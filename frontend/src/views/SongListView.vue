<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { RouterLink } from 'vue-router'
import { api } from '@/api/client'
import type { Song } from '@/types/models'
import { isValidTimeText, normalizeTimeText } from '@/utils/setlist'

const songs = ref<Song[]>([])
const keyword = ref('')
const loading = ref(true)
const errorMessage = ref('')
const successMessage = ref('')

const editingId = ref<number | null>(null)
const editForm = reactive({
  title: '',
  timeText: '',
  audioRequest: '',
  lightingRequest: ''
})
const savingEdit = ref(false)

async function loadSongs() {
  loading.value = true
  errorMessage.value = ''
  try {
    songs.value = await api.getSongs(keyword.value)
  } catch (err) {
    errorMessage.value = err instanceof Error ? err.message : '持ち曲一覧の取得に失敗しました．'
  } finally {
    loading.value = false
  }
}

function startEdit(song: Song) {
  editingId.value = song.id
  editForm.title = song.title
  editForm.timeText = song.timeText
  editForm.audioRequest = song.audioRequest
  editForm.lightingRequest = song.lightingRequest
  errorMessage.value = ''
  successMessage.value = ''
}

function cancelEdit() {
  editingId.value = null
}

async function saveEdit(id: number) {
  errorMessage.value = ''
  successMessage.value = ''

  if (!editForm.title.trim()) {
    errorMessage.value = 'タイトルを入力してください．'
    return
  }
  if (!isValidTimeText(editForm.timeText)) {
    errorMessage.value = 'TIMEは mm:ss 形式 (例: 04:06) で入力してください．'
    return
  }

  savingEdit.value = true
  try {
    const updated = await api.updateSong(id, {
      title: editForm.title.trim(),
      timeText: normalizeTimeText(editForm.timeText),
      audioRequest: editForm.audioRequest.trim(),
      lightingRequest: editForm.lightingRequest.trim()
    })
    songs.value = songs.value.map((s) => (s.id === id ? updated : s))
    editingId.value = null
    successMessage.value = `「${updated.title}」を更新しました．`
  } catch (err) {
    errorMessage.value = err instanceof Error ? err.message : '持ち曲の更新に失敗しました．'
  } finally {
    savingEdit.value = false
  }
}

async function deleteSong(song: Song) {
  if (!window.confirm(`「${song.title}」を持ち曲リストから削除しますか？\n(既に作成した過去セトリには影響しません)`)) {
    return
  }
  errorMessage.value = ''
  successMessage.value = ''
  try {
    await api.deleteSong(song.id)
    songs.value = songs.value.filter((s) => s.id !== song.id)
    if (editingId.value === song.id) {
      editingId.value = null
    }
    successMessage.value = `「${song.title}」を削除しました．`
  } catch (err) {
    errorMessage.value = err instanceof Error ? err.message : '持ち曲の削除に失敗しました．'
  }
}

onMounted(loadSongs)
</script>

<template>
  <div>
    <h1 class="page-title">持ち曲 (デフォルト曲) リスト</h1>

    <section class="card">
      <div class="toolbar">
        <form class="search-form" @submit.prevent="loadSongs">
          <input
            v-model="keyword"
            type="search"
            class="input"
            placeholder="曲名・音響要望・照明要望で検索"
          />
          <button type="submit" class="btn btn-secondary btn-sm">検索</button>
          <button
            v-if="keyword"
            type="button"
            class="btn btn-outline btn-sm"
            @click="
              keyword = '';
              loadSongs();
            "
          >
            クリア
          </button>
        </form>
        <RouterLink to="/songs/new" class="btn btn-danger btn-sm">+ 新規持ち曲追加</RouterLink>
      </div>

      <div v-if="errorMessage" class="alert alert-error">{{ errorMessage }}</div>
      <div v-if="successMessage" class="alert alert-success">{{ successMessage }}</div>

      <div v-if="loading" class="empty-state">読み込み中...</div>
      <div v-else-if="songs.length === 0" class="empty-state">
        該当する持ち曲がありません．「+ 新規持ち曲追加」から登録してください．
      </div>

      <div v-else class="table-wrap">
        <table class="song-table">
          <thead>
            <tr>
              <th>タイトル</th>
              <th>TIME</th>
              <th>音響への要望</th>
              <th>照明への要望</th>
              <th>操作</th>
            </tr>
          </thead>
          <tbody>
            <template v-for="song in songs" :key="song.id">
              <tr v-if="editingId === song.id" class="editing-row">
                <td>
                  <input v-model="editForm.title" type="text" class="input" />
                </td>
                <td>
                  <input v-model="editForm.timeText" type="text" class="input time-input" placeholder="04:06" />
                </td>
                <td>
                  <textarea v-model="editForm.audioRequest" class="textarea" />
                </td>
                <td>
                  <textarea v-model="editForm.lightingRequest" class="textarea" />
                </td>
                <td class="actions-cell">
                  <button type="button" class="btn btn-primary btn-sm" :disabled="savingEdit" @click="saveEdit(song.id)">
                    保存
                  </button>
                  <button type="button" class="btn btn-outline btn-sm" @click="cancelEdit">
                    取消
                  </button>
                </td>
              </tr>
              <tr v-else>
                <td class="song-title-cell">{{ song.title }}</td>
                <td class="nowrap">{{ song.timeText }}</td>
                <td class="multiline">{{ song.audioRequest }}</td>
                <td class="multiline">{{ song.lightingRequest }}</td>
                <td class="actions-cell">
                  <button type="button" class="btn btn-outline btn-sm" @click="startEdit(song)">編集</button>
                  <button type="button" class="btn btn-danger btn-sm" @click="deleteSong(song)">削除</button>
                </td>
              </tr>
            </template>
          </tbody>
        </table>
      </div>
    </section>
  </div>
</template>

<style scoped>
.toolbar {
  display: flex;
  flex-wrap: wrap;
  justify-content: space-between;
  align-items: center;
  gap: 10px;
  margin-bottom: 14px;
}

.search-form {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
  flex: 1 1 320px;
  max-width: 520px;
}

.search-form .input {
  flex: 1 1 200px;
}

.table-wrap {
  overflow-x: auto;
}

.song-table {
  width: 100%;
  border-collapse: collapse;
  font-size: 0.92rem;
}

.song-table th,
.song-table td {
  border: 1px solid #cbd5e1;
  padding: 8px 10px;
  vertical-align: top;
}

.song-table th {
  background: #b8bdf6;
  color: #111827;
  text-align: left;
}

.song-title-cell {
  font-weight: 700;
}

.nowrap {
  white-space: nowrap;
}

.multiline {
  white-space: pre-wrap;
}

.time-input {
  width: 90px;
}

.editing-row {
  background: #f8fafc;
}

.actions-cell {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}

.empty-state {
  padding: 20px;
  text-align: center;
  color: #64748b;
}
</style>
