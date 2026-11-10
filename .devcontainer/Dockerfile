FROM mcr.microsoft.com/dotnet/sdk:10.0

# パッケージインストール(git，curl，libicu-devなど)
# libicu-devは.NETの国際化対応のために必要なライブラリ
# export DEBIAN_FRONTEND=noninteractive は対話形式を避けるための設定
# --no-install-recommends は必須じゃないものはインストールしない設定
RUN apt-get update && export DEBIAN_FRONTEND=noninteractive \
    && apt-get -y install --no-install-recommends git curl libicu-dev

# Node.js (Vue.js用，npm用)インストール
# npm(Node Package Manager)はNode.jsのパッケージを管理するシステム
RUN curl -fsSL https://deb.nodesource.com/setup_20.x | bash - \
    && apt-get install -y nodejs

# 作業ディレクトリ設定
WORKDIR /workspace