<script setup lang="ts">
import { computed, nextTick, onMounted, ref, watch } from 'vue'
import { RouterLink, useRoute } from 'vue-router'
import { toPng } from 'html-to-image'
import { api } from '@/api/client'
import type { SetlistDetail } from '@/types/models'
import { formatJapaneseDate, formatOutputTimestamp } from '@/utils/setlist'

const route = useRoute()

const setlist = ref<SetlistDetail | null>(null)
const loading = ref(true)
const exportingPng = ref(false)
const errorMessage = ref('')
const outputTimestamp = ref(formatOutputTimestamp(new Date()))
const sheetRef = ref<HTMLElement | null>(null)

const setlistId = computed(() => Number(route.params.id))

const densityClass = computed(() => {
  const count = setlist.value?.items.length ?? 0
  if (count >= 12) return 'dense-lg'
  if (count >= 8) return 'dense-md'
  return ''
})

async function loadSetlist() {
  loading.value = true
  errorMessage.value = ''
  outputTimestamp.value = formatOutputTimestamp(new Date())

  try {
    setlist.value = await api.getSetlist(setlistId.value)
  } catch (err) {
    errorMessage.value = err instanceof Error ? err.message : 'セトリの取得に失敗しました．'
  } finally {
    loading.value = false
  }
}

function handlePrint() {
  outputTimestamp.value = formatOutputTimestamp(new Date())
  window.print()
}

