using System.Threading.Channels;
using DMM_Line.Common.Instruments;
using DMM_Line.Common.Tests;
using DMM_Line.Infrastructure.Data;
using Microsoft.Data.Sqlite;

namespace DMM_Line.Infrastructure.Tests
{
    public sealed class SqliteAcquisitionTestFileService : IAcquisitionTestFileService
    {
        public SqliteAcquisitionTestFileService()
        {
            SqliteProviderInitializer.EnsureInitialized();
        }

        public async Task<IAcquisitionTestSession> CreateSessionAsync(
            string filePath,
            string? testDescription,
            HantekTestConfiguration hantekConfiguration,
            Ty720TestConfiguration ty720Configuration,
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
                Cache = SqliteCacheMode.Shared,
                Pooling = false
            };

            await using SqliteConnection connection = new(builder.ConnectionString);
            await connection.OpenAsync(cancellationToken);
            await CreateSchemaAsync(connection, cancellationToken);
            await InsertTestMetadataAsync(connection, testDescription, cancellationToken);
            await InsertConfigurationAsync(connection, hantekConfiguration, ty720Configuration, hpConfiguration, cancellationToken);

            return new SqliteAcquisitionTestSession(builder.ConnectionString, filePath);
        }

        private static async Task CreateSchemaAsync(SqliteConnection connection, CancellationToken cancellationToken)
        {
            string script = """
                CREATE TABLE TestMetadata (
                    Id INTEGER PRIMARY KEY CHECK (Id = 1),
                    Description TEXT NULL,
                    SavedAtUtc TEXT NOT NULL
                );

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

                CREATE TABLE Ty720Configuration (
                    Id INTEGER PRIMARY KEY CHECK (Id = 1),
                    IsConnected INTEGER NOT NULL,
                    MeasurementType TEXT NULL,
                    SampleRate TEXT NULL,
                    ConnectionMode TEXT NULL,
                    ResourceName TEXT NULL,
                    SavedAtUtc TEXT NOT NULL
                );

                CREATE TABLE HantekMeasurements (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    SampleTimestamp TEXT NOT NULL,
                    ElapsedSeconds REAL NOT NULL,
                    SequenceNumber INTEGER NOT NULL,
                    SegmentNumber INTEGER NOT NULL,
                    SampleIndexInSegment INTEGER NOT NULL,
                    EstimatedMeasurementTimestampUtc TEXT NULL,
                    ReceivedTimestampUtc TEXT NULL,
                    TimestampSource TEXT NOT NULL,
                    TimestampUncertaintyMilliseconds REAL NULL,
                    RawMeasurement TEXT NOT NULL,
                    NumericValue REAL NULL,
                    Unit TEXT NULL,
                    ActiveRange TEXT NULL
                );

                CREATE TABLE HpMeasurements (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    SampleTimestamp TEXT NOT NULL,
                    ElapsedSeconds REAL NOT NULL,
                    SequenceNumber INTEGER NOT NULL,
                    SegmentNumber INTEGER NOT NULL,
                    SampleIndexInSegment INTEGER NOT NULL,
                    EstimatedMeasurementTimestampUtc TEXT NULL,
                    ReceivedTimestampUtc TEXT NULL,
                    TimestampSource TEXT NOT NULL,
                    TimestampUncertaintyMilliseconds REAL NULL,
                    RawMeasurement TEXT NOT NULL,
                    NumericValue REAL NULL,
                    Unit TEXT NULL,
                    ActiveRange TEXT NULL
                );

                CREATE TABLE Ty720Measurements (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    SampleTimestamp TEXT NOT NULL,
                    ElapsedSeconds REAL NOT NULL,
                    SequenceNumber INTEGER NOT NULL,
                    SegmentNumber INTEGER NOT NULL,
                    SampleIndexInSegment INTEGER NOT NULL,
                    EstimatedMeasurementTimestampUtc TEXT NULL,
                    ReceivedTimestampUtc TEXT NULL,
                    TimestampSource TEXT NOT NULL,
                    TimestampUncertaintyMilliseconds REAL NULL,
                    RawMeasurement TEXT NOT NULL,
                    NumericValue REAL NULL,
                    Unit TEXT NULL,
                    ActiveRange TEXT NULL
                );
                """;

            await using SqliteCommand command = connection.CreateCommand();
            command.CommandText = script;
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        private static async Task InsertTestMetadataAsync(
            SqliteConnection connection,
            string? testDescription,
            CancellationToken cancellationToken)
        {
            await using SqliteCommand command = connection.CreateCommand();
            command.CommandText =
                """
                INSERT INTO TestMetadata (Id, Description, SavedAtUtc)
                VALUES (1, $description, $savedAtUtc);
                """;
            command.Parameters.AddWithValue(
                "$description",
                string.IsNullOrWhiteSpace(testDescription) ? DBNull.Value : testDescription.Trim());
            command.Parameters.AddWithValue("$savedAtUtc", DateTime.UtcNow.ToString("O"));
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        private static async Task InsertConfigurationAsync(
            SqliteConnection connection,
            HantekTestConfiguration hantekConfiguration,
            Ty720TestConfiguration ty720Configuration,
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

            await using SqliteCommand ty720Command = connection.CreateCommand();
            ty720Command.CommandText =
                """
                INSERT INTO Ty720Configuration (
                    Id,
                    IsConnected,
                    MeasurementType,
                    SampleRate,
                    ConnectionMode,
                    ResourceName,
                    SavedAtUtc)
                VALUES (
                    1,
                    $isConnected,
                    $measurementType,
                    $sampleRate,
                    $connectionMode,
                    $resourceName,
                    $savedAtUtc);
                """;
            ty720Command.Parameters.AddWithValue("$isConnected", ty720Configuration.IsConnected ? 1 : 0);
            ty720Command.Parameters.AddWithValue("$measurementType", (object?)ty720Configuration.MeasurementType ?? DBNull.Value);
            ty720Command.Parameters.AddWithValue("$sampleRate", (object?)ty720Configuration.SampleRate ?? DBNull.Value);
            ty720Command.Parameters.AddWithValue("$connectionMode", (object?)ty720Configuration.ConnectionMode ?? DBNull.Value);
            ty720Command.Parameters.AddWithValue("$resourceName", (object?)ty720Configuration.ResourceName ?? DBNull.Value);
            ty720Command.Parameters.AddWithValue("$savedAtUtc", savedAtUtc);
            await ty720Command.ExecuteNonQueryAsync(cancellationToken);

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
                    : envelope.Kind == InstrumentKind.YokogawaTy720
                        ? "Ty720Measurements"
                    : "HpMeasurements";

                await using SqliteCommand command = connection.CreateCommand();
                command.CommandText =
                    $"""
                    INSERT INTO {tableName} (
                        SampleTimestamp,
                        ElapsedSeconds,
                        SequenceNumber,
                        SegmentNumber,
                        SampleIndexInSegment,
                        EstimatedMeasurementTimestampUtc,
                        ReceivedTimestampUtc,
                        TimestampSource,
                        TimestampUncertaintyMilliseconds,
                        RawMeasurement,
                        NumericValue,
                        Unit,
                        ActiveRange)
                    VALUES (
                        $sampleTimestamp,
                        $elapsedSeconds,
                        $sequenceNumber,
                        $segmentNumber,
                        $sampleIndexInSegment,
                        $estimatedMeasurementTimestampUtc,
                        $receivedTimestampUtc,
                        $timestampSource,
                        $timestampUncertaintyMilliseconds,
                        $rawMeasurement,
                        $numericValue,
                        $unit,
                        $activeRange);
                    """;
                command.Parameters.AddWithValue("$sampleTimestamp", envelope.Measurement.SampleTimestamp.ToString("O"));
                command.Parameters.AddWithValue("$elapsedSeconds", envelope.Measurement.ElapsedSeconds);
                command.Parameters.AddWithValue("$sequenceNumber", envelope.Measurement.SequenceNumber);
                command.Parameters.AddWithValue("$segmentNumber", envelope.Measurement.SegmentNumber);
                command.Parameters.AddWithValue("$sampleIndexInSegment", envelope.Measurement.SampleIndexInSegment);
                command.Parameters.AddWithValue("$estimatedMeasurementTimestampUtc", envelope.Measurement.EstimatedMeasurementTimestampUtc.HasValue
                    ? envelope.Measurement.EstimatedMeasurementTimestampUtc.Value.ToString("O")
                    : DBNull.Value);
                command.Parameters.AddWithValue("$receivedTimestampUtc", envelope.Measurement.ReceivedTimestampUtc.HasValue
                    ? envelope.Measurement.ReceivedTimestampUtc.Value.ToString("O")
                    : DBNull.Value);
                command.Parameters.AddWithValue("$timestampSource", envelope.Measurement.TimestampSource.ToString());
                command.Parameters.AddWithValue("$timestampUncertaintyMilliseconds", envelope.Measurement.TimestampUncertaintyMilliseconds.HasValue
                    ? envelope.Measurement.TimestampUncertaintyMilliseconds.Value
                    : DBNull.Value);
                command.Parameters.AddWithValue("$rawMeasurement", envelope.Measurement.RawMeasurement);
                command.Parameters.AddWithValue("$numericValue", envelope.Measurement.NumericValue.HasValue
                    ? envelope.Measurement.NumericValue.Value
                    : DBNull.Value);
                command.Parameters.AddWithValue("$unit", string.IsNullOrWhiteSpace(envelope.Measurement.Unit)
                    ? DBNull.Value
                    : envelope.Measurement.Unit);
                command.Parameters.AddWithValue("$activeRange", string.IsNullOrWhiteSpace(envelope.Measurement.ActiveRange)
                    ? DBNull.Value
                    : envelope.Measurement.ActiveRange);
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            private sealed record MeasurementEnvelope(InstrumentKind Kind, AcquisitionTestMeasurement Measurement);
        }
    }
}
