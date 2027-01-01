#!/usr/bin/env bash
# 双龍入りの通しプレイ用プログラムを作る。使い方: setup.sh <空の作業フォルダ>
# .NET SDK、Rust、ネットワークが要る。数値を変えた時は、新しいフォルダで作り直す。
set -euo pipefail
work=$(realpath -m "${1:?作業フォルダを指定する}")
here=$(cd "$(dirname "$0")" && pwd)
commit=5ef4abfb6173f089ced47fa24728682773070fe8
[ ! -e "$work/spire-mentor" ] || { echo "$work/spire-mentor はもうあります。空のフォルダを指定してください。" >&2; exit 1; }
mkdir -p "$work/spire-mentor" "$work/gen"
export DOTNET_ROLL_FORWARD=Major

curl -fsSL "https://github.com/tfriedel/spire-mentor/archive/$commit.tar.gz" | tar xz --strip-components=1 -C "$work/spire-mentor"
dotnet run -c Release --project "$here/../Simulator" -- rust "$work/gen"
python3 -I "$here/port.py" "$work/spire-mentor" "$work/gen"

cd "$work/spire-mentor/sts2-rs"
# 元の設定は最適化が重く、ビルドに何十分もかかる
export CARGO_PROFILE_RELEASE_LTO=thin CARGO_PROFILE_RELEASE_CODEGEN_UNITS=8
TWIN_CASES="$work/gen/cases.txt" cargo test -p sts2-content --test twin_rules
cargo build --release -p sts2-cli --bin run_arena
echo "できました: $work/spire-mentor/sts2-rs/target/release/run_arena"
