using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace PanicKitchen.Menu.Data
{
    public static class GoogleOAuthPC
    {
        private const string RedirectUri = "http://localhost:5200/oauth2callback";

        public static async Task<string> GetFirebaseIdTokenAsync()
        {
            var googleIdToken = await GetGoogleIdTokenAsync();
            if (string.IsNullOrEmpty(googleIdToken)) return null;

            return await ExchangeForFirebaseTokenAsync(googleIdToken);
        }

        private static async Task<string> GetGoogleIdTokenAsync()
        {
            var clientId = ApiConfig.GoogleClientId;
            var clientSecret = ApiConfig.GoogleClientSecret;

            if (string.IsNullOrEmpty(clientId) || string.IsNullOrEmpty(clientSecret))
            {
                Debug.LogError("[GoogleOAuth] GOOGLE_CLIENT_ID or GOOGLE_CLIENT_SECRET not set in client.env.");
                return null;
            }

            var state = Guid.NewGuid().ToString("N");
            var nonce = Guid.NewGuid().ToString("N");

            var authUrl = "https://accounts.google.com/o/oauth2/v2/auth" +
                $"?client_id={Uri.EscapeDataString(clientId)}" +
                $"&redirect_uri={Uri.EscapeDataString(RedirectUri)}" +
                $"&response_type=code" +
                $"&scope={Uri.EscapeDataString("openid email profile")}" +
                $"&state={state}" +
                $"&nonce={nonce}" +
                $"&access_type=offline" +
                $"&prompt=select_account";

            Application.OpenURL(authUrl);

            var code = await WaitForCallbackCodeAsync(state);
            if (string.IsNullOrEmpty(code)) return null;

            return await ExchangeCodeForGoogleIdTokenAsync(code, clientId, clientSecret);
        }

        private static async Task<string> WaitForCallbackCodeAsync(string expectedState)
        {
            using var listener = new HttpListener();
            listener.Prefixes.Add("http://localhost:5200/oauth2callback/");

            try { listener.Start(); }
            catch (Exception ex)
            {
                Debug.LogError($"[GoogleOAuth] Cannot start HttpListener: {ex.Message}");
                return null;
            }

            var timeoutTask = Task.Delay(TimeSpan.FromMinutes(2));
            var contextTask = listener.GetContextAsync();

            if (await Task.WhenAny(contextTask, timeoutTask) == timeoutTask)
            {
                listener.Stop();
                Debug.LogError("[GoogleOAuth] Timed out waiting for Google login.");
                return null;
            }

            var context = await contextTask;
            var query = context.Request.QueryString;

            await SendSuccessPageAsync(context.Response);
            listener.Stop();

            if (query["state"] != expectedState)
            {
                Debug.LogError("[GoogleOAuth] State mismatch.");
                return null;
            }

            var error = query["error"];
            if (!string.IsNullOrEmpty(error))
            {
                Debug.LogError($"[GoogleOAuth] OAuth error: {error}");
                return null;
            }

            return query["code"];
        }

        private static async Task SendSuccessPageAsync(HttpListenerResponse response)
        {
            var serverUrl = EnvLoader.Get("SERVER_BASE_URL", "http://localhost:5000");
            var redirectUrl = serverUrl.TrimEnd('/') + "/api/auth/oauth-success";
            response.Redirect(redirectUrl);
            response.Close();
            await Task.CompletedTask;
        }

        private static async Task<string> ExchangeCodeForGoogleIdTokenAsync(string code, string clientId, string clientSecret)
        {
            using var http = new HttpClient();
            var body = new Dictionary<string, string>
            {
                ["code"] = code,
                ["client_id"] = clientId,
                ["client_secret"] = clientSecret,
                ["redirect_uri"] = RedirectUri,
                ["grant_type"] = "authorization_code"
            };

            HttpResponseMessage response;
            try
            {
                response = await http.PostAsync("https://oauth2.googleapis.com/token", new FormUrlEncodedContent(body));
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GoogleOAuth] Token exchange failed: {ex.Message}");
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                Debug.LogError($"[GoogleOAuth] Token exchange error: {json}");
                return null;
            }

            var tokenResponse = JsonUtility.FromJson<GoogleTokenResponse>(json);
            if (string.IsNullOrEmpty(tokenResponse?.id_token))
            {
                Debug.LogError("[GoogleOAuth] id_token missing from Google response.");
                return null;
            }

            return tokenResponse.id_token;
        }

        private static async Task<string> ExchangeForFirebaseTokenAsync(string googleIdToken)
        {
            var apiKey = ApiConfig.FirebaseApiKey;
            if (string.IsNullOrEmpty(apiKey))
            {
                Debug.LogError("[GoogleOAuth] FIREBASE_API_KEY not set in client.env.");
                return null;
            }

            using var http = new HttpClient();
            var payload = $"{{\"postBody\":\"id_token={Uri.EscapeDataString(googleIdToken)}&providerId=google.com\",\"requestUri\":\"http://localhost\",\"returnIdpCredential\":true,\"returnSecureToken\":true}}";
            var content = new StringContent(payload, Encoding.UTF8, "application/json");

            HttpResponseMessage response;
            try
            {
                response = await http.PostAsync(
                    $"https://identitytoolkit.googleapis.com/v1/accounts:signInWithIdp?key={apiKey}",
                    content);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[GoogleOAuth] Firebase token exchange failed: {ex.Message}");
                return null;
            }

            var json = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                Debug.LogError($"[GoogleOAuth] Firebase token exchange error: {json}");
                return null;
            }

            var firebaseResponse = JsonUtility.FromJson<FirebaseSignInResponse>(json);
            if (string.IsNullOrEmpty(firebaseResponse?.idToken))
            {
                Debug.LogError("[GoogleOAuth] Firebase idToken missing from response.");
                return null;
            }

            return firebaseResponse.idToken;
        }

        [Serializable]
        private class GoogleTokenResponse
        {
            public string access_token;
            public string id_token;
            public string token_type;
            public int expires_in;
            public string refresh_token;
        }

        [Serializable]
        private class FirebaseSignInResponse
        {
            public string idToken;
            public string refreshToken;
            public string localId;
            public string email;
            public string displayName;
            public string photoUrl;
            public bool isNewUser;
        }
    }
}
