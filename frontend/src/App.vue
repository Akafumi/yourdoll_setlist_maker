<script setup lang="ts">
import { RouterLink, RouterView } from 'vue-router'
</script>

<template>
  <div class="app-root">
    <header class="top-nav no-print">
      <div class="top-nav-inner">
        <RouterLink to="/" class="brand">ゆあどーる セットリスト作成</RouterLink>
        <nav class="nav-links">
          <RouterLink to="/">メイン</RouterLink>
          <RouterLink to="/setlists/new">セトリ作成</RouterLink>
          <RouterLink to="/songs/new">持ち曲追加</RouterLink>
          <RouterLink to="/songs">持ち曲リスト</RouterLink>
          <RouterLink to="/settings">設定</RouterLink>
        </nav>
      </div>
    </header>

    <main class="page-shell">
      <RouterView />
    </main>
  </div>
</template>

<style scoped>
.top-nav {
  background: #1e293b;
  color: #ffffff;
  box-shadow: 0 2px 6px rgba(0, 0, 0, 0.12);
}

.top-nav-inner {
  max-width: 1120px;
  margin: 0 auto;
  padding: 10px 16px;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.brand {
  font-weight: 700;
  font-size: 1.05rem;
  letter-spacing: 0.02em;
}

.nav-links {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.nav-links a {
  padding: 6px 11px;
  border-radius: 6px;
  font-size: 0.9rem;
  color: #e2e8f0;
  transition: background-color 0.15s;
}

.nav-links a:hover {
  background: rgba(255, 255, 255, 0.14);
}

.nav-links a.router-link-active {
  background: #38bdf8;
  color: #0f172a;
  font-weight: 700;
}
</style>
