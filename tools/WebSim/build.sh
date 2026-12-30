#!/usr/bin/env bash
# スマホ版の簡易バトルを作る。使い方: tools/WebSim/build.sh 出力先
# 必要なもの: .NET 10 SDK と `dotnet workload install wasm-tools`
set -euo pipefail
out=$(realpath -m "${1:?出力先のフォルダを指定してください}")
[ ! -e "$out" ] || { echo "$out はすでにあります" >&2; exit 1; }
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
dotnet publish "$(dirname "$0")" -c Release -o "$tmp"
# 公開先では _ で始まる名前が使えない
mv "$tmp/wwwroot/_framework" "$tmp/wwwroot/engine"
mv "$tmp/wwwroot" "$out"
