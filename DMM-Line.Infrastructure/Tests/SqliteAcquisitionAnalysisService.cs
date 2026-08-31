using DMM_Line.Common.Instruments;
using DMM_Line.Common.Measurements;
using DMM_Line.Common.Tests;
using DMM_Line.Infrastructure.Data;
using Microsoft.Data.Sqlite;

namespace DMM_Line.Infrastructure.Tests
{
    public sealed class SqliteAcquisitionAnalysisService : IAcquisitionAnalysisService
    {
        public SqliteAcquisitionAnalysisService()
        {
            SqliteProviderInitializer.EnsureInitialized();
        }

        public async Task<AcquisitionAnalysisDocument> LoadAsync(string filePath, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("O caminho do arquivo .dmm é obrigatório.", nameof(filePath));
            }

            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException("Arquivo .dmm não encontrado.", filePath);
            }

            SqliteConnectionStringBuilder builder = new()
            {
                DataSource = filePath,
                Mode = SqliteOpenMode.ReadOnly,
                Cache = SqliteCacheMode.Shared
            };

            await using SqliteConnection connection = new(builder.ConnectionString);
            await connection.OpenAsync(cancellationToken);

            string? testDescription = await ReadTestDescriptionAsync(connection, cancellationToken);
            HantekTestConfiguration hantekConfiguration = await ReadHantekConfigurationAsync(connection, cancellationToken);
            Ty720TestConfiguration ty720Configuration = await ReadTy720ConfigurationAsync(connection, cancellationToken);
            HpTestConfiguration hpConfiguration = await ReadHpConfigurationAsync(connection, cancellationToken);
            IReadOnlyList<AcquisitionAnalysisSample> hantekSamples =
                await ReadMeasurementsAsync(connection, "HantekMeasurements", InstrumentKind.HantekHdm3065, cancellationToken);
            IReadOnlyList<AcquisitionAnalysisSample> ty720Samples =
                await ReadMeasurementsAsync(connection, "Ty720Measurements", InstrumentKind.YokogawaTy720, cancellationToken);
            IReadOnlyList<AcquisitionAnalysisSample> hpSamples =
                await ReadMeasurementsAsync(connection, "HpMeasurements", InstrumentKind.Hp3478A, cancellationToken);

