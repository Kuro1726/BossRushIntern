"""Verify public callers cannot read the game's production Firestore data."""
import json
import urllib.error
import urllib.request

ROOT = "https://firestore.googleapis.com/v1/projects/bossrushintern/databases/(default)/documents/"
results = []
for path in ("players/no-auth-probe", "players", "private/no-auth-probe"):
    try:
        with urllib.request.urlopen(ROOT + path, timeout=15) as response:
            status = response.status
    except urllib.error.HTTPError as error:
        status = error.code
    results.append({"path": path, "status": status, "denied": status == 403})
print(json.dumps(results, indent=2))
if not all(item["denied"] for item in results):
    raise SystemExit("Firestore accepted an unauthenticated read or returned an unexpected response.")
