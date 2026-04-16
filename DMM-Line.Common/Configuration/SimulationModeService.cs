namespace DMM_Line.Common.Configuration
{
    public interface ISimulationModeService
    {
        event EventHandler? SimulationModeChanged;

        bool IsEnabled { get; set; }
    }

    public sealed class SimulationModeService : ISimulationModeService
    {
        private bool _isEnabled;

        public event EventHandler? SimulationModeChanged;

        public bool IsEnabled
        {
            get => _isEnabled;
            set
            {
                if (_isEnabled == value)
                {
                    return;
                }

                _isEnabled = value;
                SimulationModeChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}
