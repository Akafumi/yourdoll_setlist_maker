import { createRouter, createWebHistory } from 'vue-router'
import HomeView from '@/views/HomeView.vue'
import SongCreateView from '@/views/SongCreateView.vue'
import SongListView from '@/views/SongListView.vue'
import SetlistEditorView from '@/views/SetlistEditorView.vue'
import SetlistPreviewView from '@/views/SetlistPreviewView.vue'
import SettingsView from '@/views/SettingsView.vue'

const router = createRouter({
  history: createWebHistory(),
  routes: [
    { path: '/', name: 'home', component: HomeView },
    { path: '/songs/new', name: 'song-create', component: SongCreateView },
    { path: '/songs', name: 'song-list', component: SongListView },
    { path: '/setlists/new', name: 'setlist-new', component: SetlistEditorView },
    { path: '/setlists/:id/edit', name: 'setlist-edit', component: SetlistEditorView, props: true },
    { path: '/setlists/:id/preview', name: 'setlist-preview', component: SetlistPreviewView, props: true },
    { path: '/settings', name: 'settings', component: SettingsView }
  ]
})

export default router
