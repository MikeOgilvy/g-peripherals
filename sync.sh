#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
exec 9>.sync.lock
flock -n 9 || exit 0
export GIT_TERMINAL_PROMPT=0
url=https://github.com/utajum/g-helper-linux.git
if [[ ! -d upstream/.git ]]; then git clone --depth 1 -b master "$url" upstream; fi
git -C upstream fetch --depth 1 --no-tags "$url" refs/heads/master
rev=$(git -C upstream rev-parse FETCH_HEAD)
temp=$(mktemp -d "$PWD/.sync.XXXXXX")
trap 'rm -rf -- "$temp"' EXIT
git -C upstream archive "$rev" src | tar -x -C "$temp"
for arch in linux-x64 linux-arm64; do
    file="dist/g-peripherals-$arch"
    if [[ -x $file && $(cat "$file.rev" 2>/dev/null) == "$rev" ]]; then
        echo "$arch current $rev"
        continue
    fi
    if [[ -x $file ]]; then cp -p "$file" "$file.previous"; fi
    RID="$arch" ./build.sh "$temp" "$rev"
    echo "$rev" > "$file.rev"
done
