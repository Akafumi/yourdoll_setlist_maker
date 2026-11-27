# yourdoll_setlist_maker

「ゆあどーる」専用のセットリストメーカー（yourdoll_setlist_maker）の構築手順を、環境構築の修正からバックエンド・フロントエンドの実装まで順を追って解説します。
添付いただいた出力イメージ（SET LIST の黒白デザインや、タイトル の下に TIME が入る2段組みレイアウト）や、曲順リストの操作感をそのまま再現できるよう設計しています。
0. DevContainer設定ファイルの修正と起動
ご提示いただいた Dockerfile と docker-compose.yml には、そのまま起動するとエラーになる箇所が3点あります。まず以下の通り修正してからコンテナを起動してください。
修正ポイントの解説
 * マルチステージビルドのターゲット追加：docker-compose.yml に target: backend と target: frontend の指定があるため、Dockerfile 側にも AS backend と AS frontend の定義が必要です。
 * .NET イメージタグの指定：dotnet/sdk:10 ではなく dotnet/sdk:10.0 と指定するのが確実です。
 * PostgreSQL のポート指定：コンテナ内の PostgreSQL は 5432 番ポートで待機しているため、ホスト側を 1000 にしたい場合は "1000:5432" と記述します。
修正版 .devcontainer/Dockerfile
# ベースイメージ（.NET 10.0 SDK）
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS base

