using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace BossRush {
    [Serializable] public sealed class FirebaseConfig {
        public string projectId, apiKey, googleDesktopClientId, googleDesktopClientSecret;
    }
    // Desktop client: official Firebase REST APIs, with browser OAuth + PKCE.
    // Session tokens stay in memory and never enter the local game save.
    public sealed class FirebaseCloud : IDisposable {
        private readonly FirebaseConfig _config;
        private readonly CancellationTokenSource _lifetime = new();
        private CancellationTokenSource _login;
        private string _idToken, _refreshToken;
        private DateTime _expires;
        private string _updateTime;
        private bool _cloudRead;
        public string UserId { get; private set; }
        public bool SignedIn => !string.IsNullOrEmpty(UserId);
        public bool Configured => !string.IsNullOrWhiteSpace(_config?.projectId) && !string.IsNullOrWhiteSpace(_config.apiKey) && !string.IsNullOrWhiteSpace(_config.googleDesktopClientId);
        public bool Busy { get; private set; }
        public string Status { get; private set; } = "Sign in with Google to use cloud saves.";
        public event Action Changed;
        public FirebaseCloud() {
            string path = Path.Combine(Application.streamingAssetsPath, "firebase-config.json");
            try { if (File.Exists(path)) _config = JsonUtility.FromJson<FirebaseConfig>(File.ReadAllText(path)); }
            catch (Exception) { Status = "Firebase configuration could not be loaded."; }
        }
        private void Notify(string status) { Status = status; Changed?.Invoke(); }
        public async UniTask Login() {
            if (Busy || SignedIn) return;
            if (!Configured) { Notify("Google Login is not configured for this build."); return; }
            Busy = true; Notify("Complete Google sign-in in your browser. Cancel here to stop.");
            _login = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
            _login.CancelAfter(TimeSpan.FromMinutes(3));
            var ct = _login.Token;
            try {
                string verifier = RandomText(), state = RandomText(), challenge;
                using (var sha = SHA256.Create()) challenge = Base64Url(sha.ComputeHash(Encoding.ASCII.GetBytes(verifier)));
                var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
                using var stop = ct.Register(listener.Stop);
                try {
                    int port = ((IPEndPoint)listener.LocalEndpoint).Port;
                    string redirect = $"http://127.0.0.1:{port}/oauth/callback";
                    string url = "https://accounts.google.com/o/oauth2/v2/auth?client_id=" + Esc(_config.googleDesktopClientId)
                        + "&redirect_uri=" + Esc(redirect) + "&response_type=code&scope=" + Esc("openid email profile")
                        + "&state=" + Esc(state) + "&code_challenge=" + Esc(challenge) + "&code_challenge_method=S256&prompt=select_account";
                    Application.OpenURL(url);
                    string code = null;
                    while (code == null) {
                        using var client = await listener.AcceptTcpClientAsync().AsUniTask().AttachExternalCancellation(ct);
                        using var stream = client.GetStream();
                        var buffer = new byte[8192]; int used = 0;
                        while (used < buffer.Length) {
                            int read = await stream.ReadAsync(buffer, used, buffer.Length - used, ct).AsUniTask();
                            if (read == 0) break;
                            used += read;
                            if (Encoding.ASCII.GetString(buffer, 0, used).Contains("\r\n\r\n")) break;
                        }
                        string line = Encoding.ASCII.GetString(buffer, 0, used).Split('\n')[0];
                        var parts = line.Split(' ');
                        bool valid = parts.Length >= 2 && Uri.TryCreate("http://127.0.0.1" + parts[1], UriKind.Absolute, out _);
                        var callback = valid ? new Uri("http://127.0.0.1" + parts[1]) : null;
                        bool accepted = callback?.AbsolutePath == "/oauth/callback" && Query(callback.Query, "state") == state;
                        string reply = accepted ? "Google response received. You may return to Boss Rush." : "Invalid login response.";
                        byte[] body = Encoding.UTF8.GetBytes(reply);
                        byte[] header = Encoding.ASCII.GetBytes($"HTTP/1.1 {(accepted ? "200 OK" : "400 Bad Request")}\r\nContent-Type: text/plain; charset=utf-8\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n");
                        await stream.WriteAsync(header, 0, header.Length, ct).AsUniTask();
                        await stream.WriteAsync(body, 0, body.Length, ct).AsUniTask();
                        if (!accepted) continue;
                        code = Query(callback.Query, "code");
                        if (string.IsNullOrEmpty(code)) throw new InvalidOperationException("Google sign-in was declined.");
                    }
                    string form = "client_id=" + Esc(_config.googleDesktopClientId) + "&client_secret=" + Esc(_config.googleDesktopClientSecret)
                        + "&code=" + Esc(code) + "&code_verifier=" + Esc(verifier) + "&redirect_uri=" + Esc(redirect) + "&grant_type=authorization_code";
                    var google = await Request("POST", "https://oauth2.googleapis.com/token", form, "application/x-www-form-urlencoded", ct);
                    string googleToken = (string)google["id_token"];
                    if (string.IsNullOrEmpty(googleToken)) throw new InvalidOperationException("Google did not return an identity token.");
                    var auth = await Request("POST", "https://identitytoolkit.googleapis.com/v1/accounts:signInWithIdp?key=" + Esc(_config.apiKey),
                        new JObject { ["postBody"] = "id_token=" + Esc(googleToken) + "&providerId=google.com", ["requestUri"] = redirect, ["returnSecureToken"] = true }.ToString(), "application/json", ct);
                    _idToken = (string)auth["idToken"]; _refreshToken = (string)auth["refreshToken"]; UserId = (string)auth["localId"];
                    _expires = DateTime.UtcNow.AddSeconds((int?)auth["expiresIn"] ?? 3600);
                    _updateTime = null; _cloudRead = false;
                    Notify("Signed in. Load your cloud save before replacing it.");
                } finally { listener.Stop(); }
            } catch (OperationCanceledException) { Notify("Sign-in cancelled or timed out."); }
            catch (Exception) { Notify("Google sign-in failed. Check your connection and OAuth client configuration."); }
            finally { _login?.Dispose(); _login = null; Busy = false; Changed?.Invoke(); }
        }
        public void CancelLogin() { _login?.Cancel(); }
        public void CompleteLoad(bool applied) { Notify(applied ? "Cloud progress is now stored locally." : "Cloud load cancelled. Local progress was kept."); }
        public void Logout() {
            if (Busy) return;
            UserId = _idToken = _refreshToken = _updateTime = null; _cloudRead = false;
            Notify("Signed out. Your local progress is still available.");
        }
        private string DocumentUrl => "https://firestore.googleapis.com/v1/projects/" + Esc(_config.projectId) + "/databases/(default)/documents/players/" + Esc(UserId);
        public async UniTask<string> Load() {
            if (Busy || !SignedIn) return null;
            Busy = true; Notify("Checking cloud save...");
            try {
                await RefreshToken();
                var doc = await Request("GET", DocumentUrl, null, null, _lifetime.Token, _idToken, allowMissing: true);
                _cloudRead = true; _updateTime = (string)doc?["updateTime"];
                if (doc == null) { Notify("No cloud save yet. Save your local progress to create one."); return null; }
                string payload = (string)doc["fields"]?["payload"]?["stringValue"];
                if ((string)doc["fields"]?["schemaVersion"]?["integerValue"] != "2" || string.IsNullOrEmpty(payload)) throw new InvalidDataException();
                Notify("Cloud save downloaded. Confirm to replace local progress.");
                return payload;
            } catch (Exception) { _cloudRead = false; Notify("Could not load cloud save. Local progress was kept."); return null; }
            finally { Busy = false; Changed?.Invoke(); }
        }
        public async UniTask Save(string payload) {
            if (Busy || !SignedIn) return;
            if (!_cloudRead) { Notify("Use LOAD CLOUD first to check for an existing save."); return; }
            if (Encoding.UTF8.GetByteCount(payload) > 200000) { Notify("Save is too large to upload."); return; }
            Busy = true; Notify("Saving progress to cloud...");
            try {
                await RefreshToken();
                string condition = _updateTime == null ? "currentDocument.exists=false" : "currentDocument.updateTime=" + Esc(_updateTime);
                var doc = await Request("PATCH", DocumentUrl + "?" + condition,
                    new JObject { ["fields"] = new JObject { ["payload"] = new JObject { ["stringValue"] = payload }, ["schemaVersion"] = new JObject { ["integerValue"] = "2" } } }.ToString(), "application/json", _lifetime.Token, _idToken);
                _updateTime = (string)doc["updateTime"]; Notify("Cloud save complete.");
            } catch (Exception) { _cloudRead = false; Notify("Cloud save failed or changed on another device. Load it again before saving."); }
            finally { Busy = false; Changed?.Invoke(); }
        }
        private async UniTask RefreshToken() {
            if (DateTime.UtcNow < _expires.AddMinutes(-2)) return;
            var auth = await Request("POST", "https://securetoken.googleapis.com/v1/token?key=" + Esc(_config.apiKey),
                "grant_type=refresh_token&refresh_token=" + Esc(_refreshToken), "application/x-www-form-urlencoded", _lifetime.Token);
            _idToken = (string)auth["id_token"]; _refreshToken = (string)auth["refresh_token"];
            _expires = DateTime.UtcNow.AddSeconds((int?)auth["expires_in"] ?? 3600);
        }
        private static async UniTask<JObject> Request(string method, string url, string body, string contentType, CancellationToken ct, string token = null, bool allowMissing = false) {
            using var request = new UnityWebRequest(url, method) { downloadHandler = new DownloadHandlerBuffer(), timeout = 30 };
            if (body != null) { request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)); request.SetRequestHeader("Content-Type", contentType); }
            if (token != null) request.SetRequestHeader("Authorization", "Bearer " + token);
            var operation = request.SendWebRequest();
            await UniTask.WaitUntil(() => operation.isDone, cancellationToken: ct);
            if (allowMissing && request.responseCode == 404) return null;
            if (request.result != UnityWebRequest.Result.Success) throw new IOException("Cloud request failed: HTTP " + request.responseCode);
            return JObject.Parse(request.downloadHandler.text);
        }
        private static string Query(string query, string key) {
            foreach (string item in query.TrimStart('?').Split('&')) {
                var pair = item.Split(new[] { '=' }, 2);
                if (pair.Length == 2 && Uri.UnescapeDataString(pair[0]) == key) return Uri.UnescapeDataString(pair[1].Replace('+', ' '));
            }
            return null;
        }
        private static string Esc(string value) => Uri.EscapeDataString(value ?? "");
        private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        private static string RandomText() { var bytes = new byte[32]; using var rng = RandomNumberGenerator.Create(); rng.GetBytes(bytes); return Base64Url(bytes); }
        public void Dispose() { _login?.Cancel(); _lifetime.Cancel(); _lifetime.Dispose(); _idToken = _refreshToken = null; }
    }
}
