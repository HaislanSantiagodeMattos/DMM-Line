using System.Threading.Channels;
using DMM_Line.Common.Instruments;
using DMM_Line.Common.Tests;
using Microsoft.Data.Sqlite;

namespace DMM_Line.Infrastructure.Tests
{
    public sealed class SqliteAcquisitionTestFileService : IAcquisitionTestFileService
    {
        public async Task<IAcquisitionTestSession> CreateSessionAsync(
            string filePath,
            HantekTestConfiguration hantekConfiguration,
            HpTestConfiguration hpConfiguration,
            CancellationToken cancellationToken = default)
        {
            string? directoryPath = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrWhiteSpace(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }

            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }

            SqliteConnectionStringBuilder builder = new()
            {
                DataSource = filePath,
                Mode = SqliteOpenMode.ReadWriteCreate,
                Cache = SqliteCacheMode.Shared
            };

            await using SqliteConnection connection = new(builder.ConnectionString);
            await connection.OpenAsync(cancellationToken);
            await CreateSchemaAsync(connection, cancellationToken);
            await InsertConfigurationAsync(connection, hantekConfiguration, hpConfiguration, cancellationToken);

            return new SqliteAcquisitionTestSession(builder.ConnectionString, filePath);
        }

        private static async Task CreateSchemaAsync(SqliteConnection connection, CancellationToken cancellationToken)
        {
            string script = """
                CREATE TABLE HantekConfiguration (
                    Id INTEGER PRIMARY KEY CHECK (Id = 1),
                    IsConnected INTEGER NOT NULL,
                    MeasurementType TEXT NULL,
                    Nplc TEXT NULL,
                    SampleRate TEXT NULL,
                    RangeValue TEXT NULL,
                    ConfirmedRangeValue TEXT NULL,
                    SavedAtUtc TEXT NOT NULL
                );

                CREATE TABLE HpConfiguration (
                    Id INTEGER PRIMARY KEY CHECK (Id = 1),
                    IsConnected INTEGER NOT NULL,
                    MeasurementType TEXT NULL,
                    Resolution TEXT NULL,
                    SampleRate TEXT NULL,
                    RangeValue TEXT NULL,
                    ConfirmedRangeValue TEXT NULL,
                    PowerLineFrequency TEXT NULL,
                    SavedAtUtc TEXT NOT NULL
                );

                CREATE TABLE HantekMeasurements (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    SampleTimestamp TEXT NOT NULL,
                    ElapsedSeconds REAL NOT NULL,
                    RawMeasurement TEXT NOT NULL,
                    NumericValue REAL NULL,
                    Unit TEXT NULL
                );

                CREATE TABLE HpMeasurements (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    SampleTimestamp TEXT NOT NULL,
                    ElapsedSeconds REAL NOT NULL,
                    RawMeasurement TEXT NOT NULL,
                    NumericValue REAL NULL,
                    Unit TEXT NULL
                );
                """;

            await using SqliteCommand command = connection.CreateCommand();
            command.CommandText = script;
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        private static async Task InsertConfigurationAsync(
            SqliteConnection connection,
            HantekTestConfiguration hantekConfiguration,
            HpTestConfiguration hpConfiguration,
            CancellationToken cancellationToken)
        {
            string savedAtUtc = DateTime.UtcNow.ToString("O");

            await using SqliteCommand hantekCommand = connection.CreateCommand();
            hantekCommand.CommandText =
                """
                INSERT INTO HantekConfiguration (
                    Id,
                    IsConnected,
                    MeasurementType,
                    Nplc,
                    SampleRate,
                    RangeValue,
                    ConfirmedRangeValue,
                    SavedAtUtc)
                VALUES (
                    1,
                    $isConnected,
                    $measurementType,
                    $nplc,
                    $sampleRate,
                    $rangeValue,
                    $confirmedRangeValue,
                    $savedAtUtc);
                """;
            hantekCommand.Parameters.AddWithValue("$isConnected", hantekConfiguration.IsConnected ? 1 : 0);
            hantekCommand.Parameters.AddWithValue("$measurementType", (object?)hantekConfiguration.MeasurementType ?? DBNull.Value);
            hantekCommand.Parameters.AddWithValue("$nplc", (object?)hantekConfiguration.Nplc ?? DBNull.Value);
            hantekCommand.Parameters.AddWithValue("$sampleRate", (object?)hantekConfiguration.SampleRate ?? DBNull.Value);
            hantekCommand.Parameters.AddWithValue("$rangeValue", (object?)hantekConfiguration.Range ?? DBNull.Value);
            hantekCommand.Parameters.AddWithValue("$confirmedRangeValue", (object?)hantekConfiguration.ConfirmedRange ?? DBNull.Value);
            hantekCommand.Parameters.AddWithValue("$savedAtUtc", savedAtUtc);
            await hantekCommand.ExecuteNonQueryAsync(cancellationToken);

            await using SqliteCommand hpCommand = connection.CreateCommand();
            hpCommand.CommandText =
                """
                INSERT INTO HpConfiguration (
                    Id,
                    IsConnected,
                    MeasurementType,
                    Resolution,
                    SampleRate,
                    RangeValue,
                    ConfirmedRangeValue,
                    PowerLineFrequency,
                    SavedAtUtc)
                VALUES (
                    1,
                    $isConnected,
                    $measurementType,
                    $resolution,
                    $sampleRate,
                    $rangeValue,
                    $confirmedRangeValue,
                    $powerLineFrequency,
                    $savedAtUtc);
                """;
            hpCommand.Parameters.AddWithValue("$isConnected", hpConfiguration.IsConnected ? 1 : 0);
            hpCommand.Parameters.AddWithValue("$measurementType", (object?)hpConfiguration.MeasurementType ?? DBNull.Value);
            hpCommand.Parameters.AddWithValue("$resolution", (object?)hpConfiguration.Resolution ?? DBNull.Value);
            hpCommand.Parameters.AddWithValue("$sampleRate", (object?)hpConfiguration.SampleRate ?? DBNull.Value);
            hpCommand.Parameters.AddWithValue("$rangeValue", (object?)hpConfiguration.Range ?? DBNull.Value);
            hpCommand.Parameters.AddWithValue("$confirmedRangeValue", (object?)hpConfiguration.ConfirmedRange ?? DBNull.Value);
            hpCommand.Parameters.AddWithValue("$powerLineFrequency", (object?)hpConfiguration.PowerLineFrequency ?? DBNull.Value);
            hpCommand.Parameters.AddWithValue("$savedAtUtc", savedAtUtc);
            await hpCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        private sealed class SqliteAcquisitionTestSession : IAcquisitionTestSession
        {
            private readonly Channel<MeasurementEnvelope> _channel;
            private readonly CancellationTokenSource _writerCancellationSource = new();
            private readonly Task _writerTask;
            private bool _completed;

            public SqliteAcquisitionTestSession(string connectionString, string filePath)
            {
                FilePath = filePath;
                _channel = Channel.CreateUnbounded<MeasurementEnvelope>(new UnboundedChannelOptions
                {
                    SingleReader = true,
                    SingleWriter = false
                });
                _writerTask = Task.Run(() => ProcessQueueAsync(connectionString, _writerCancellationSource.Token));
            }

            public string FilePath { get; }

            public ValueTask AppendMeasurementAsync(
                InstrumentKind kind,
                AcquisitionTestMeasurement measurement,
                CancellationToken cancellationToken = default)
            {
                if (_completed)
                {
                    throw new InvalidOperationException("The acquisition test session has already been completed.");
                }

                cancellationToken.ThrowIfCancellationRequested();
                return _channel.Writer.WriteAsync(new MeasurementEnvelope(kind, measurement), cancellationToken);
            }

            public async Task CompleteAsync(CancellationToken cancellationToken = default)
            {
                if (_completed)
                {
                    await _writerTask.WaitAsync(cancellationToken);
                    return;
                }

                _completed = true;
                _channel.Writer.TryComplete();
                await _writerTask.WaitAsync(cancellationToken);
            }

            public async ValueTask DisposeAsync()
            {
                try
                {
                    await CompleteAsync();
                }
                finally
                {
                    _writerCancellationSource.Cancel();
                    _writerCancellationSource.Dispose();
                }
            }

            private async Task ProcessQueueAsync(string connectionString, CancellationToken cancellationToken)
            {
                await using SqliteConnection connection = new(connectionString);
                await connection.OpenAsync(cancellationToken);

                await foreach (MeasurementEnvelope envelope in _channel.Reader.ReadAllAsync(cancellationToken))
                {
                    await InsertMeasurementAsync(connection, envelope, cancellationToken);
                }
            }

            private static async Task InsertMeasurementAsync(
                SqliteConnection connection,
                MeasurementEnvelope envelope,
                CancellationToken cancellationToken)
            {
                string tableName = envelope.Kind == InstrumentKind.HantekHdm3065
                    ? "HantekMeasurements"
                    : "HpMeasurements";

                await using SqliteCommand command = connection.CreateCommand();
                command.CommandText =
                    $"""
                    INSERT INTO {tableName} (
                        SampleTimestamp,
                        ElapsedSeconds,
                        RawMeasurement,
                        NumericValue,
                        Unit)
                    VALUES (
                        $sampleTimestamp,
                        $elapsedSeconds,
                        $rawMeasurement,
                        $numericValue,
                        $unit);
                    """;
                command.Parameters.AddWithValue("$sampleTimestamp", envelope.Measurement.SampleTimestamp.ToString("O"));
                command.Parameters.AddWithValue("$elapsedSeconds", envelope.Measurement.ElapsedSeconds);
                command.Parameters.AddWithValue("$rawMeasurement", envelope.Measurement.RawMeasurement);
                command.Parameters.AddWithValue("$numericValue", envelope.Measurement.NumericValue.HasValue
                    ? envelope.Measurement.NumericValue.Value
                    : DBNull.Value);
                command.Parameters.AddWithValue("$unit", string.IsNullOrWhiteSpace(envelope.Measurement.Unit)
                    ? DBNull.Value
                    : envelope.Measurement.Unit);
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            private sealed record MeasurementEnvelope(InstrumentKind Kind, AcquisitionTestMeasurement Measurement);
        }
    }
}
