using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace PanicKitchen.Menu.Data
{
    public static class ApiHttpClient
    {
        [Serializable]
        private sealed class ErrorDto
        {
            public string message;
            public string Message;
            public string code;
        }

        // A safe GET checks the backend without repeating a possibly non-idempotent request.
        public static async Task<bool> ProbeBackendAsync()
        {
            var url = UserSession.IsLoggedIn ? ApiConfig.Leaderboard.Top(1) : ApiConfig.BaseServerUrl;
            using var request = UnityWebRequest.Get(url);
            request.timeout = 10;
            if (UserSession.IsLoggedIn)
                request.SetRequestHeader("Authorization", $"Bearer {UserSession.AccessToken}");

            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();

            if (request.result == UnityWebRequest.Result.Success ||
                request.responseCode >= 400 && request.responseCode < 500)
            {

                ServerNotificationData.Instance?.ReportRestRecovered();
                return true;
            }

            if (request.result == UnityWebRequest.Result.ConnectionError)
                ServerNotificationData.Instance?.ReportRestFailure(serverError: false);
            else if (request.responseCode >= 500)
                ServerNotificationData.Instance?.ReportRestFailure(serverError: true);
            return false;
        }

        public static async Task<string> SendAsync(Func<UnityWebRequest> requestFactory, bool authenticated = true, bool refreshOnUnauthorized = true)
        {
            for (var attempt = 0; attempt < 2; attempt++)
            {
                using var request = requestFactory();
                if (request.timeout <= 0) request.timeout = 15;
                if (authenticated && !string.IsNullOrEmpty(UserSession.AccessToken))
                    request.SetRequestHeader("Authorization", $"Bearer {UserSession.AccessToken}");
                if (request.downloadHandler == null)
                    request.downloadHandler = new DownloadHandlerBuffer();

                var operation = request.SendWebRequest();
                while (!operation.isDone) await Task.Yield();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    ServerNotificationData.Instance?.ReportRestRecovered();
                    return request.downloadHandler?.text ?? string.Empty;
                }

                // Any non-5xx HTTP response proves that the REST service is reachable.
                if (request.responseCode > 0 && request.responseCode < 500)
                    ServerNotificationData.Instance?.ReportRestRecovered();

                if (authenticated && refreshOnUnauthorized && request.responseCode == 401 && attempt == 0 &&
                    await UserSession.TryRefreshAsync())
                    continue;

                if (request.result == UnityWebRequest.Result.ConnectionError)
                    ServerNotificationData.Instance?.ReportRestFailure(serverError: false);
                else if (request.responseCode >= 500)
                    ServerNotificationData.Instance?.ReportRestFailure(serverError: true);

                throw new ApiRequestException(ReadError(request), request.responseCode, ReadErrorCode(request));
            }

            throw new ApiRequestException("The request could not be completed.");
        }

        public static async Task<T> SendJsonAsync<T>(Func<UnityWebRequest> requestFactory, bool authenticated = true,
            bool refreshOnUnauthorized = true) where T : class
        {
            var json = await SendAsync(requestFactory, authenticated, refreshOnUnauthorized);
            return string.IsNullOrWhiteSpace(json) ? null : JsonUtility.FromJson<T>(json);
        }

        private static string ReadError(UnityWebRequest request)
        {
            var message = request.error ?? "Request failed.";
            var body = request.downloadHandler?.text;
            if (string.IsNullOrWhiteSpace(body)) return message;
            try
            {
                var error = JsonUtility.FromJson<ErrorDto>(body);
                if (!string.IsNullOrWhiteSpace(error?.message)) return error.message;
                if (!string.IsNullOrWhiteSpace(error?.Message)) return error.Message;
            }
            catch { }
            return $"{message} ({request.responseCode}): {body}";
        }

        private static string ReadErrorCode(UnityWebRequest request)
        {
            try { return JsonUtility.FromJson<ErrorDto>(request.downloadHandler?.text)?.code; }
            catch { return null; }
        }
    }

    public sealed class ApiRequestException : Exception
    {
        public long StatusCode { get; }
        public string Code { get; }
        public ApiRequestException(string message, long statusCode = 0, string code = null) : base(message)
        {
            StatusCode = statusCode;
            Code = code;
        }
    }
}
