using System;
using UnityEngine.Networking;

namespace PocketKit.TrustedTime.Unity
{
    /// <summary>
    /// The time from the Date header of any HTTPS address. Only the headers are asked for, so a small page of a server you
    /// trust to stay online is enough.
    /// </summary>
    public sealed class WebServerTime : IServerTime, IDisposable
    {
        private readonly string _url;
        private readonly int _timeoutSeconds;
        private UnityWebRequest _request;

        public WebServerTime(string url, int timeoutSeconds = 5)
        {
            // Without HTTPS anybody on the same network could answer.
            if (string.IsNullOrEmpty(url) || !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("The time needs an https address.", nameof(url));

            if (timeoutSeconds <= 0)
                throw new ArgumentOutOfRangeException(nameof(timeoutSeconds), "The timeout is at least 1 second.");

            _url = url;
            _timeoutSeconds = timeoutSeconds;
        }

        /// <summary>A question that is still open is given up and never answered.</summary>
        public void Ask(Action<long?> onAnswer)
        {
            if (onAnswer == null)
                throw new ArgumentNullException(nameof(onAnswer));

            Dispose();
            var request = UnityWebRequest.Head(_url);
            request.timeout = _timeoutSeconds;

            // An answer kept on the way would carry an old date.
            request.SetRequestHeader("Cache-Control", "no-cache");
            _request = request;
            request.SendWebRequest().completed += _ => OnCompleted(request, onAnswer);
        }

        public void Dispose()
        {
            var request = _request;
            _request = null;

            if (request == null)
                return;

            request.Abort();
            request.Dispose();
        }

        private void OnCompleted(UnityWebRequest request, Action<long?> onAnswer)
        {
            if (_request != request)
                return;

            _request = null;
            var header = request.result == UnityWebRequest.Result.Success ? request.GetResponseHeader("Date") : null;
            request.Dispose();
            onAnswer(HttpDate.TryParse(header, out var unixSeconds) ? unixSeconds : (long?)null);
        }
    }
}