RUN apt-get update && export DEBIAN_FRONTEND=noninteractive \
    && apt-get -y install --no-install-recommends git curl libicu-dev \
    && rm -rf /var/lib/apt/lists/*

# Node.js 20 のインストール
RUN curl -fsSL https://deb.nodesource.com/setup_20.x | bash - \
    && apt-get install -y nodejs \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /workspace

# docker-compose.yml の target: backend 用ステージ
FROM base AS backend

# docker-compose.yml の target: frontend 用ステージ
FROM base AS frontend

修正版 .devcontainer/docker-compose.yml
version: '3.8'

services:
  db:
    image: postgres:15-alpine
    container_name: yourdoll_setlist_db
    restart: always
    environment:
      POSTGRES_USER: postgres
      POSTGRES_PASSWORD: password
      POSTGRES_DB: yourdoll_setlist_db
    ports:
      - "1000:5432"
    volumes:
      - db-data:/var/lib/postgresql/data

  backend:
    build:
      context: .
      dockerfile: Dockerfile
      target: backend
    container_name: yourdoll_setlist_backend
    volumes:
      - ..:/workspace:cached
    command: sleep infinity
    ports:
      - "3000:3000"
    depends_on:
      - db
    environment:
      - ConnectionStrings__DefaultConnection=Host=db;Database=yourdoll_setlist_db;Username=postgres;Password=password

  frontend:
    build:
      context: .
      dockerfile: Dockerfile
      target: frontend
    container_name: yourdoll_setlist_frontend
    command: sleep infinity
    volumes:
      - ..:/workspace:cached
    ports:
      - "5000:5000"
    depends_on:
      - backend
    environment:
      - CHOKIDAR_USEPOLLING=true

volumes:
  db-data:

コンテナの起動方法
 * プロジェクトフォルダ yourdoll_setlist_maker の中に .devcontainer フォルダを作り、Dockerfile・devcontainer.json（ご提示のままでOK）・docker-compose.yml を配置します。
 * VS Code で yourdoll_setlist_maker フォルダを開きます。
 * 左下の青いアイコン（><）をクリックし、「コンテナーで再度開く (Reopen in Container)」 を選択します。
 * ビルドが完了すると、VS Code のターミナルがコンテナ内の /workspace に接続されます（このコンテナには .NET と Node.js の両方が入っているため、1つのターミナルで両方操作できます）。
1. プロジェクトの雛形作成
VS Code のターミナルを開き、以下のコマンドを順番に実行して backend と frontend の土台を作ります。
バックエンド（C# .NET 10 Web API）の作成
# backendフォルダを作成して移動
mkdir backend && cd backend

# Web APIプロジェクトを作成
dotnet new webapi --use-controllers

# PostgreSQL接続用ライブラリ（Entity Framework Core）を追加
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL
dotnet add package Microsoft.EntityFrameworkCore.Design

# 元のディレクトリに戻る
cd /workspace

フロントエンド（Vue 3 + TypeScript + Bootstrap 5.3.8）の作成
# Viteを使ってVue + TypeScriptプロジェクトを作成
npm create vite@latest frontend -- --template vue-ts

# frontendフォルダへ移動してパッケージをインストール
cd frontend
npm install

# 通信用(axios)、Bootstrap 5.3.8、画像保存用(html2canvas)をインストール
npm install axios bootstrap@5.3.8 html2canvas

cd /workspace

2. バックエンドの実装（C# .NET 10 + PostgreSQL）
バックエンドの役割は、「プリセット曲（タイトル・TIME・音響要望・照明要望）を PostgreSQL に保存・取得・編集・削除する API を提供すること」です。
① データモデルの定義：backend/Models/Song.cs
データベースのテーブル構造に対応するクラスを作ります。backend/Models フォルダを作成し、以下を保存してください。
using System.ComponentModel.DataAnnotations;

namespace backend.Models;

public class Song
{
    public int Id { get; set; }

    [Required]
    public string Title { get; set; } = string.Empty; // 曲名

    [Required]
    public string Time { get; set; } = "00:00"; // 曲時間 (例: 04:06)

    public string SoundRequest { get; set; } = string.Empty; // 音響への要望

    public string LightingRequest { get; set; } = string.Empty; // 照明への要望
}

② データベース接続設定：backend/Data/AppDbContext.cs
C# と PostgreSQL を橋渡しするクラスです。backend/Data フォルダを作成し、以下を保存してください。
using Microsoft.EntityFrameworkCore;
using backend.Models;

namespace backend.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Song> Songs => Set<Song>();
}

③ API コントローラーの作成：backend/Controllers/SongsController.cs
フロントエンドからの「曲一覧をください」「新しい曲を登録して」「編集して」「削除して」というリクエストを受け取る窓口です。
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using backend.Data;
using backend.Models;

namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SongsController : ControllerBase
{
    private readonly AppDbContext _context;

    public SongsController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/songs (曲一覧の取得・検索)
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Song>>> GetSongs([FromQuery] string? search)
    {
        var query = _context.Songs.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(s => s.Title.Contains(search));
        }

        return await query.OrderBy(s => s.Id).ToListAsync();
    }

    // POST: api/songs (曲の新規追加)
    [HttpPost]
    public async Task<ActionResult<Song>> CreateSong(Song song)
    {
        _context.Songs.Add(song);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetSongs), new { id = song.Id }, song);
    }

    // PUT: api/songs/5 (登録曲の編集)
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateSong(int id, Song song)
    {
        if (id != song.Id) return BadRequest();

        _context.Entry(song).State = EntityState.Modified;
        await _context.SaveChangesAsync();
        return NoContent();
    }

    // DELETE: api/songs/5 (登録曲の削除)
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteSong(int id)
    {
        var song = await _context.Songs.FindAsync(id);
        if (song == null) return NotFound();

        _context.Songs.Remove(song);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}

④ アプリ起動設定と初期データ登録：backend/Program.cs
docker-compose.yml に合わせてポート 3000 で起動し、フロントエンド（ポート 5000）からの通信を許可（CORS設定）します。さらに初回起動時にデータベースのテーブルを自動作成し、「ゆあどーる」のサンプル曲も自動登録するようにします。
using Microsoft.EntityFrameworkCore;
using backend.Data;
using backend.Models;

var builder = WebApplication.CreateBuilder(args);

// ポート3000で待機する設定
builder.WebHost.UseUrls("http://0.0.0.0:3000");

builder.Services.AddControllers();

// PostgreSQLへの接続設定
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// フロントエンド(5000番ポート)からのアクセス許可(CORS)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

// 起動時にテーブル自動作成＆サンプルデータ投入
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();

    if (!db.Songs.Any())
    {
        db.Songs.AddRange(
            new Song { Title = "SE", Time = "00:44", SoundRequest = "影ナレでマイク使用します。\n音が鳴ったらマイクONでお願いいたします。", LightingRequest = "バチバチ系" },
            new Song { Title = "ぼくらハイタッチ", Time = "03:28", SoundRequest = "返し大きめでお願いいたします。", LightingRequest = "ポップで明るく元気な感じ" },
            new Song { Title = "ういらぶ", Time = "03:33", SoundRequest = "返し大きめでお願いいたします。", LightingRequest = "ピンクのキラキラ系" },
            new Song { Title = "放課後オレンジサイン", Time = "04:06", SoundRequest = "返し大きめでお願いいたします。", LightingRequest = "オレンジのエモい系" },
            new Song { Title = "MC", Time = "01:00", SoundRequest = "BGM音量小さめでお願いいたします。", LightingRequest = "白" }
        );
        db.SaveChanges();
    }
}

app.UseCors("AllowFrontend");
app.MapControllers();

app.Run();

3. フロントエンドの実装（Vue 3 + TypeScript）
初学者がつまずきやすい「画面遷移したら入力中のセトリが消えてしまった」という問題を防ぐため、1つのアプリ内で4つの画面（タブ切り替え）をシームレスに行き来する構成にします。
① ポート設定：frontend/vite.config.ts
docker-compose.yml に合わせてポート 5000 で起動するように書き換えます。
import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'

export default defineConfig({
  plugins: [vue()],
  server: {
    host: '0.0.0.0',
    port: 5000
  }
})

② Bootstrap の読み込み：frontend/src/main.ts
import { createApp } from 'vue'
import 'bootstrap/dist/css/bootstrap.min.css'
import 'bootstrap/dist/js/bootstrap.bundle.min.js'
import App from './App.vue'

createApp(App).mount('#app')

③ 型定義ファイル：frontend/src/types/setlist.ts
TypeScript でデータの形を明確にしておくことで、入力ミスを防ぎます。frontend/src/types フォルダを作って保存してください。
// DBに保存されるプリセット曲
export interface Song {
  id?: number;
  title: string;
  time: string;
  soundRequest: string;
  lightingRequest: string;
}

// セトリに組み込まれた1曲分のデータ
export interface SetlistItem {
  uid: string; // 同じ曲を2回以上入れても区別するための一意ID
  title: string;
  time: string;
  track: string;
  trigger: string; // キッカケ（音先 / 連続 など）
  soundRequest: string;
  lightingRequest: string;
}

// イベント全体の基本情報
export interface EventInfo {
  eventName: string;
  venue: string;
  eventDate: string;
  performanceTime: string;
  artistName: string;
  memberCount: string;
  micCount: string;
  otherRequests: string;
}

④ 画面1：曲の追加画面 frontend/src/components/SongAddForm.vue
プリセット曲を新規登録するフォーム画面です。
<script setup lang="ts">
import { ref } from 'vue';
import axios from 'axios';
import type { Song } from '../types/setlist';

const emit = defineEmits<{ (e: 'added'): void }>();

const form = ref<Song>({
  title: '',
  time: '04:00',
  soundRequest: '返し大きめでお願いいたします。',
  lightingRequest: ''
});

const isSubmitting = ref(false);
const message = ref('');

const submitSong = async () => {
  if (!form.value.title.trim()) return;
  isSubmitting.value = true;
  message.value = '';
  try {
    await axios.post('http://localhost:3000/api/songs', form.value);
    message.value = `「${form.value.title}」をプリセットに登録しました！`;
    form.value = {
      title: '',
      time: '04:00',
      soundRequest: '返し大きめでお願いいたします。',
      lightingRequest: ''
    };
    emit('added');
  } catch (err) {
    alert('登録に失敗しました。バックエンドが起動しているか確認してください。');
  } finally {
    isSubmitting.value = false;
  }
};
</script>

<template>
  <div class="card shadow-sm">
    <div class="card-header bg-dark text-white fw-bold">
      プリセット曲の新規追加
    </div>
    <div class="card-body">
      <div v-if="message" class="alert alert-success py-2">{{ message }}</div>

      <form @submit.prevent="submitSong">
        <div class="mb-3">
          <label class="form-label fw-bold">タイトル <span class="text-danger">*</span></label>
          <input v-model="form.title" type="text" class="form-control" placeholder="例: 放課後オレンジサイン" required />
        </div>

        <div class="mb-3">
          <label class="form-label fw-bold">TIME（曲時間）</label>
          <input v-model="form.time" type="text" class="form-control" placeholder="例: 04:06" />
        </div>

        <div class="mb-3">
          <label class="form-label fw-bold">音響への要望</label>
          <textarea v-model="form.soundRequest" class="form-control" rows="2" placeholder="例: 返し大きめでお願いいたします。"></textarea>
        </div>

        <div class="mb-3">
          <label class="form-label fw-bold">照明への要望</label>
          <textarea v-model="form.lightingRequest" class="form-control" rows="2" placeholder="例: オレンジのエモい系"></textarea>
        </div>

        <button type="submit" class="btn btn-primary w-100 fw-bold" :disabled="isSubmitting">
          {{ isSubmitting ? '登録中...' : '＋ プリセットに保存する' }}
        </button>
      </form>
    </div>
  </div>
</template>

⑤ 画面2：登録曲のリスト（検索・編集・削除）画面 frontend/src/components/SongList.vue
登録済みの曲をキーワード検索し、その場で編集・削除できる画面です。
<script setup lang="ts">
import { ref, computed } from 'vue';
import axios from 'axios';
import type { Song } from '../types/setlist';

const props = defineProps<{ songs: Song[] }>();
const emit = defineEmits<{ (e: 'updated'): void }>();

const searchQuery = ref('');
const editingSong = ref<Song | null>(null);

const filteredSongs = computed(() => {
  if (!searchQuery.value.trim()) return props.songs;
  return props.songs.filter(s =>
    s.title.toLowerCase().includes(searchQuery.value.toLowerCase())
  );
});

const startEdit = (song: Song) => {
  editingSong.value = { ...song };
};

const saveEdit = async () => {
  if (!editingSong.value || !editingSong.value.id) return;
  await axios.put(`http://localhost:3000/api/songs/${editingSong.value.id}`, editingSong.value);
  editingSong.value = null;
  emit('updated');
};

const deleteSong = async (song: Song) => {
  if (!song.id) return;
  if (!confirm(`「${song.title}」を削除しますか？`)) return;
  await axios.delete(`http://localhost:3000/api/songs/${song.id}`);
  emit('updated');
};
</script>

<template>
  <div class="card shadow-sm">
    <div class="card-header bg-dark text-white d-flex justify-content-between align-items-center">
      <span class="fw-bold">登録曲リスト（検索・編集）</span>
      <span class="badge bg-secondary">{{ filteredSongs.length }} 曲</span>
    </div>
    <div class="card-body">
      <div class="mb-3">
        <input v-model="searchQuery" type="text" class="form-control" placeholder="曲名で検索..." />
      </div>

      <div class="table-responsive">
        <table class="table table-bordered table-hover align-middle">
          <thead class="table-light">
            <tr>
              <th>タイトル</th>
              <th style="width: 90px;">TIME</th>
              <th>音響への要望</th>
              <th>照明への要望</th>
              <th style="width: 140px;">操作</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="song in filteredSongs" :key="song.id">
              <template v-if="editingSong && editingSong.id === song.id">
                <td><input v-model="editingSong.title" class="form-control form-control-sm" /></td>
                <td><input v-model="editingSong.time" class="form-control form-control-sm" /></td>
                <td><textarea v-model="editingSong.soundRequest" class="form-control form-control-sm" rows="2"></textarea></td>
                <td><textarea v-model="editingSong.lightingRequest" class="form-control form-control-sm" rows="2"></textarea></td>
                <td>
                  <button @click="saveEdit" class="btn btn-success btn-sm me-1">保存</button>
                  <button @click="editingSong = null" class="btn btn-secondary btn-sm">取消</button>
                </td>
              </template>
              <template v-else>
                <td class="fw-bold">{{ song.title }}</td>
                <td class="text-center">{{ song.time }}</td>
                <td style="white-space: pre-wrap; font-size: 0.9rem;">{{ song.soundRequest }}</td>
                <td style="white-space: pre-wrap; font-size: 0.9rem;">{{ song.lightingRequest }}</td>
                <td>
                  <button @click="startEdit(song)" class="btn btn-outline-primary btn-sm me-1">編集</button>
                  <button @click="deleteSong(song)" class="btn btn-outline-danger btn-sm">削除</button>
                </td>
              </template>
            </tr>
          </tbody>
        </table>
      </div>
    </div>
  </div>
</template>

⑥ 画面3：セトリ作成（編集）画面 frontend/src/components/SetlistEditor.vue
イベント情報の入力、プリセット曲からのワンクリック追加（同じ曲の複数回追加対応）、1回きりのライブ用曲追加、そして下側リストでの編集・並び替えを行うメイン作業画面です。
<script setup lang="ts">
import { ref } from 'vue';
import type { Song, SetlistItem, EventInfo } from '../types/setlist';

const props = defineProps<{
  songs: Song[];
  eventInfo: EventInfo;
  setlist: SetlistItem[];
}>();

const emit = defineEmits<{
  (e: 'generate'): void;
}>();

// 1回きりのライブ用フォーム
const customSong = ref({
  title: '',
  time: '01:00',
  track: '1',
  soundRequest: '',
  lightingRequest: ''
});

// プリセット曲をクリックしてセトリに追加
const addFromPreset = (song: Song) => {
  const isFirst = props.setlist.length === 0;
  props.setlist.push({
    uid: crypto.randomUUID(),
    title: song.title,
    time: song.time,
    track: '1',
    trigger: isFirst ? '音先' : '連続',
    soundRequest: song.soundRequest,
    lightingRequest: song.lightingRequest
  });
};

// 1回きりの曲を追加
const addCustomSong = () => {
  if (!customSong.value.title.trim()) return;
  const isFirst = props.setlist.length === 0;
  props.setlist.push({
    uid: crypto.randomUUID(),
    title: customSong.value.title,
    time: customSong.value.time,
    track: customSong.value.track || '1',
    trigger: isFirst ? '音先' : '連続',
    soundRequest: customSong.value.soundRequest,
    lightingRequest: customSong.value.lightingRequest
  });
  customSong.value = {
    title: '',
    time: '01:00',
    track: '1',
    soundRequest: '',
    lightingRequest: ''
  };
};

// 曲順の入れ替え（キッカケの自動再計算オプション付き）
const moveUp = (index: number) => {
  if (index === 0) return;
  const items = props.setlist;
  [items[index - 1], items[index]] = [items[index], items[index - 1]];
  if (index - 1 === 0) {
    items[0].trigger = '音先';
    if (items[1].trigger === '音先') items[1].trigger = '連続';
  }
};

const moveDown = (index: number) => {
  if (index === props.setlist.length - 1) return;
  const items = props.setlist;
  [items[index], items[index + 1]] = [items[index + 1], items[index]];
  if (index === 0) {
    items[0].trigger = '音先';
    if (items[1].trigger === '音先') items[1].trigger = '連続';
  }
};

const removeItem = (index: number) => {
  props.setlist.splice(index, 1);
  if (props.setlist.length > 0 && index === 0) {
    props.setlist[0].trigger = '音先';
  }
};
</script>

<template>
  <div>
    <!-- 1. イベント基本情報入力 -->
    <div class="card shadow-sm mb-4">
      <div class="card-header bg-dark text-white fw-bold">
        1. イベント・基本情報の入力
      </div>
      <div class="card-body">
        <div class="row g-3">
          <div class="col-md-8">
            <label class="form-label fw-bold">イベント名</label>
            <input v-model="eventInfo.eventName" type="text" class="form-control" placeholder="例: 『 Live A.b.M Vol.4-Spellbound Halloween Party SP』" />
          </div>
          <div class="col-md-4">
            <label class="form-label fw-bold">アーティスト名</label>
            <input v-model="eventInfo.artistName" type="text" class="form-control" />
          </div>
          <div class="col-md-5">
            <label class="form-label fw-bold">会場</label>
            <input v-model="eventInfo.venue" type="text" class="form-control" placeholder="例: 秋葉原シンフォニア" />
          </div>
          <div class="col-md-4">
            <label class="form-label fw-bold">出演日</label>
            <input v-model="eventInfo.eventDate" type="text" class="form-control" placeholder="例: 2026年10月17日" />
          </div>
          <div class="col-md-3">
            <label class="form-label fw-bold">演奏時間</label>
            <input v-model="eventInfo.performanceTime" type="text" class="form-control" placeholder="例: 15分" />
          </div>

          <!-- デフォルト値あり（変更可能） -->
          <div class="col-md-3">
            <label class="form-label fw-bold">メンバー数</label>
            <input v-model="eventInfo.memberCount" type="text" class="form-control" />
          </div>
          <div class="col-md-3">
            <label class="form-label fw-bold">マイク本数</label>
            <input v-model="eventInfo.micCount" type="text" class="form-control" />
          </div>
          <div class="col-md-6">
            <label class="form-label fw-bold">その他・要望等</label>
            <textarea v-model="eventInfo.otherRequests" class="form-control" rows="2"></textarea>
          </div>
        </div>
      </div>
    </div>

    <!-- 2. 曲の選択エリア（プリセット＆1回きり追加） -->
    <div class="row g-4 mb-4">
      <!-- 登録曲から選択 -->
      <div class="col-md-6">
        <div class="card shadow-sm h-100">
          <div class="card-header bg-primary text-white fw-bold">
            2-A. 登録曲から選択（クリックで追加・複数回可）
          </div>
          <div class="card-body">
            <p class="small text-muted mb-2">曲名をクリックすると下のセトリリストに順番に追加されます。</p>
            <div class="d-flex flex-wrap gap-2">
              <button
                v-for="song in songs"
                :key="song.id"
                type="button"
                @click="addFromPreset(song)"
                class="btn btn-outline-dark fw-bold"
              >
                ＋ {{ song.title }}
              </button>
            </div>
          </div>
        </div>
      </div>

      <!-- 1回きりのライブ用曲追加 -->
      <div class="col-md-6">
        <div class="card shadow-sm h-100">
          <div class="card-header bg-secondary text-white fw-bold">
            2-B. 1回きりの曲・MC・SEを追加（単発入力）
          </div>
          <div class="card-body">
            <div class="row g-2">
              <div class="col-6">
                <input v-model="customSong.title" type="text" class="form-control form-control-sm" placeholder="タイトル" />
              </div>
              <div class="col-3">
                <input v-model="customSong.time" type="text" class="form-control form-control-sm" placeholder="TIME (01:00)" />
              </div>
              <div class="col-3">
                <input v-model="customSong.track" type="text" class="form-control form-control-sm" placeholder="track (1)" />
              </div>
              <div class="col-6">
                <input v-model="customSong.soundRequest" type="text" class="form-control form-control-sm" placeholder="音響への要望" />
              </div>
              <div class="col-6">
                <input v-model="customSong.lightingRequest" type="text" class="form-control form-control-sm" placeholder="照明への要望" />
              </div>
              <div class="col-12">
                <button type="button" @click="addCustomSong" class="btn btn-danger btn-sm w-100 fw-bold">
                  ＋ 曲追加
                </button>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>

    <!-- 3. 選択されたセトリリスト（編集可能） -->
    <div class="card shadow-sm mb-4">
      <div class="card-header bg-info bg-opacity-25 fw-bold d-flex justify-content-between align-items-center">
        <span>3. 曲順リスト（セトリ編集）</span>
        <span class="badge bg-dark">計 {{ setlist.length }} 曲</span>
      </div>
      <div class="card-body p-0">
        <div v-if="setlist.length === 0" class="p-4 text-center text-muted">
          上の「登録曲」または「単発入力」から曲を追加してください。
        </div>
        <div v-else class="table-responsive">
          <table class="table table-bordered align-middle mb-0">
            <thead class="table-dark text-center">
              <tr>
                <th style="width: 45px;">#</th>
                <th style="width: 22%;">タイトル / TIME</th>
                <th style="width: 75px;">track</th>
                <th style="width: 110px;">キッカケ</th>
                <th>音響への要望</th>
                <th>照明への要望</th>
                <th style="width: 115px;">順・削除</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="(item, idx) in setlist" :key="item.uid">
                <td class="text-center fw-bold bg-light">{{ idx + 1 }}</td>
                <td>
                  <input v-model="item.title" class="form-control form-control-sm fw-bold mb-1" />
                  <div class="input-group input-group-sm">
                    <span class="input-group-text bg-dark text-white">TIME</span>
                    <input v-model="item.time" class="form-control" />
                  </div>
                </td>
                <td>
                  <input v-model="item.track" class="form-control form-control-sm text-center" />
                </td>
                <td>
                  <input v-model="item.trigger" class="form-control form-control-sm text-center" list="trigger-options" />
                  <datalist id="trigger-options">
                    <option value="音先" />
                    <option value="連続" />
                    <option value="板付き" />
                    <option value="MC明け" />
                  </datalist>
                </td>
                <td>
                  <textarea v-model="item.soundRequest" class="form-control form-control-sm" rows="2"></textarea>
                </td>
                <td>
                  <textarea v-model="item.lightingRequest" class="form-control form-control-sm" rows="2"></textarea>
                </td>
                <td class="text-center">
                  <div class="btn-group btn-group-sm">
                    <button @click="moveUp(idx)" :disabled="idx === 0" class="btn btn-outline-secondary">↑</button>
                    <button @click="moveDown(idx)" :disabled="idx === setlist.length - 1" class="btn btn-outline-secondary">↓</button>
                    <button @click="removeItem(idx)" class="btn btn-outline-danger">×</button>
                  </div>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>
    </div>

    <!-- 作成ボタン -->
    <div class="text-center mb-5">
      <button
        @click="emit('generate')"
        :disabled="setlist.length === 0"
        class="btn btn-success btn-lg px-5 fw-bold shadow"
      >
        ✓ セットリストを作成する（出力画面へ）
      </button>
    </div>
  </div>
</template>

⑦ 画面4：出力画面（A4印刷＆画像保存対応）frontend/src/components/SetlistPrintView.vue
添付1枚目の SET LIST 表組みデザインを HTML の rowspan="2" と専用 CSS で忠実に再現した出力画面です。
 * PDF保存・印刷：「印刷 / PDF保存」ボタンを押すか Ctrl + P を押すと、ボタンやメニューが自動で消え、A4用紙1枚にぴったり収まるレイアウトで印刷できます。
 * 画像保存：「PNG画像として保存」ボタンで、そのまま画像ファイルとしてダウンロードできます。
<script setup lang="ts">
import { ref, onMounted } from 'vue';
import html2canvas from 'html2canvas';
import type { EventInfo, SetlistItem } from '../types/setlist';

defineProps<{
  eventInfo: EventInfo;
  setlist: SetlistItem[];
}>();

const emit = defineEmits<{ (e: 'back'): void }>();

const sheetRef = ref<HTMLElement | null>(null);
const outputDate = ref('');

onMounted(() => {
  const now = new Date();
  const pad = (n: number) => String(n).padStart(2, '0');
  outputDate.value = `${now.getFullYear()}/${pad(now.getMonth() + 1)}/${pad(now.getDate())} ${pad(now.getHours())}:${pad(now.getMinutes())}:${pad(now.getSeconds())}`;
});

// ブラウザ標準のA4印刷（PDF保存もここから可能）
const printPage = () => {
  window.print();
};

// PNG画像としてダウンロード
const downloadImage = async () => {
  if (!sheetRef.value) return;
  const canvas = await html2canvas(sheetRef.value, {
    scale: 2,
    backgroundColor: '#ffffff'
  });
  const link = document.createElement('a');
  link.download = `setlist_yourdoll_${Date.now()}.png`;
  link.href = canvas.toDataURL('image/png');
  link.click();
};
</script>

<template>
  <div>
    <!-- 操作バー（印刷時は自動で非表示になる） -->
    <div class="no-print d-flex justify-content-between align-items-center bg-light p-3 rounded mb-4 border">
      <button @click="emit('back')" class="btn btn-outline-secondary fw-bold">
        ← 編集画面に戻る
      </button>
      <div class="d-flex gap-2">
        <button @click="downloadImage" class="btn btn-primary fw-bold">
          🖼 画像(PNG)として保存
        </button>
        <button @click="printPage" class="btn btn-dark fw-bold">
          🖨 A4印刷 / PDF保存
        </button>
      </div>
    </div>

    <!-- A4印刷対象エリア -->
    <div ref="sheetRef" class="setlist-sheet mx-auto bg-white">
      <h1 class="sheet-title text-center fw-bold">SET LIST</h1>

      <!-- ヘッダー情報テーブル -->
      <table class="info-table w-100 mb-2">
        <tbody>
          <tr>
            <th class="label-cell" style="width: 18%;">イベント名</th>
            <td colspan="5" class="value-cell event-name-cell">{{ eventInfo.eventName }}</td>
          </tr>
          <tr>
            <th class="label-cell">会場</th>
            <td colspan="2" class="value-cell" style="width: 34%;">{{ eventInfo.venue }}</td>
            <th class="label-cell" style="width: 14%;">出演日</th>
            <td colspan="2" class="value-cell">{{ eventInfo.eventDate }}</td>
          </tr>
          <tr>
            <th class="label-cell">アーティスト名</th>
            <td colspan="5" class="value-cell artist-name-cell">{{ eventInfo.artistName }}</td>
          </tr>
          <tr>
            <th class="label-cell">メンバー数</th>
            <td class="value-cell" style="width: 16%;">{{ eventInfo.memberCount }}</td>
            <th class="label-cell" style="width: 16%;">マイク本数</th>
            <td class="value-cell" style="width: 18%;">{{ eventInfo.micCount }}</td>
            <th class="label-cell" style="width: 14%;">演奏時間</th>
            <td class="value-cell">{{ eventInfo.performanceTime }}</td>
          </tr>
        </tbody>
      </table>

      <!-- 曲順テーブル -->
      <table class="songs-table w-100 mb-3">
        <thead>
          <tr>
            <th style="width: 32px;">#</th>
            <th style="width: 28%;">タイトル</th>
            <th style="width: 52px;">track</th>
            <th style="width: 72px;">キッカケ</th>
            <th style="width: 27%;">音響への要望</th>
            <th>照明への要望</th>
          </tr>
        </thead>
        <tbody>
          <template v-for="(item, index) in setlist" :key="item.uid">
            <!-- 上段：曲名 + 各項目（rowspan=2で縦結合） -->
            <tr>
              <td rowspan="2" class="num-cell text-center fw-bold">{{ index + 1 }}</td>
              <td class="song-title-cell text-center fw-bold">{{ item.title }}</td>
              <td rowspan="2" class="text-center">{{ item.track }}</td>
              <td rowspan="2" class="text-center">{{ item.trigger }}</td>
              <td rowspan="2" class="request-cell">{{ item.soundRequest }}</td>
              <td rowspan="2" class="request-cell">{{ item.lightingRequest }}</td>
            </tr>
            <!-- 下段：TIMEラベル + 曲時間 -->
            <tr>
              <td class="time-row-cell p-0">
                <div class="d-flex align-items-stretch h-100">
                  <span class="time-badge">TIME</span>
                  <span class="time-value flex-grow-1 text-center">{{ item.time }}</span>
                </div>
              </td>
            </tr>
          </template>
        </tbody>
      </table>

      <!-- その他・要望等 -->
      <div class="other-section mb-1">
        <div class="other-label fw-bold">その他・要望等</div>
        <div class="other-box">{{ eventInfo.otherRequests }}</div>
      </div>

      <!-- 出力日＆フッター -->
      <div class="text-end small mb-2">出力日: {{ outputDate }}</div>
      <div class="text-center small text-muted">
        This form is created by YOURDOLL SET LIST MAKER.
      </div>
    </div>
  </div>
</template>

<style scoped>
/* 画面表示＆印刷共通スタイル */
.setlist-sheet {
  width: 210mm;
  min-height: 280mm;
  padding: 10mm 12mm;
  color: #111;
  font-family: "Hiragino Kaku Gothic ProN", "Meiryo", sans-serif;
  box-sizing: border-box;
}

