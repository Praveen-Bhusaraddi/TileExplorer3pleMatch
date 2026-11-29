using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace TileExplorer.Backend
{
    /// <summary>
    /// UnityWebRequest-backed HTTP transport compatible with Android and iOS IL2CPP without external dependencies.
    /// </summary>
    public sealed class UnityWebRequestTransport : IHttpTransport
    {
        public Task<HttpResponseData> SendAsync(HttpRequestData request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            var webRequest = new UnityWebRequest(request.Url, request.Method);
            webRequest.downloadHandler = new DownloadHandlerBuffer();
            webRequest.timeout = Mathf.Max(3, request.TimeoutSeconds);

            if (!string.IsNullOrEmpty(request.JsonBody))
            {
                byte[] bodyBytes = Encoding.UTF8.GetBytes(request.JsonBody);
                webRequest.uploadHandler = new UploadHandlerRaw(bodyBytes);
                webRequest.SetRequestHeader("Content-Type", "application/json");
            }

            foreach (KeyValuePair<string, string> header in request.Headers)
            {
                webRequest.SetRequestHeader(header.Key, header.Value);
            }

            var tcs = new TaskCompletionSource<HttpResponseData>();
            UnityWebRequestAsyncOperation op = webRequest.SendWebRequest();
            op.completed += _ =>
            {
                try
                {
                    bool networkError = webRequest.result == UnityWebRequest.Result.ConnectionError
                        || webRequest.result == UnityWebRequest.Result.DataProcessingError;
                    string responseBody = webRequest.downloadHandler != null ? webRequest.downloadHandler.text : string.Empty;
                    tcs.TrySetResult(new HttpResponseData(webRequest.responseCode, networkError, responseBody, webRequest.error));
                }
                finally
                {
                    webRequest.Dispose();
                }
            };

            return tcs.Task;
        }
    }
}
