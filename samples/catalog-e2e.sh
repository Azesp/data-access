#!/usr/bin/env bash
# Verify the release host independently of any database server or other checkout.
set -euo pipefail
root=$(cd "$(dirname "$0")/.." && pwd)
host="$root/samples/Catalog.Api/bin/Release/net10.0/Catalog.Api.dll"
work=$(mktemp -d)
pid=
cleanup() {
    if [[ -n "$pid" ]]; then kill "$pid" 2>/dev/null || true; wait "$pid" 2>/dev/null || true; fi
    rm -rf -- "$work"
}
trap cleanup EXIT
cat >"$work/catalog.xml" <<'XML'
<Catalog>
  <Products><Key>1</Key><PublicId>01900000-0000-7000-8000-000000000001</PublicId><Name>Tea</Name></Products>
</Catalog>
XML
echo '<!DOCTYPE catalog SYSTEM "file:///missing"><Catalog />' >"$work/invalid.xml"
status=0
"$DOTNET_ROOT/dotnet" "$host" "$work/invalid.xml" >"$work/log" 2>&1 || status=$?
test "$status" = 1
grep -Fxq 'Invalid or unavailable catalog.' "$work/log"
"$DOTNET_ROOT/dotnet" "$host" "$work/catalog.xml" >"$work/address" &
pid=$!
for ((i=0;i<100;i++)); do
    kill -0 "$pid"
    if [[ -s "$work/address" ]]; then break; fi
    sleep .1
done
read -r origin <"$work/address"
[[ "$origin" =~ ^http://127\.0\.0\.1:[0-9]+$ ]]
python3 -I - "$origin" <<'PY'
from http.client import HTTPConnection
import json
import sys
from urllib.parse import urlsplit

origin = urlsplit(sys.argv[1])
key = "01900000-0000-7000-8000-000000000001"
results = []
for value, expected in [(key, 200), (key[:-1] + "2", 404), ("bad", 404)]:
    client = HTTPConnection(origin.hostname, origin.port, timeout=5)
    try:
        client.request("GET", "/products/" + value)
        response = client.getresponse()
        if response.status != expected:
            raise ValueError("Unexpected HTTP status")
        if expected == 200 and json.load(response) != {"id": key, "name": "Tea"}:
            raise ValueError("Unexpected product fields")
        results.append(response.status)
    finally:
        client.close()
print(json.dumps({"passed": len(results), "statuses": results}))
PY