.sheet-title {
  font-size: 28px;
  letter-spacing: 0.15em;
  margin-bottom: 10px;
  color: #1c2530;
}

table {
  border-collapse: collapse;
  border: 2px solid #000;
}

th, td {
  border: 1px solid #000;
  padding: 5px 8px;
  vertical-align: middle;
}

.label-cell {
  background-color: #000 !important;
  color: #fff !important;
  text-align: center;
  font-weight: bold;
  font-size: 13px;
  -webkit-print-color-adjust: exact;
  print-color-adjust: exact;
}

.value-cell {
  font-size: 15px;
  color: #222;
}

.event-name-cell {
  font-size: 20px;
  font-weight: bold;
  line-height: 1.3;
  padding: 8px 10px;
}

.artist-name-cell {
  font-size: 24px;
  font-weight: bold;
  padding: 8px 10px;
}

/* 曲テーブル */
.songs-table thead th {
  background-color: #000 !important;
  color: #fff !important;
  text-align: center;
  font-size: 13px;
  padding: 6px 4px;
  -webkit-print-color-adjust: exact;
  print-color-adjust: exact;
}

.num-cell {
  background-color: #000 !important;
  color: #fff !important;
  font-size: 14px;
  border-bottom: 2px solid #000;
  -webkit-print-color-adjust: exact;
  print-color-adjust: exact;
}

