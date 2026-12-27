#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
export PATH="$PWD/.sdk:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1
rid=${RID:-linux-x64}
mkdir -p dist
stage=$(mktemp -d "$PWD/.stage.XXXXXX")
trap 'rm -rf -- "$stage"' EXIT
if [[ $# == 0 ]]; then
  revision=$(cat release/REVISION)
  mkdir -p "$stage/src"
  tar -C release/source --exclude=bin --exclude=obj -cf - . | tar -C "$stage/src" -xf -
  cp Studio.axaml "$stage/src/UI/Styles/"
else
  source_dir=$1
  revision=${2:-$(git -C "$source_dir" rev-parse HEAD)}
  bash extract.sh "$source_dir" "$stage/src"
fi
cp App.cs "$stage/src/"
dotnet publish "$stage/src/Control.csproj" -c Release -r "$rid" --self-contained true \
 -p:NuGetAudit=false -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
 -p:EnableCompressionInSingleFile=true -p:PublishTrimmed=true -p:InformationalVersion="$revision" \
 -p:IncludeSourceRevisionInInformationalVersion=false -o "$stage/out"
exe="$stage/out/ghelper"
if [[ $rid == linux-$(dotnet --info |awk '/Architecture:/{print $2;exit}') ]]; then
  [[ $("$exe" --version) == "G Peripherals $revision" ]]
fi
mv "$exe" "dist/g-peripherals-$rid"