            return new AcquisitionAnalysisDocument(
                filePath,
                DateTime.UtcNow,
                testDescription,
                hantekConfiguration,
                ty720Configuration,
                hpConfiguration,
                hantekSamples,
                ty720Samples,
                hpSamples);
        }

        private static async Task<string?> ReadTestDescriptionAsync(
            SqliteConnection connection,
            CancellationToken cancellationToken)
        {
            if (!await TableExistsAsync(connection, "TestMetadata", cancellationToken) ||
                !await ColumnExistsAsync(connection, "TestMetadata", "Description", cancellationToken))
            {
                return null;
            }

            await using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "SELECT Description FROM TestMetadata WHERE Id = 1;";
            object? result = await command.ExecuteScalarAsync(cancellationToken);
            return result is null or DBNull ? null : Convert.ToString(result);
        }

        private static async Task<HantekTestConfiguration> ReadHantekConfigurationAsync(
            SqliteConnection connection,
            CancellationToken cancellationToken)
        {
            if (!await TableExistsAsync(connection, "HantekConfiguration", cancellationToken))
            {
                return new HantekTestConfiguration(false, null, null, null, null, null);
            }

            bool hasConfirmedRange = await ColumnExistsAsync(connection, "HantekConfiguration", "ConfirmedRangeValue", cancellationToken);

            await using SqliteCommand command = connection.CreateCommand();
            command.CommandText = hasConfirmedRange
                ? """
                  SELECT IsConnected, MeasurementType, Nplc, SampleRate, RangeValue, ConfirmedRangeValue
                  FROM HantekConfiguration
                  WHERE Id = 1;
                  """
                : """
                  SELECT IsConnected, MeasurementType, Nplc, SampleRate, RangeValue
                  FROM HantekConfiguration
                  WHERE Id = 1;
                  """;

            await using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return new HantekTestConfiguration(false, null, null, null, null, null);
            }

            return new HantekTestConfiguration(
                ReadBoolean(reader, 0),
                ReadNullableString(reader, 1),
                ReadNullableString(reader, 2),
                ReadNullableString(reader, 3),
                ReadNullableString(reader, 4),
                hasConfirmedRange ? ReadNullableString(reader, 5) : null);
        }

        private static async Task<HpTestConfiguration> ReadHpConfigurationAsync(
            SqliteConnection connection,
            CancellationToken cancellationToken)
        {
            if (!await TableExistsAsync(connection, "HpConfiguration", cancellationToken))
            {
                return new HpTestConfiguration(false, null, null, null, null, null, null);
            }

            bool hasConfirmedRange = await ColumnExistsAsync(connection, "HpConfiguration", "ConfirmedRangeValue", cancellationToken);

            await using SqliteCommand command = connection.CreateCommand();
            command.CommandText = hasConfirmedRange
                ? """
                  SELECT IsConnected, MeasurementType, Resolution, SampleRate, RangeValue, ConfirmedRangeValue, PowerLineFrequency
                  FROM HpConfiguration
                  WHERE Id = 1;
                  """
                : """
                  SELECT IsConnected, MeasurementType, Resolution, SampleRate, RangeValue, PowerLineFrequency
                  FROM HpConfiguration
                  WHERE Id = 1;
                  """;

            await using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return new HpTestConfiguration(false, null, null, null, null, null, null);
            }

            return new HpTestConfiguration(
                ReadBoolean(reader, 0),
                ReadNullableString(reader, 1),
                ReadNullableString(reader, 2),
                ReadNullableString(reader, 3),
                ReadNullableString(reader, 4),
                hasConfirmedRange ? ReadNullableString(reader, 5) : null,
                ReadNullableString(reader, hasConfirmedRange ? 6 : 5));
        }

        private static async Task<Ty720TestConfiguration> ReadTy720ConfigurationAsync(
            SqliteConnection connection,
            CancellationToken cancellationToken)
        {
            if (!await TableExistsAsync(connection, "Ty720Configuration", cancellationToken))
            {
                return new Ty720TestConfiguration(false, null, null, null, null);
            }

            await using SqliteCommand command = connection.CreateCommand();
            command.CommandText =
                """
                SELECT IsConnected, MeasurementType, SampleRate, ConnectionMode, ResourceName
                FROM Ty720Configuration
                WHERE Id = 1;
                """;

            await using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
            {
                return new Ty720TestConfiguration(false, null, null, null, null);
            }

            return new Ty720TestConfiguration(
                ReadBoolean(reader, 0),
                ReadNullableString(reader, 1),
                ReadNullableString(reader, 2),
                ReadNullableString(reader, 3),
                ReadNullableString(reader, 4));
        }

        private static async Task<IReadOnlyList<AcquisitionAnalysisSample>> ReadMeasurementsAsync(
            SqliteConnection connection,
            string tableName,
            InstrumentKind kind,
            CancellationToken cancellationToken)
        {
            if (!await TableExistsAsync(connection, tableName, cancellationToken))
            {
                return [];
            }

            List<AcquisitionAnalysisSample> samples = [];
            bool hasTimingMetadata = await ColumnExistsAsync(
                connection,
                tableName,
                "SequenceNumber",
                cancellationToken);
            bool hasActiveRange = await ColumnExistsAsync(
                connection,
                tableName,
                "ActiveRange",
                cancellationToken);

            await using SqliteCommand command = connection.CreateCommand();
            command.CommandText = hasTimingMetadata
                ? $"""
                  SELECT SampleTimestamp,
                         ElapsedSeconds,
                         RawMeasurement,
                         NumericValue,
                         Unit,
                         SequenceNumber,
                         SegmentNumber,
                         SampleIndexInSegment,
                         EstimatedMeasurementTimestampUtc,
                         ReceivedTimestampUtc,
                         TimestampSource,
                         TimestampUncertaintyMilliseconds,
                         {(hasActiveRange ? "ActiveRange" : "NULL AS ActiveRange")}
                  FROM {tableName}
                  ORDER BY SequenceNumber, Id;
                  """
                : $"""
                  SELECT SampleTimestamp, ElapsedSeconds, RawMeasurement, NumericValue, Unit, (Id - 1)
                  FROM {tableName}
                  ORDER BY Id;
                  """;

            await using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                samples.Add(new AcquisitionAnalysisSample(
                    kind,
                    DateTime.Parse(reader.GetString(0), null, System.Globalization.DateTimeStyles.RoundtripKind),
                    reader.GetDouble(1),
                    reader.GetString(2),
                    ReadNullableNumeric(reader, 3),
                    ReadNullableString(reader, 4),
                    reader.GetInt64(5),
                    hasTimingMetadata ? reader.GetInt32(6) : 0,
                    hasTimingMetadata ? reader.GetInt32(7) : checked((int)Math.Min(reader.GetInt64(5), int.MaxValue)),
                    hasTimingMetadata ? ReadNullableTimestamp(reader, 8) : null,
                    hasTimingMetadata ? ReadNullableTimestamp(reader, 9) : null,
                    hasTimingMetadata ? ReadTimestampSource(reader, 10) : AcquisitionTimestampSource.LegacyUnknown,
                    hasTimingMetadata && !reader.IsDBNull(11) ? reader.GetDouble(11) : null,
                    hasTimingMetadata ? ReadNullableString(reader, 12) : null));
            }

            return samples;
        }

        private static async Task<bool> TableExistsAsync(
            SqliteConnection connection,
            string tableName,
            CancellationToken cancellationToken)
        {
            await using SqliteCommand command = connection.CreateCommand();
            command.CommandText =
                """
                SELECT COUNT(*)
                FROM sqlite_master
                WHERE type = 'table' AND name = $name;
                """;
            command.Parameters.AddWithValue("$name", tableName);
            object? result = await command.ExecuteScalarAsync(cancellationToken);
            return Convert.ToInt32(result) > 0;
        }

        private static async Task<bool> ColumnExistsAsync(
            SqliteConnection connection,
            string tableName,
            string columnName,
            CancellationToken cancellationToken)
        {
            await using SqliteCommand command = connection.CreateCommand();
            command.CommandText = $"PRAGMA table_info({tableName});";
            await using SqliteDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                if (string.Equals(reader.GetString(1), columnName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static string? ReadNullableString(SqliteDataReader reader, int ordinal)
        {
            return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
        }

        private static bool ReadBoolean(SqliteDataReader reader, int ordinal)
        {
            return !reader.IsDBNull(ordinal) && reader.GetInt64(ordinal) != 0;
        }

        private static double? ReadNullableNumeric(SqliteDataReader reader, int ordinal)
        {
            if (reader.IsDBNull(ordinal))
            {
                return null;
            }

            double value = reader.GetDouble(ordinal);
            return MeasurementNumeric.IsUsable(value) ? value : null;
        }

        private static DateTime? ReadNullableTimestamp(SqliteDataReader reader, int ordinal)
        {
            return reader.IsDBNull(ordinal)
                ? null
                : DateTime.Parse(
                    reader.GetString(ordinal),
                    null,
                    System.Globalization.DateTimeStyles.RoundtripKind);
        }

        private static AcquisitionTimestampSource ReadTimestampSource(SqliteDataReader reader, int ordinal)
        {
            return !reader.IsDBNull(ordinal) &&
                   Enum.TryParse(reader.GetString(ordinal), ignoreCase: true, out AcquisitionTimestampSource source)
                ? source
                : AcquisitionTimestampSource.LegacyUnknown;
        }
    }
}