.song-title-cell {
  font-size: 14px;
  padding: 6px 8px;
  border-bottom: 1px solid #666;
}

.time-row-cell {
  border-bottom: 2px solid #000;
}

.time-badge {
  background-color: #000 !important;
  color: #fff !important;
  font-weight: bold;
  font-size: 11px;
  padding: 2px 8px;
  display: inline-flex;
  align-items: center;
  -webkit-print-color-adjust: exact;
  print-color-adjust: exact;
}

.time-value {
  font-size: 13px;
  padding: 2px 6px;
}

.request-cell {
  font-size: 12px;
  line-height: 1.35;
  white-space: pre-wrap;
  border-bottom: 2px solid #000;
}

.songs-table tbody tr:nth-child(odd) td[rowspan="2"] {
  border-bottom: 2px solid #000;
}

/* その他要望枠 */
.other-label {
  font-size: 13px;
  margin-bottom: 2px;
}

.other-box {
  border: 1.5px solid #000;
  min-height: 75px;
  padding: 8px 10px;
  font-size: 13px;
  white-space: pre-wrap;
}

/* A4印刷専用設定 */
@media print {
  @page {
    size: A4 portrait;
    margin: 5mm;
  }
  .setlist-sheet {
    width: 100%;
    min-height: auto;
    padding: 0;
    margin: 0;
    box-shadow: none !important;
  }
}
</style>

