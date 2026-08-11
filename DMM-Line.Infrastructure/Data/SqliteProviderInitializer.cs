namespace DMM_Line.Infrastructure.Data
{
    internal static class SqliteProviderInitializer
    {
        private static readonly Lazy<bool> Initialization = new(() =>
        {
            SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_winsqlite3());
            return true;
        });

        internal static void EnsureInitialized() => _ = Initialization.Value;
    }
}
