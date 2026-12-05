# Firebase for Boss Rush Intern

Created 2026-12-05 under the user-designated account anhtupham17.work@gmail.com.

- Console: https://console.firebase.google.com/project/bossrushintern/overview
- Project ID: bossrushintern; project number: 755317377409.
- Plan: Spark, without a billing upgrade. Gemini and Analytics were disabled during setup.
- Authentication: Google enabled, public app name BossRushIntern.
- Firestore: Standard edition, database (default), asia-southeast1 (Singapore).
- Desktop OAuth client: BossRush Windows, in the same Google Cloud project. Firebase also created its standard web client.

## Local setup

Copy the shape of `docs/firebase-config.example.json` into `BossRushUnity/Assets/StreamingAssets/firebase-config.json` and fill the Firebase API key plus desktop OAuth client ID/secret from the user's console. This machine is already configured. The real configuration and its .meta are ignored; do not put service-account keys or user session tokens into this file. Unity includes StreamingAssets in the local Windows build.

Desktop OAuth clients are public clients; PKCE protects the authorization code. This implementation requests only openid/email/profile, opens the system browser and receives a random-state response on a temporary loopback port. The callback listener closes on completion, cancellation or a three-minute timeout. Google credentials are entered only in Google's browser page. Firebase session tokens stay in memory, refresh when needed, and are cleared on logout/application disposal.

References: [Google desktop OAuth](https://developers.google.com/identity/protocols/oauth2/native-app), [Firebase Auth REST](https://firebase.google.com/docs/reference/rest/auth/), [Firestore REST](https://firebase.google.com/docs/firestore/use-rest-api), [Firebase API keys](https://firebase.google.com/docs/projects/api-keys).

## Save workflow

1. Open SETTINGS and GOOGLE LOGIN.
2. LOAD CLOUD checks `players/{Firebase UID}`. If absent, SAVE CLOUD creates the first save.
3. If present, confirm the download to replace local progress, or cancel to retain local progress. The previous local JSON is backed up.
4. SAVE CLOUD uploads the current progress using the last observed Firestore updateTime, or exists=false for a first write. A concurrent modification rejects the write and requires another load. There is no silent merge or last-writer overwrite.
5. LOGOUT clears the app's session and keeps local progress. It does not sign the browser out of the user's Google account.

The client validates downloaded save structure, hero IDs, levels, squad IDs and ranges before offering confirmation. Network failures keep local progress. The versioned JSON payload is limited to 200 KB.

## Rules and verification

`firebase/firestore.rules` matches the published rules: an authenticated user may directly get/create/update only their own `players/{uid}` document. Listing, deleting and other paths have no allow rule. Writes require exactly the payload/schemaVersion fields and the expected version/type/size. This protects account separation; it is not an anti-cheat server validating every coin or combat result.

Production verification on 2026-12-05: clicked GOOGLE LOGIN in Unity, completed Google account selection/consent, observed a real Firebase UID; checked missing cloud save; saved successfully; downloaded it; applied with CONFIRM LOAD and local backup; logged out and observed Guest with cloud controls disabled. `Tools/check_firebase_access.py` separately confirmed anonymous document reads, collection listing and unrelated paths return HTTP 403. Token refresh, simultaneous devices and authenticated cross-account denial have not yet been exercised end-to-end.

Firebase CLI project/rules files are checked in for reproducibility. The CLI itself is not required to play. Keep repository visibility private as instructed by the user.
