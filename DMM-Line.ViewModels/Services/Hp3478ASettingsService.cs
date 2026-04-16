namespace DMM_Line.ViewModels.Services
{
    public enum HpPowerLineFrequency
    {
        Hz50,
        Hz60
    }

    public interface IHp3478ASettingsService
    {
        event EventHandler? SettingsChanged;

        HpPowerLineFrequency PowerLineFrequency { get; set; }
    }

    public sealed class Hp3478ASettingsService : IHp3478ASettingsService
    {
        private HpPowerLineFrequency _powerLineFrequency = HpPowerLineFrequency.Hz60;

        public event EventHandler? SettingsChanged;

        public HpPowerLineFrequency PowerLineFrequency
        {
            get => _powerLineFrequency;
            set
            {
                if (_powerLineFrequency == value)
                {
                    return;
                }

                _powerLineFrequency = value;
                SettingsChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}
