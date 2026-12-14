#!/usr/bin/env bash
set -euo pipefail
# Drop host MSBuild, NuGet, profiler and startup-hook settings before any SDK call.
if [[ $# == 1 ]]; then
  exec env -i PATH=/usr/bin:/bin /bin/bash "$0" --isolated "$1"
fi
[[ $# == 2 && $1 == --isolated ]]
shift
archive=$(realpath "${1:?provide .NET SDK archive}")
src=$(cd "$(dirname "$0")" && pwd)
work=$(mktemp -d)
trap 'rm -rf -- "$work"' EXIT
cd "$work"
export HOME="$work" DOTNET_CLI_HOME="$work" DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_CLI_UI_LANGUAGE=en-US
sdk="$work/sdk"
mkdir "$sdk" empty
cp "$archive" sdk.tar.gz
echo "04194d97c08e371b9a91fa0617ad23dc6b228d3f7c776201c01af1433d569f95f3f30c88c6617c3bbc70f54eb8b4c4333a8b02bdb3ec80fb684dce54e2a37da5  sdk.tar.gz" | sha512sum --check
tar -xzf sdk.tar.gz -C "$sdk"
(cd "$sdk" && sha256sum -c <<'HASHES'
cfc21f5e8bd655ae997eec916138b707b1d290b83272c02a95c9f821b8c87310  LICENSE.txt
a23b002c46aefb09cc66525318ccb6db0023f1cee96c35918a13bdb0242b6896  ThirdPartyNotices.txt
HASHES
)
export DOTNET_ROOT="$sdk" NUGET_PACKAGES="$work/cache" DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=1
# Exercise both formats against an empty source before the independent probes.
(
  cd "$src/../.."
  printf '<configuration><packageSources><clear/></packageSources></configuration>' > "$work/offline.config"
  for solution in Azesp.DataAccess.sln Azesp.DataAccess.slnx; do
    "$sdk/dotnet" restore "$solution" -m:1 --configfile "$work/offline.config"
    for configuration in Debug Release; do
      "$sdk/dotnet" build "$solution" -m:1 -c "$configuration" --no-incremental --no-restore
      "$sdk/dotnet" test "$solution" -m:1 -c "$configuration" --no-build --no-restore | tee "$work/assertions.log"
      grep -Fq 'Passed Azesp.DataAccess.Tests assertions' "$work/assertions.log"
    done
  done
)
DOTNET_ROOT="$sdk" bash "$src/../../samples/catalog-e2e.sh"
refs=()
for dll in "$sdk"/packs/Microsoft.NETCore.App.Ref/10.0.16/ref/net10.0/*.dll; do
  refs+=("-reference:$dll")
done
compile() {
  "$sdk/dotnet" "$sdk/sdk/10.0.405/Roslyn/bincore/csc.dll" -nologo -noconfig \
    -nostdlib+ -warnaserror+ -nullable:enable -target:library -deterministic+ "${refs[@]}" "$@"
}
# Keep the implementation build separate. Only the packaged DLL reaches consumers.
mkdir build
(
  cd build
  cp "$src/Proposal.cs" "$src/../../src/Azesp.DataAccess/SingleResult.cs" .
  cat > Proposal.csproj <<'XML'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <UseSharedCompilation>false</UseSharedCompilation>
    <PackageId>Fixture.ContractProbe</PackageId>
    <Version>0.0.1-local</Version>
  </PropertyGroup>
</Project>
XML
  echo '<configuration><packageSources><clear/><add key="empty" value="../empty"/></packageSources></configuration>' > NuGet.Config
  "$sdk/dotnet" restore --configfile NuGet.Config
  "$sdk/dotnet" pack --no-restore -c Release -o "$work/out"
)
python3 - <<'PYTHON'
from pathlib import Path
from xml.etree import ElementTree as ET
from zipfile import ZipFile

with ZipFile("out/Fixture.ContractProbe.0.0.1-local.nupkg") as package:
    assembly = "lib/net10.0/Proposal.dll"
    if [n for n in package.namelist() if n.endswith(".dll")] != [assembly]:
        raise ValueError("Unexpected library contents")
    if ET.fromstring(package.read("Fixture.ContractProbe.nuspec")).findall(".//{*}dependency"):
        raise ValueError("Unexpected transitive dependencies")
    Path("Proposal.dll").write_bytes(package.read(assembly))
PYTHON
compile -reference:Proposal.dll -out:Consumer.dll "$src/Consumer.cs"
if compile -reference:Proposal.dll -out:Invalid.dll "$src/Invalid.cs" > errors; then
  echo "Invalid consumer compiled" >&2
  exit 1
else
  test "$?" = 1
fi
cat errors
test ! -e Invalid.dll
test "$(wc -l < errors)" -eq 6
grep -q 'error CS7036:.*cancellationToken' errors
grep -q 'error CS1503:.*DbTransaction' errors
grep -q 'error CS1503:.*double' errors
grep -q "error CS1729:.*SingleResult" errors
grep -q "error CS0200:.*Value" errors
grep -q "error CS1503:.*null" errors
# Independent NuGet restore. Do not copy the extracted assembly into the consumer.
mkdir consumer
cd consumer
cp "$src"/{Consumer,Semantics}.cs .
cat > Consumer.csproj <<'XML'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <UseSharedCompilation>false</UseSharedCompilation>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Fixture.ContractProbe" Version="[0.0.1-local]" />
  </ItemGroup>
</Project>
XML
echo '<configuration><packageSources><clear/><add key="fixture" value="../out"/></packageSources></configuration>' > NuGet.Config
export NUGET_PACKAGES="$work/consumer-cache"
"$sdk/dotnet" restore --configfile NuGet.Config
python3 - <<'PYTHON'
import json
from pathlib import Path
assets = json.loads(Path("obj/project.assets.json").read_text())
if list(assets["libraries"]) != ["Fixture.ContractProbe/0.0.1-local"]:
    raise ValueError("Unexpected dependency graph")
if list(assets["project"]["restore"]["sources"]) != [str(Path("../out").resolve())]:
    raise ValueError("Unexpected package source")
PYTHON
"$sdk/dotnet" run --no-restore -c Release
cmp ../Proposal.dll bin/Release/net10.0/Proposal.dll
