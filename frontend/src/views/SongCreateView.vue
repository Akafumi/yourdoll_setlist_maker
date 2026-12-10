<script setup lang="ts">
import { reactive, ref } from 'vue'
import { RouterLink, useRouter } from 'vue-router'
import { api } from '@/api/client'
import { isValidTimeText, normalizeTimeText } from '@/utils/setlist'

const router = useRouter()

const form = reactive({
  title: '',
  timeText: '',
  audioRequest: '',
  lightingRequest: ''
})

const saving = ref(false)
const errorMessage = ref('')
const successMessage = ref('')

function resetForm() {
  form.title = ''
  form.timeText = ''
  form.audioRequest = ''
  form.lightingRequest = ''
}

async function submit(continueAdding: boolean) {
  errorMessage.value = ''
  successMessage.value = ''

  if (!form.title.trim()) {
    errorMessage.value = 'タイトルを入力してください．'
    return
  }
  if (!isValidTimeText(form.timeText)) {
    errorMessage.value = 'TIMEは mm:ss 形式 (例: 04:06) で入力してください．'
    return
  }

  saving.value = true
  try {
    const created = await api.createSong({
      title: form.title.trim(),
      timeText: normalizeTimeText(form.timeText),
      audioRequest: form.audioRequest.trim(),
      lightingRequest: form.lightingRequest.trim()
    })

    if (continueAdding) {
      resetForm()
      successMessage.value = `「${created.title}」を持ち曲リストに追加しました．`
    } else {
      await router.push('/songs')
    }
  } catch (err) {
    errorMessage.value = err instanceof Error ? err.message : '持ち曲の登録に失敗しました．'
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div>
    <h1 class="page-title">持ち曲 (デフォルト曲) 追加</h1>

    <section class="card">
      <div class="notice-bar">
        持ち曲や定番の SE・MC をテンプレート登録します．セトリ作成画面から曲名を選ぶだけで使えるようになります．
      </div>

      <div v-if="errorMessage" class="alert alert-error">{{ errorMessage }}</div>
      <div v-if="successMessage" class="alert alert-success">{{ successMessage }}</div>

      <form class="form-grid" @submit.prevent="submit(true)">
        <div class="field">
          <label for="song-title">タイトル<span class="required-mark">*</span></label>
          <input
            id="song-title"
            v-model="form.title"
            type="text"
            class="input"
            placeholder="例: 放課後オレンジサイン"
            required
          />
        </div>

        <div class="field">
          <label for="song-time">TIME (mm:ss)<span class="required-mark">*</span></label>
          <input
            id="song-time"
            v-model="form.timeText"
            type="text"
            class="input"
            placeholder="例: 04:06"
            required
          />
        </div>

        <div class="field full">
          <label for="song-audio">音響への要望</label>
          <textarea
            id="song-audio"
            v-model="form.audioRequest"
            class="textarea"
            placeholder="例: 返し大きめでお願いいたします！"
          />
        </div>

        <div class="field full">
          <label for="song-lighting">照明への要望</label>
          <textarea
            id="song-lighting"
            v-model="form.lightingRequest"
            class="textarea"
            placeholder="例: オレンジのエモい系"
          />
        </div>

        <div class="actions-row full">
          <RouterLink to="/" class="btn btn-outline">← メインへ戻る</RouterLink>
          <div class="right-actions">
            <button type="submit" class="btn btn-danger" :disabled="saving">
              + 追加して続けて登録
            </button>
            <button type="button" class="btn btn-primary" :disabled="saving" @click="submit(false)">
              ✓ 登録して一覧へ
            </button>
          </div>
        </div>
      </form>
    </section>
  </div>
</template>

<style scoped>
.actions-row {
  display: flex;
  flex-wrap: wrap;
  justify-content: space-between;
  align-items: center;
  gap: 10px;
  margin-top: 8px;
}

.right-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 10px;
}
</style>
