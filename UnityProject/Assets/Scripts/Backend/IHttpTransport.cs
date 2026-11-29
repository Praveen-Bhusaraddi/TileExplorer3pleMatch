using System.Collections.Generic;
using System.Threading.Tasks;

namespace TileExplorer.Backend
{
    public sealed class HttpRequestData
    {
        public string Method { get; }
        public string Url { get; }
        public string JsonBody { get; }
        public Dictionary<string, string> Headers { get; } = new Dictionary<string, string>();
        public int TimeoutSeconds { get; set; } = 15;

        public HttpRequestData(string method, string url, string jsonBody = null)
        {
            Method = method;
            Url = url;
            JsonBody = jsonBody;
        }
    }

    public readonly struct HttpResponseData
    {
        public long StatusCode { get; }
        public bool IsNetworkError { get; }
        public string Body { get; }
        public string ErrorMessage { get; }

        public bool IsSuccess => !IsNetworkError && StatusCode >= 200 && StatusCode < 300;

        public HttpResponseData(long statusCode, bool isNetworkError, string body, string errorMessage)
        {
            StatusCode = statusCode;
            IsNetworkError = isNetworkError;
            Body = body ?? string.Empty;
            ErrorMessage = errorMessage ?? string.Empty;
        }
    }

    /// <summary>
    /// Minimal HTTP transport abstraction allowing IL2CPP UnityWebRequest in production
    /// and deterministic mocks in automated EditMode/PlayMode tests.
    /// </summary>
    public interface IHttpTransport
    {
        Task<HttpResponseData> SendAsync(HttpRequestData request);
    }
}
