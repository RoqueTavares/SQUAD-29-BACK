using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace RSIV.Tests.Infra;

public sealed class CapturingLoggerProvider(ConcurrentQueue<string> logs) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new CapturingLogger(logs, categoryName);

    public void Dispose()
    {
    }

    private sealed class CapturingLogger(ConcurrentQueue<string> logs, string categoria) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            var mensagem = formatter(state, exception);
            if (exception is not null)
                mensagem += " " + exception;

            logs.Enqueue($"{categoria}: {mensagem}");
        }
    }
}
