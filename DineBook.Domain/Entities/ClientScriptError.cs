using DineBook.Domain.Abstractions;
using System;

namespace DineBook.Domain.Entities
{
    // An uncaught JavaScript error or unhandled promise rejection in the visitor's browser.
    // The message is cleaned (no addresses, no e-mail addresses, no stack trace) before it is stored.
    public class ClientScriptError : Entity
    {
        // Required by EF Core
        private ClientScriptError()
        {
        }

        public ClientScriptError(string route, string message, string source, DateTime occurredAt)
        {
            Route = string.IsNullOrEmpty(route) ? "unknown" : route.Length <= 200 ? route : route[..200];
            Message = string.IsNullOrEmpty(message) ? "(no message)" : message.Length <= 300 ? message : message[..300];
            Source = string.IsNullOrEmpty(source) ? null : source.Length <= 200 ? source : source[..200];
            OccurredAt = occurredAt;
        }

        public string Route { get; private set; }

        public string Message { get; private set; }

        // File name of the script only (no folder, no query string), when the browser reports one
        public string Source { get; private set; }

        public DateTime OccurredAt { get; private set; }
    }
}
