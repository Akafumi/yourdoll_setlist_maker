<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { RouterLink } from 'vue-router'
import { api } from '@/api/client'

const form = reactive({
  defaultArtistName: 'ゆあどーる',
  defaultMemberCount: '4人',
  defaultMicCount: '4本',
  defaultNotes: 'ゆあどーるです！\n本日はよろしくお願いいたします！'
})

const loading = ref(true)
const saving = ref(false)
const errorMessage = ref('')
const successMessage = ref('')

onMounted(async () => {
  loading.value = true
  try {
    const data = await api.getSettings()
    form.defaultArtistName = data.defaultArtistName
    form.defaultMemberCount = data.defaultMemberCount
    form.defaultMicCount = data.defaultMicCount
    form.defaultNotes = data.defaultNotes
  } catch (err) {
    errorMessage.value = err instanceof Error ? err.message : '設定の取得に失敗しました．'
  } finally {
    loading.value = false
  }
})

async function save() {
  errorMessage.value = ''
  successMessage.value = ''
  saving.value = true
  try {
    await api.updateSettings({
      defaultArtistName: form.defaultArtistName.trim(),
      defaultMemberCount: form.defaultMemberCount.trim(),
      defaultMicCount: form.defaultMicCount.trim(),
      defaultNotes: form.defaultNotes.trim()
    })
    successMessage.value = 'デフォルト設定を保存しました．新規セトリ作成時に自動入力されます．'
  } catch (err) {
    errorMessage.value = err instanceof Error ? err.message : '設定の保存に失敗しました．'
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div>
    <h1 class="page-title">デフォルト設定</h1>

    <section class="card">
      <div class="notice-bar">
        ここで設定した値は，新規セトリ作成画面を開いたときの初期値として自動入力されます (セトリごとに個別変更も可能です)．
      </div>

      <div v-if="errorMessage" class="alert alert-error">{{ errorMessage }}</div>
      <div v-if="successMessage" class="alert alert-success">{{ successMessage }}</div>

      <div v-if="loading" class="empty-state">読み込み中...</div>

      <form v-else class="form-grid" @submit.prevent="save">
        <div class="field">
          <label for="def-artist">デフォルトのアーティスト名<span class="required-mark">*</span></label>
          <input id="def-artist" v-model="form.defaultArtistName" type="text" class="input" required />
        </div>

        <div class="field">
          <label for="def-member">デフォルトのメンバー数<span class="required-mark">*</span></label>
          <input id="def-member" v-model="form.defaultMemberCount" type="text" class="input" required />
        </div>

        <div class="field">
          <label for="def-mic">デフォルトのマイク本数<span class="required-mark">*</span></label>
          <input id="def-mic" v-model="form.defaultMicCount" type="text" class="input" required />
        </div>

        <div class="field full">
          <label for="def-notes">デフォルトのその他・要望等</label>
          <textarea id="def-notes" v-model="form.defaultNotes" class="textarea" rows="4" />
        </div>

        <div class="actions-row full">
          <RouterLink to="/" class="btn btn-outline">← メインへ戻る</RouterLink>
          <button type="submit" class="btn btn-primary" :disabled="saving">✓ 設定を保存</button>
        </div>
      </form>
    </section>
  </div>
</template>

<style scoped>
.actions-row {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 10px;
  margin-top: 8px;
}

.empty-state {
  padding: 20px;
  text-align: center;
  color: #64748b;
}
</style>
