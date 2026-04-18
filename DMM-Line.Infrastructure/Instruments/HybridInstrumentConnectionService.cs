using DMM_Line.Common.Instruments;
using DMM_Line.Common.Configuration;

namespace DMM_Line.Infrastructure.Instruments
{
    public sealed class HybridInstrumentConnectionService : IInstrumentConnectionService
    {
        private readonly VisaInstrumentConnectionService _realService;
        private readonly SimulatedInstrumentConnectionService _simulatedService;
        private readonly ISimulationModeService _simulationModeService;

        public HybridInstrumentConnectionService(ISimulationModeService simulationModeService)
        {
            _simulationModeService = simulationModeService;
            _realService = new VisaInstrumentConnectionService();
            _simulatedService = new SimulatedInstrumentConnectionService();

            _realService.ConnectionStateChanged += ForwardConnectionStateChanged;
            _simulatedService.ConnectionStateChanged += ForwardConnectionStateChanged;
            _simulationModeService.SimulationModeChanged += HandleSimulationModeChanged;
        }

        public event EventHandler<InstrumentConnectionStateChangedEventArgs>? ConnectionStateChanged;

        public Task<InstrumentConnectionResult> DetectAsync(InstrumentConnectionSettings settings, CancellationToken cancellationToken = default)
            => CurrentService.DetectAsync(settings, cancellationToken);

        public Task<InstrumentConnectionResult> ConnectAsync(InstrumentConnectionSettings settings, CancellationToken cancellationToken = default)
            => CurrentService.ConnectAsync(settings, cancellationToken);

        public Task DisconnectAsync(InstrumentKind kind, CancellationToken cancellationToken = default)
            => CurrentService.DisconnectAsync(kind, cancellationToken);

        public Task<string> QueryAsync(InstrumentKind kind, string command, CancellationToken cancellationToken = default)
            => CurrentService.QueryAsync(kind, command, cancellationToken);

        public Task<string> QueryWithTimeoutAsync(InstrumentKind kind, string command, int timeoutMilliseconds, CancellationToken cancellationToken = default)
            => CurrentService.QueryWithTimeoutAsync(kind, command, timeoutMilliseconds, cancellationToken);

        public Task<string?> TryQueryWithTimeoutAsync(InstrumentKind kind, string command, int timeoutMilliseconds, CancellationToken cancellationToken = default)
            => CurrentService.TryQueryWithTimeoutAsync(kind, command, timeoutMilliseconds, cancellationToken);

        public Task<string> QueryBinaryBlockAsync(InstrumentKind kind, string command, CancellationToken cancellationToken = default)
            => CurrentService.QueryBinaryBlockAsync(kind, command, cancellationToken);

        public Task<string> ReadAsync(InstrumentKind kind, CancellationToken cancellationToken = default)
            => CurrentService.ReadAsync(kind, cancellationToken);

        public Task TriggerAsync(InstrumentKind kind, CancellationToken cancellationToken = default)
            => CurrentService.TriggerAsync(kind, cancellationToken);

        public Task WriteAsync(InstrumentKind kind, string command, CancellationToken cancellationToken = default)
            => CurrentService.WriteAsync(kind, command, cancellationToken);

        public bool IsConnected(InstrumentKind kind)
            => CurrentService.IsConnected(kind);

        private IInstrumentConnectionService CurrentService => _simulationModeService.IsEnabled ? _simulatedService : _realService;

        private void ForwardConnectionStateChanged(object? sender, InstrumentConnectionStateChangedEventArgs e)
        {
            ConnectionStateChanged?.Invoke(this, e);
        }

        private void HandleSimulationModeChanged(object? sender, EventArgs e)
        {
            if (_simulationModeService.IsEnabled)
            {
                DisconnectRealService();
                return;
            }

            _simulatedService.DisconnectAll();
        }

        private void DisconnectRealService()
        {
            foreach (InstrumentKind kind in Enum.GetValues(typeof(InstrumentKind)))
            {
                if (!_realService.IsConnected(kind))
                {
                    continue;
                }

                _realService.DisconnectAsync(kind).GetAwaiter().GetResult();
            }
        }
    }
}
