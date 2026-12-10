<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { RouterLink, useRouter } from 'vue-router'
import { api } from '@/api/client'
import type { SetlistSummary } from '@/types/models'
import { formatJapaneseDate } from '@/utils/setlist'

const router = useRouter()
const setlists = ref<SetlistSummary[]>([])
const loading = ref(true)
const errorMessage = ref('')

async function loadSetlists() {
  loading.value = true
  errorMessage.value = ''
  try {
    setlists.value = await api.getSetlists()
  } catch (err) {
    errorMessage.value = err instanceof Error ? err.message : 'セトリ一覧の取得に失敗しました．'
  } finally {
    loading.value = false
  }
}

async function handleDuplicate(id: number) {
  try {
    const duplicated = await api.duplicateSetlist(id)
    await router.push(`/setlists/${duplicated.id}/edit`)
  } catch (err) {
    errorMessage.value = err instanceof Error ? err.message : 'セトリの複製に失敗しました．'
  }
}

async function handleDelete(item: SetlistSummary) {
  if (!window.confirm(`「${item.eventName}」を削除しますか？`)) {
    return
  }
  try {
    await api.deleteSetlist(item.id)
    setlists.value = setlists.value.filter((s) => s.id !== item.id)
  } catch (err) {
    errorMessage.value = err instanceof Error ? err.message : 'セトリの削除に失敗しました．'
  }
}

onMounted(loadSetlists)
</script>

<template>
  <div>
    <h1 class="page-title">ゆあどーる セットリスト作成ツール</h1>

    <section class="card">
      <h2 class="section-title">メニュー</h2>
      <div class="menu-grid">
        <RouterLink to="/setlists/new" class="menu-card primary">
          <span class="menu-label">セトリを作成する</span>
          <span class="menu-desc">持ち曲の選択と当日限定曲の追加でライブ用セトリを作成します．</span>
        </RouterLink>

        <RouterLink to="/songs/new" class="menu-card">
          <span class="menu-label">持ち曲を追加する</span>
          <span class="menu-desc">タイトル・TIME・音響・照明のテンプレートを登録します．</span>
        </RouterLink>

        <RouterLink to="/songs" class="menu-card">
          <span class="menu-label">持ち曲リスト (検索・編集)</span>
          <span class="menu-desc">登録済みの持ち曲を確認・検索・修正・削除します．</span>
        </RouterLink>

        <RouterLink to="/settings" class="menu-card">
          <span class="menu-label">デフォルト設定</span>
          <span class="menu-desc">メンバー数・マイク本数・その他要望等の初期値を設定します．</span>
        </RouterLink>
      </div>
    </section>

    <section class="card">
      <div class="list-header">
        <h2 class="section-title">保存済みセットリスト一覧</h2>
        <RouterLink to="/setlists/new" class="btn btn-primary btn-sm">+ 新規セトリ作成</RouterLink>
      </div>

      <div v-if="errorMessage" class="alert alert-error">{{ errorMessage }}</div>
      <div v-if="loading" class="empty-state">読み込み中...</div>
      <div v-else-if="setlists.length === 0" class="empty-state">
        保存済みのセットリストはまだありません．「セトリを作成する」から作成できます．
      </div>

      <div v-else class="table-wrap">
        <table class="history-table">
          <thead>
            <tr>
              <th>出演日</th>
              <th>イベント名</th>
              <th>会場</th>
              <th>演奏時間</th>
              <th>曲数</th>
              <th>操作</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="item in setlists" :key="item.id">
              <td class="nowrap">{{ formatJapaneseDate(item.eventDate) }}</td>
              <td>{{ item.eventName }}</td>
              <td>{{ item.venue }}</td>
              <td class="nowrap">{{ item.performanceDuration }}</td>
              <td class="nowrap">{{ item.itemCount }}曲</td>
              <td class="actions-cell">
                <RouterLink :to="`/setlists/${item.id}/preview`" class="btn btn-primary btn-sm">出力</RouterLink>
                <RouterLink :to="`/setlists/${item.id}/edit`" class="btn btn-outline btn-sm">編集</RouterLink>
                <button type="button" class="btn btn-outline btn-sm" @click="handleDuplicate(item.id)">複製</button>
                <button type="button" class="btn btn-danger btn-sm" @click="handleDelete(item)">削除</button>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </section>
  </div>
</template>

<style scoped>
.menu-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(230px, 1fr));
  gap: 14px;
}

.menu-card {
  display: flex;
  flex-direction: column;
  gap: 6px;
  padding: 16px;
  border-radius: 8px;
  border: 2px solid #cbd5e1;
  background: #f8fafc;
  transition: transform 0.12s, border-color 0.15s, background-color 0.15s;
}

.menu-card:hover {
  transform: translateY(-2px);
  border-color: #38bdf8;
  background: #f0f9ff;
}

.menu-card.primary {
  border-color: #7ab839;
  background: #f4fce8;
}

.menu-card.primary:hover {
  background: #eaf8d4;
}

.menu-label {
  font-size: 1.05rem;
  font-weight: 700;
  color: #0f172a;
}

.menu-desc {
  font-size: 0.85rem;
  color: #475569;
}

.list-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 12px;
  margin-bottom: 12px;
}

.list-header .section-title {
  margin-bottom: 0;
}

.table-wrap {
  overflow-x: auto;
}

.history-table {
  width: 100%;
  border-collapse: collapse;
  font-size: 0.92rem;
}

.history-table th,
.history-table td {
  border: 1px solid #cbd5e1;
  padding: 8px 10px;
  text-align: left;
}

.history-table th {
  background: #b8bdf6;
  color: #111827;
}

.nowrap {
  white-space: nowrap;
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
