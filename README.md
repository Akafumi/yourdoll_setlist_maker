# ゆあどーる専用セットリスト作成アプリ

アイドルグループ「ゆあどーる」専用のライブ用セットリスト作成・印刷・画像出力Webアプリケーションです．
機能仕様およびDB/API設計は [docs/spec.md](docs/spec.md) を参照してください．

## 技術構成と使用ポート

| コンポーネント | 技術 | ポート |
| :--- | :--- | :--- |
| データベース | PostgreSQL | `1520` |
| バックエンド | .NET 10 (ASP.NET Core Web API) | `2520` |
| フロントエンド | Vue 3 (Vite + TypeScript) | `3520` |

## 開発環境での起動 (.devcontainer)

1. VS Code 等で「Reopen in Container」を実行し，`.devcontainer` を起動します．
2. コンテナ起動後，バックエンドを起動します (初回起動時にDBマイグレーションおよびデフォルト設定が自動投入されます)．

```bash
cd backend
dotnet test
dotnet run --project src/SetlistMaker.Api
```

3. 別ターミナルでフロントエンドを起動します．

```bash
cd frontend
npm install
npm run dev
```

4. ブラウザで `http://localhost:3520` を開きます．

## オンプレUbuntuサーバでの運用起動

1. `.env.example` を参考に，リポジトリ直下または `deploy/` へ `.env` を作成し，`POSTGRES_PASSWORD` を強固な値に設定します．
2. Docker Compose で起動します．

```bash
docker compose --env-file .env -f deploy/docker-compose.yml up -d --build
```

3. ポート `3520` (Nginx経由でフロント配信および `/api` 中継) へアクセスして動作確認を行います．
