namespace DMM_Line.Common.Instruments
{
    public interface IInstrumentConnectionService
    {
        event EventHandler<InstrumentConnectionStateChangedEventArgs>? ConnectionStateChanged;

        Task<InstrumentConnectionResult> DetectAsync(InstrumentConnectionSettings settings, CancellationToken cancellationToken = default);

        Task<InstrumentConnectionResult> ConnectAsync(InstrumentConnectionSettings settings, CancellationToken cancellationToken = default);

        Task DisconnectAsync(InstrumentKind kind, CancellationToken cancellationToken = default);

        Task<string> QueryAsync(InstrumentKind kind, string command, CancellationToken cancellationToken = default);

        Task<string> QueryWithTimeoutAsync(InstrumentKind kind, string command, int timeoutMilliseconds, CancellationToken cancellationToken = default);

        Task<string?> TryQueryWithTimeoutAsync(InstrumentKind kind, string command, int timeoutMilliseconds, CancellationToken cancellationToken = default);

        Task<string> QueryBinaryBlockAsync(InstrumentKind kind, string command, CancellationToken cancellationToken = default);

        Task<string> ReadAsync(InstrumentKind kind, CancellationToken cancellationToken = default);

        Task TriggerAsync(InstrumentKind kind, CancellationToken cancellationToken = default);

        Task WriteAsync(InstrumentKind kind, string command, CancellationToken cancellationToken = default);

        bool IsConnected(InstrumentKind kind);
    }
}
