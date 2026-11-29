using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using TileExplorer.Analytics;
using TileExplorer.Levels;
using UnityEngine;

namespace TileExplorer.Backend
{
    [Serializable]
    internal sealed class SupabaseErrorPayload
    {
        public string error;
        public string error_description;
        public string msg;
        public string message;
    }

    /// <summary>
    /// Shared HTTP/JSON helper for Supabase Auth, PostgREST, and Edge Functions.
    /// Ensures publishable keys are sent exclusively via apikey headers and never in Authorization.
    /// </summary>
    internal sealed class SupabaseBackendClient
    {
        private readonly SupabaseConfigSO config;
        private readonly IHttpTransport transport;

        public SupabaseConfigSO Config => config;
        public bool IsConfigured => config != null && config.IsConfigured;

        public SupabaseBackendClient(SupabaseConfigSO config, IHttpTransport transport)
        {
            this.config = config;
            this.transport = transport ?? new UnityWebRequestTransport();
        }

        public Task<HttpResponseData> SendAsync(
            string method,
            string relativePathAndQuery,
            string jsonBody = null,
            string bearerJwt = null,
            string preferHeader = null)
        {
            if (!IsConfigured)
            {
                return Task.FromResult(new HttpResponseData(
                    0,
                    true,
                    string.Empty,
                    "SupabaseConfigSO is missing or invalid."));
            }

            string normalizedPath = string.IsNullOrEmpty(relativePathAndQuery)
                ? "/"
                : (relativePathAndQuery.StartsWith("/", StringComparison.Ordinal)
                    ? relativePathAndQuery
                    : "/" + relativePathAndQuery);

            var request = new HttpRequestData(method, config.ProjectUrl + normalizedPath, jsonBody);
            request.Headers["apikey"] = config.PublishableKey;
            request.Headers["Accept"] = "application/json";

            if (!string.IsNullOrEmpty(jsonBody))
            {
                request.Headers["Content-Type"] = "application/json";
            }

            // Never put publishable/anon API keys in Authorization when an account JWT is absent;
            // only send Authorization when a real user session JWT exists.
            if (!string.IsNullOrWhiteSpace(bearerJwt))
            {
                request.Headers["Authorization"] = "Bearer " + bearerJwt.Trim();
            }

            if (!string.IsNullOrWhiteSpace(preferHeader))
            {
                request.Headers["Prefer"] = preferHeader;
            }

            return transport.SendAsync(request);
        }

        public static string ExtractErrorMessage(HttpResponseData response, string fallback)
        {
            if (!string.IsNullOrWhiteSpace(response.Body))
            {
                try
                {
                    SupabaseErrorPayload err = JsonUtility.FromJson<SupabaseErrorPayload>(response.Body);
                    if (err != null)
                    {
                        if (!string.IsNullOrWhiteSpace(err.error_description)) return err.error_description.Trim();
                        if (!string.IsNullOrWhiteSpace(err.msg)) return err.msg.Trim();
                        if (!string.IsNullOrWhiteSpace(err.message)) return err.message.Trim();
                        if (!string.IsNullOrWhiteSpace(err.error)) return err.error.Trim();
                    }
                }
                catch
                {
                    // Non-JSON body; fall through cleanly
                }
            }

            if (!string.IsNullOrWhiteSpace(response.ErrorMessage))
            {
                return response.ErrorMessage;
            }

            return response.StatusCode > 0
                ? $"{fallback} (HTTP {response.StatusCode})"
                : fallback;
        }

        public static string EscapeJsonString(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            var sb = new StringBuilder(value.Length + 8);
            for (int i = 0; i < value.Length; i++)
            {
                char ch = value[i];
                switch (ch)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (ch < 32)
                        {
                            sb.Append("\\u").Append(((int)ch).ToString("x4"));
                        }
                        else
                        {
                            sb.Append(ch);
                        }
                        break;
                }
            }

            return sb.ToString();
        }

        public static string BuildSyncProgressJson(int highestUnlockedLevel, IReadOnlyList<LevelRecord> records)
        {
            var sb = new StringBuilder(256);
            sb.Append("{\"highestUnlockedLevel\":").Append(Math.Max(1, highestUnlockedLevel));
            sb.Append(",\"records\":[");

            if (records != null)
            {
                bool first = true;
                for (int i = 0; i < records.Count; i++)
                {
                    LevelRecord rec = records[i];
                    if (rec == null || rec.levelNumber < 1 || rec.starsEarned < 1)
                    {
                        continue;
                    }

                    if (!first) sb.Append(',');
                    first = false;
                    sb.Append("{\"levelNumber\":").Append(rec.levelNumber)
                      .Append(",\"starsEarned\":").Append(Math.Clamp(rec.starsEarned, 1, 3))
                      .Append(",\"bestMoves\":").Append(Math.Max(1, rec.bestMoves))
                      .Append('}');
                }
            }

            sb.Append("]}");
            return sb.ToString();
        }

        public static string BuildAnalyticsBatchJson(string userId, IReadOnlyList<QueuedAnalyticsEvent> events)
        {
            var sb = new StringBuilder(512);
            sb.Append('[');
            bool first = true;
            for (int i = 0; i < events.Count; i++)
            {
                QueuedAnalyticsEvent ev = events[i];
                if (ev == null || string.IsNullOrWhiteSpace(ev.eventName))
                {
                    continue;
                }

                if (!first) sb.Append(',');
                first = false;

                string props = string.IsNullOrWhiteSpace(ev.propertiesJson) ? "{}" : ev.propertiesJson;
                sb.Append('{')
                  .Append("\"user_id\":\"").Append(EscapeJsonString(userId)).Append("\",")
                  .Append("\"session_id\":\"").Append(EscapeJsonString(ev.sessionId)).Append("\",")
                  .Append("\"event_name\":\"").Append(EscapeJsonString(ev.eventName)).Append("\",")
                  .Append("\"properties\":").Append(props).Append(',')
                  .Append("\"client_timestamp\":\"").Append(EscapeJsonString(ev.clientTimestampUtc)).Append('"')
                  .Append('}');
            }

            sb.Append(']');
            return sb.ToString();
        }
    }
}