async function handleDownloadPng() {
  if (!sheetRef.value || !setlist.value) return
  outputTimestamp.value = formatOutputTimestamp(new Date())
  exportingPng.value = true
  errorMessage.value = ''

  try {
    await nextTick()
    if (document.fonts?.ready) {
      await document.fonts.ready
    }

    const sheetEl = sheetRef.value
    const rect = sheetEl.getBoundingClientRect()
    const width = Math.ceil(Math.max(sheetEl.scrollWidth, sheetEl.offsetWidth, rect.width))
    const height = Math.ceil(Math.max(sheetEl.scrollHeight, sheetEl.offsetHeight, rect.height))

    const dataUrl = await toPng(sheetEl, {
      cacheBust: true,
      pixelRatio: 2,
      backgroundColor: '#ffffff',
      width,
      height,
      canvasWidth: width,
      canvasHeight: height,
      style: {
        margin: '0',
        boxShadow: 'none'
      }
    })

    const safeEvent = setlist.value.eventName.replace(/[\\/:*?"<>|]/g, '_').slice(0, 40) || 'setlist'
    const link = document.createElement('a')
    link.download = `${setlist.value.eventDate}_${safeEvent}.png`
    link.href = dataUrl
    link.click()
  } catch (err) {
    errorMessage.value = err instanceof Error ? err.message : 'PNG画像の生成に失敗しました．'
  } finally {
    exportingPng.value = false
  }
}

onMounted(loadSetlist)
watch(() => route.params.id, loadSetlist)
</script>

<template>
  <div>
    <div class="action-bar no-print">
      <div class="left-btns">
        <RouterLink :to="`/setlists/${setlistId}/edit`" class="btn btn-outline">← 編集に戻る</RouterLink>
        <RouterLink to="/" class="btn btn-outline">メインへ戻る</RouterLink>
      </div>
      <div class="right-btns">
        <button type="button" class="btn btn-secondary" :disabled="!setlist || exportingPng" @click="handleDownloadPng">
          {{ exportingPng ? '画像生成中...' : 'PNG画像をダウンロード' }}
        </button>
        <button type="button" class="btn btn-primary" :disabled="!setlist" @click="handlePrint">
          A4で印刷 / PDF保存
        </button>
      </div>
    </div>

    <div v-if="errorMessage" class="alert alert-error no-print">{{ errorMessage }}</div>
    <div v-if="loading" class="card empty-state no-print">読み込み中...</div>

    <div v-else-if="setlist" class="sheet-scroll-wrap">
      <div class="sheet-frame">
        <article ref="sheetRef" class="sheet-paper" :class="densityClass">
        <h1 class="sheet-heading">SET LIST</h1>

        <!-- 基本情報テーブル -->
        <table class="meta-table">
          <colgroup>
            <col style="width: 17%" />
            <col style="width: 16%" />
            <col style="width: 17%" />
            <col style="width: 17%" />
            <col style="width: 16%" />
            <col style="width: 17%" />
          </colgroup>
          <tbody>
            <tr>
              <th>イベント名</th>
              <td colspan="5" class="event-name-cell">{{ setlist.eventName }}</td>
            </tr>
            <tr>
              <th>会場</th>
              <td colspan="2">{{ setlist.venue }}</td>
              <th>出演日</th>
              <td colspan="2">{{ formatJapaneseDate(setlist.eventDate) }}</td>
            </tr>
            <tr>
              <th>アーティスト名</th>
              <td colspan="5" class="artist-name-cell">{{ setlist.artistName }}</td>
            </tr>
            <tr>
              <th>メンバー数</th>
              <td>{{ setlist.memberCount }}</td>
              <th>マイク本数</th>
              <td>{{ setlist.micCount }}</td>
              <th>演奏時間</th>
              <td>{{ setlist.performanceDuration }}</td>
            </tr>
          </tbody>
        </table>

        <!-- セトリ明細テーブル -->
        <table class="items-table">
          <colgroup>
            <col style="width: 4%" />
            <col style="width: 26%" />
            <col style="width: 7%" />
            <col style="width: 11%" />
            <col style="width: 29%" />
            <col style="width: 23%" />
          </colgroup>
          <thead>
            <tr>
              <th>#</th>
              <th>タイトル</th>
              <th>track</th>
              <th>キッカケ</th>
              <th>音響への要望</th>
              <th>照明への要望</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="item in setlist.items" :key="item.id">
              <td class="order-cell">{{ item.sortOrder }}</td>
              <td class="title-cell">
                <div class="title-top">{{ item.title }}</div>
                <div class="time-row">
                  <span class="time-label">TIME</span>
                  <span class="time-val">{{ item.timeText }}</span>
                </div>
              </td>
              <td class="center-cell">{{ item.track }}</td>
              <td class="center-cell">{{ item.triggerType }}</td>
              <td class="req-cell">{{ item.audioRequest }}</td>
              <td class="req-cell">{{ item.lightingRequest }}</td>
            </tr>
          </tbody>
        </table>

        <!-- その他・要望等 -->
        <section class="notes-section">
          <div class="notes-label">その他・要望等</div>
          <div class="notes-box">{{ setlist.notes }}</div>
        </section>

        <footer class="sheet-footer">
          出力日: {{ outputTimestamp }}
        </footer>
      </article>
      </div>
    </div>
  </div>
</template>

<style scoped>
.action-bar {
  display: flex;
  flex-wrap: wrap;
  justify-content: space-between;
  align-items: center;
  gap: 10px;
  margin-bottom: 16px;
}

.left-btns,
.right-btns {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.sheet-scroll-wrap {
  overflow-x: auto;
  padding: 4px 0 16px;
}

.sheet-frame {
  width: fit-content;
  margin: 0 auto;
}

.sheet-paper {
  width: 794px;
  margin: 0;
  padding: 28px 30px;
  background: #ffffff;
  color: #000000;
  box-shadow: 0 4px 20px rgba(15, 23, 42, 0.14);
  font-family: 'Hiragino Kaku Gothic ProN', 'Yu Gothic', 'Meiryo', sans-serif;
}

.sheet-heading {
  margin: 0 0 12px;
  text-align: center;
  font-size: 28px;
  font-weight: 800;
  letter-spacing: 0.08em;
  color: #111111;
}

.meta-table,
.items-table {
  width: 100%;
  border-collapse: collapse;
  border: 2px solid #000000;
  table-layout: fixed;
}

.meta-table th,
.meta-table td {
  border: 1px solid #000000;
  padding: 6px 10px;
  vertical-align: middle;
}

.meta-table th {
  background: #000000;
  color: #ffffff;
  font-weight: 700;
  font-size: 13px;
  text-align: center;
  border-color: #000000;
  border-bottom-color: #ffffff;
}

.meta-table tr:last-child th {
  border-bottom-color: #000000;
}

.meta-table td {
  background: #ffffff;
  color: #111111;
  font-size: 16px;
  line-height: 1.35;
  word-break: break-word;
}

.event-name-cell {
  font-size: 20px !important;
  font-weight: 700;
}

.artist-name-cell {
  font-size: 26px !important;
  font-weight: 700;
  padding-top: 8px !important;
  padding-bottom: 8px !important;
}

.items-table {
  margin-top: 8px;
}

.items-table thead th {
  background: #000000;
  color: #ffffff;
  font-weight: 700;
  font-size: 12px;
  padding: 5px 4px;
  text-align: center;
  border: 1px solid #ffffff;
  border-top-color: #000000;
}

.items-table thead th:first-child {
  border-left-color: #000000;
}

.items-table thead th:last-child {
  border-right-color: #000000;
}

.items-table tbody td {
  border: 1px solid #000000;
  color: #111111;
  vertical-align: middle;
  word-break: break-word;
}

.order-cell {
  background: #000000 !important;
  color: #ffffff !important;
  font-weight: 700;
  font-size: 13px;
  text-align: center;
  border-bottom-color: #ffffff !important;
}

.items-table tbody tr:last-child .order-cell {
  border-bottom-color: #000000 !important;
}

.title-cell {
  padding: 0 !important;
}

.title-top {
  padding: 8px 6px;
  text-align: center;
  font-size: 13px;
  font-weight: 700;
  line-height: 1.3;
}

.time-row {
  display: flex;
  border-top: 1px solid #000000;
  font-size: 12px;
}

.time-label {
  background: #000000;
  color: #ffffff;
  font-weight: 700;
  padding: 3px 8px;
  min-width: 48px;
  text-align: center;
}

.time-val {
  flex: 1;
  text-align: center;
  padding: 3px 6px;
  font-weight: 500;
}

.center-cell {
  text-align: center;
  font-size: 13px;
  padding: 6px 4px;
}

.req-cell {
  font-size: 12px;
  line-height: 1.38;
  padding: 6px 8px;
  white-space: pre-wrap;
}

.notes-section {
  margin-top: 10px;
}

.notes-label {
  font-size: 12px;
  font-weight: 700;
  margin-bottom: 3px;
  padding-left: 8px;
}

.notes-box {
  border: 1.5px solid #000000;
  min-height: 76px;
  padding: 8px 10px;
  font-size: 12.5px;
  line-height: 1.45;
  white-space: pre-wrap;
  overflow-wrap: anywhere;
  word-break: break-word;
}

.sheet-footer {
  margin-top: 5px;
  text-align: right;
  font-size: 11px;
  color: #333333;
  overflow-wrap: anywhere;
  word-break: break-word;
}

/* 曲数が多いときのA4縦1枚向け自動調整 */
.sheet-paper.dense-md {
  padding: 20px 24px;
}

.sheet-paper.dense-md .sheet-heading {
  font-size: 24px;
  margin-bottom: 8px;
}

.sheet-paper.dense-md .meta-table td {
  font-size: 14px;
  padding: 4px 8px;
}

.sheet-paper.dense-md .event-name-cell {
  font-size: 17px !important;
}

.sheet-paper.dense-md .artist-name-cell {
  font-size: 22px !important;
}

.sheet-paper.dense-md .title-top {
  padding: 5px 4px;
  font-size: 12px;
}

.sheet-paper.dense-md .req-cell {
  padding: 4px 6px;
  font-size: 11px;
}

.sheet-paper.dense-md .notes-box {
  min-height: 54px;
  padding: 6px 8px;
  font-size: 11.5px;
}

.sheet-paper.dense-lg {
  padding: 14px 20px;
}

.sheet-paper.dense-lg .sheet-heading {
  font-size: 20px;
  margin-bottom: 6px;
}

.sheet-paper.dense-lg .meta-table th,
.sheet-paper.dense-lg .meta-table td {
  padding: 3px 6px;
  font-size: 12px;
}

.sheet-paper.dense-lg .event-name-cell {
  font-size: 14px !important;
}

.sheet-paper.dense-lg .artist-name-cell {
  font-size: 18px !important;
}

.sheet-paper.dense-lg .title-top {
  padding: 3px 4px;
  font-size: 11px;
}

.sheet-paper.dense-lg .time-row {
  font-size: 10.5px;
}

.sheet-paper.dense-lg .req-cell,
.sheet-paper.dense-lg .center-cell {
  padding: 3px 5px;
  font-size: 10.5px;
  line-height: 1.25;
}

.sheet-paper.dense-lg .notes-box {
  min-height: 40px;
  padding: 4px 6px;
  font-size: 10.5px;
}

.empty-state {
  padding: 20px;
  text-align: center;
  color: #64748b;
}

@media print {
  .sheet-scroll-wrap {
    overflow: visible !important;
    padding: 0 !important;
  }

  .sheet-frame {
    width: 100% !important;
    margin: 0 !important;
  }

  .sheet-paper {
    width: 100% !important;
    margin: 0 !important;
    padding: 0 !important;
    box-shadow: none !important;
    page-break-inside: avoid;
  }
}
</style>
