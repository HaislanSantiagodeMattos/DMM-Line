namespace DMM_Line.Common.Instruments
{
    public sealed class InstrumentConnectionStateChangedEventArgs : EventArgs
    {
        public InstrumentConnectionStateChangedEventArgs(
            InstrumentKind kind,
            bool isConnected,
            string? resourceName = null,
            string? identity = null)
        {
            Kind = kind;
            IsConnected = isConnected;
            ResourceName = resourceName;
            Identity = identity;
        }

        public InstrumentKind Kind { get; }

        public bool IsConnected { get; }

        public string? ResourceName { get; }

        public string? Identity { get; }
    }
}
