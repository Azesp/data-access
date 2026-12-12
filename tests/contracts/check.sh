#!/usr/bin/env bash
set -euo pipefail
sdk=$(realpath "${1:?provide verified .NET SDK root}")
src=$(cd "$(dirname "$0")" && pwd)
work=$(mktemp -d)
trap 'rm -rf -- "$work"' EXIT
cd "$work"
export DOTNET_CLI_HOME="$work" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_CLI_UI_LANGUAGE=en-US
refs=()
for dll in "$sdk"/packs/Microsoft.NETCore.App.Ref/10.0.16/ref/net10.0/*.dll; do
  refs+=("-reference:$dll")
done
compile() {
  "$sdk/dotnet" "$sdk/sdk/10.0.405/Roslyn/bincore/csc.dll" -nologo -noconfig \
    -nostdlib+ -warnaserror+ -nullable:enable -target:library -deterministic+ "${refs[@]}" "$@"
}
compile -out:Proposal.dll "$src/Proposal.cs"
compile -reference:Proposal.dll -out:Consumer.dll "$src/Consumer.cs"
if compile -reference:Proposal.dll -out:Invalid.dll "$src/Invalid.cs" > errors; then
  echo "Invalid consumer compiled" >&2
  exit 1
else
  test "$?" = 1
fi
cat errors
test ! -e Invalid.dll
test "$(wc -l < errors)" -eq 3
grep -q 'error CS7036:.*cancellationToken' errors
grep -q 'error CS1503:.*DbTransaction' errors
grep -q 'error CS1503:.*double' errors
compile -target:exe -reference:Proposal.dll -reference:Consumer.dll -out:Semantics.dll "$src/Semantics.cs"
cp "$sdk/sdk/10.0.405/Roslyn/bincore/csc.runtimeconfig.json" Semantics.runtimeconfig.json
"$sdk/dotnet" Semantics.dll