<style>
/* アプリ全体のナビゲーション等を印刷時に消す */
@media print {
  .no-print {
    display: none !important;
  }
  body {
    background: #fff !important;
  }
}
</style>

⑧ メイン画面（4画面統合）：frontend/src/App.vue
すべての画面を切り替えるメインコンポーネントです。デフォルト値（アーティスト名「ゆあどーる」、メンバー数「4人」、マイク本数「4本」、その他要望の定型文）もここで初期化しています。
<script setup lang="ts">
import { ref, onMounted } from 'vue';
import axios from 'axios';
import type { Song, SetlistItem, EventInfo } from './types/setlist';
import SongAddForm from './components/SongAddForm.vue';
import SongList from './components/SongList.vue';
import SetlistEditor from './components/SetlistEditor.vue';
import SetlistPrintView from './components/SetlistPrintView.vue';

type TabType = 'editor' | 'add' | 'list' | 'output';
const activeTab = ref<TabType>('editor');

// DBから取得するプリセット曲一覧
const songs = ref<Song[]>([]);

// イベント情報（デフォルト値設定済み）
const eventInfo = ref<EventInfo>({
  eventName: '',
  venue: '',
  eventDate: '',
  performanceTime: '15分',
  artistName: 'ゆあどーる',
  memberCount: '4人',
  micCount: '4本',
  otherRequests: 'ゆあどーるです！\n本日はよろしくお願いいたします！'
});

