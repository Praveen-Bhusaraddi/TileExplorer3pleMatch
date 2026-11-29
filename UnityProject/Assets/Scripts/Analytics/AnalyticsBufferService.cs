using System;
using System.Collections.Generic;
using TileExplorer.Core;

namespace TileExplorer.Analytics
{
    [Serializable]
    public sealed class QueuedAnalyticsEvent
    {
        public string sessionId;
        public string eventName;
        public string propertiesJson;
        public string clientTimestampUtc;
    }

    /// <summary>
    /// Buffers structured gameplay/product analytics events offline cleanly until flushed to backend.
    /// </summary>
    public sealed class AnalyticsBufferService : IAnalyticsService
    {
        private readonly List<QueuedAnalyticsEvent> queue = new List<QueuedAnalyticsEvent>(32);
        private readonly string sessionId = Guid.NewGuid().ToString("N");

        public IReadOnlyList<QueuedAnalyticsEvent> PendingEvents => queue;

        public void TrackEvent(string eventName, IReadOnlyDictionary<string, string> properties = null)
        {
            if (string.IsNullOrWhiteSpace(eventName))
            {
                return;
            }

            string propsJson = SerializeFlatProperties(properties);
            queue.Add(new QueuedAnalyticsEvent
            {
                sessionId = sessionId,
                eventName = eventName.Trim(),
                propertiesJson = propsJson,
                clientTimestampUtc = DateTime.UtcNow.ToString("O")
            });

            // Keep memory bounded while offline
            if (queue.Count > 200)
            {
                queue.RemoveAt(0);
            }
        }

        public List<QueuedAnalyticsEvent> DrainBatch(int maxCount = 25)
        {
            int count = Math.Min(Math.Max(1, maxCount), queue.Count);
            var batch = new List<QueuedAnalyticsEvent>(count);
            for (int i = 0; i < count; i++)
            {
                batch.Add(queue[i]);
            }

            if (count > 0)
            {
                queue.RemoveRange(0, count);
            }

            return batch;
        }

        public void RequeueFront(IReadOnlyList<QueuedAnalyticsEvent> items)
        {
            if (items == null || items.Count == 0)
            {
                return;
            }

            for (int i = items.Count - 1; i >= 0; i--)
            {
                queue.Insert(0, items[i]);
            }
        }

        private static string SerializeFlatProperties(IReadOnlyDictionary<string, string> properties)
        {
            if (properties == null || properties.Count == 0)
            {
                return "{}";
            }

            var sb = new System.Text.StringBuilder(96);
            sb.Append('{');
            bool first = true;
            foreach (KeyValuePair<string, string> kv in properties)
            {
                if (!first) sb.Append(',');
                first = false;
                sb.Append('"').Append(EscapeJson(kv.Key)).Append("\":\"")
                    .Append(EscapeJson(kv.Value)).Append('"');
            }

            sb.Append('}');
            return sb.ToString();
        }

        private static string EscapeJson(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            return value.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "");
        }
    }
}