// 作成中のセトリ
const setlist = ref<SetlistItem[]>([]);

// バックエンドから登録曲一覧を取得
const fetchSongs = async () => {
  try {
    const res = await axios.get<Song[]>('http://localhost:3000/api/songs');
    songs.value = res.data;
  } catch (err) {
    console.error('曲一覧の取得に失敗しました:', err);
  }
};

onMounted(() => {
  fetchSongs();
});
</script>

<template>
  <div class="min-vh-100 bg-light pb-5">
    <!-- 上部ナビゲーションバー（印刷時は非表示） -->
    <nav class="navbar navbar-expand-lg navbar-dark bg-dark mb-4 no-print shadow-sm">
      <div class="container">
        <span class="navbar-brand fw-bold">🎀 ゆあどーる SET LIST MAKER</span>
        <div class="navbar-nav flex-row gap-2">
          <button
            @click="activeTab = 'editor'"
            :class="['btn btn-sm fw-bold', activeTab === 'editor' ? 'btn-warning' : 'btn-outline-light']"
          >
            セトリ作成
          </button>
          <button
            @click="activeTab = 'add'"
            :class="['btn btn-sm fw-bold', activeTab === 'add' ? 'btn-warning' : 'btn-outline-light']"
          >
            ＋ 曲の追加
          </button>
          <button
            @click="activeTab = 'list'"
            :class="['btn btn-sm fw-bold', activeTab === 'list' ? 'btn-warning' : 'btn-outline-light']"
          >
            登録曲リスト ({{ songs.length }})
          </button>
          <button
            @click="activeTab = 'output'"
            :disabled="setlist.length === 0"
            :class="['btn btn-sm fw-bold', activeTab === 'output' ? 'btn-success' : 'btn-outline-success']"
          >
            出力画面
          </button>
        </div>
      </div>
    </nav>

    <!-- メインコンテンツ -->
    <main class="container">
      <SetlistEditor
        v-show="activeTab === 'editor'"
        :songs="songs"
        :event-info="eventInfo"
        :setlist="setlist"
        @generate="activeTab = 'output'"
      />

      <SongAddForm
        v-if="activeTab === 'add'"
        @added="fetchSongs"
      />

      <SongList
        v-if="activeTab === 'list'"
        :songs="songs"
        @updated="fetchSongs"
      />

      <SetlistPrintView
        v-if="activeTab === 'output'"
        :event-info="eventInfo"
        :setlist="setlist"
        @back="activeTab = 'editor'"
      />
    </main>
  </div>
</template>

4. 起動と動作確認の手順
すべてのファイルを作成したら、VS Code のターミナルを2つ開いて（ターミナルパネル右上の + ボタンで分割・追加できます）、それぞれ起動します。
 * ターミナル1（バックエンド起動）
   cd /workspace/backend
dotnet run

   ※初回起動時に自動で PostgreSQL にテーブルが作られ、「SE」「ぼくらハイタッチ」「ういらぶ」「放課後オレンジサイン」「MC」の5曲が初期登録されます。
 * ターミナル2（フロントエンド起動）
   cd /workspace/frontend
npm run dev

 * ブラウザでアクセス
   ブラウザで http://localhost:5000 を開くと、「ゆあどーる SET LIST MAKER」が表示されます。
   * 「セトリ作成」画面で登録曲ボタンを順番にクリックすると、1曲目が自動で「音先」、2曲目以降が「連続」として追加されます。
   * 「＋ 曲の追加」から新しい持ち曲やSEを登録すると、すぐに「セトリ作成」のボタン一覧にも反映されます。
   * 「セットリストを作成する」を押して出力画面へ進み、「A4印刷 / PDF保存」または「画像(PNG)として保存」で完成データを出力できます。
