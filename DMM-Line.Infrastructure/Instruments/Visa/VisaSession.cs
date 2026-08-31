using System.Text;

namespace DMM_Line.Infrastructure.Instruments.Visa
{
    internal sealed class VisaSession : IDisposable
    {
        private readonly int _resourceManagerSession;
        private readonly int _instrumentSession;
        private readonly bool _usesSocketTransport;
        private int _timeoutMilliseconds;
        private bool _disposed;

        private VisaSession(int resourceManagerSession, int instrumentSession, bool usesSocketTransport)
        {
            _resourceManagerSession = resourceManagerSession;
            _instrumentSession = instrumentSession;
            _usesSocketTransport = usesSocketTransport;
        }

        public static VisaSession Open(string resourceName, int timeoutMilliseconds)
        {
            int status = VisaNative.ViOpenDefaultResourceManager(out int resourceManagerSession);
            ThrowIfError(status, "Falha ao abrir o VISA Resource Manager.");

            try
            {
                status = VisaNative.ViOpen(
                    resourceManagerSession,
                    resourceName,
                    VisaNative.ViNoLock,
                    (uint)Math.Max(timeoutMilliseconds, 0),
                    out int instrumentSession);

                ThrowIfError(status, $"Falha ao abrir a sessão VISA '{resourceName}'.");

                bool usesSocketTransport = resourceName.Contains("SOCKET", StringComparison.OrdinalIgnoreCase);
                VisaSession session = new(resourceManagerSession, instrumentSession, usesSocketTransport);
                session.Configure(timeoutMilliseconds);
                return session;
            }
            catch
            {
                VisaNative.ViClose(resourceManagerSession);
                throw;
            }
        }

        public void Write(string command)
        {
            EnsureNotDisposed();

            int status = WriteCore(command);
            ThrowIfError(status, $"Falha ao escrever o comando '{command}'.");
        }

        public bool TryWrite(string command)
        {
            EnsureNotDisposed();
            return WriteCore(command) >= VisaNative.ViNull;
        }

        public string ReadLine(int bufferLength = 2048)
        {
            return ReadLineCore(
                bufferLength,
                acceptTimeoutAsNoResponse: false,
                acceptIoErrorAsNoResponse: false,
                command: null) ?? string.Empty;
        }

        public string Query(string command)
        {
            Write(command);
            return ReadLineCore(
                bufferLength: 2048,
                acceptTimeoutAsNoResponse: false,
                acceptIoErrorAsNoResponse: false,
                command) ?? string.Empty;
        }

        public string Query(string command, int timeoutMilliseconds)
        {
            return ExecuteWithTemporaryTimeout(
                timeoutMilliseconds,
                () =>
                {
                    Write(command);
                    return ReadLineCore(
                        bufferLength: 2048,
                        acceptTimeoutAsNoResponse: false,
                        acceptIoErrorAsNoResponse: false,
                        command) ?? string.Empty;
                });
        }

        public string? TryQuery(
            string command,
            int timeoutMilliseconds,
            bool acceptReadIoErrorAsNoResponse = false)
        {
            return ExecuteWithTemporaryTimeout(
                timeoutMilliseconds,
                () =>
                {
                    Write(command);
                    return ReadLineCore(
                        bufferLength: 2048,
                        acceptTimeoutAsNoResponse: true,
                        acceptIoErrorAsNoResponse: acceptReadIoErrorAsNoResponse,
                        command);
                });
        }

        public string QueryBinaryBlock(string command)
        {
            Write(command);
            return ReadBinaryBlock();
        }

        public string Read()
        {
            return ReadLine();
        }

        public string ReadBinaryBlock()
        {
            EnsureNotDisposed();

            string prefix = ReadExactAscii(2);
            if (prefix.Length < 2 || prefix[0] != '#' || !char.IsDigit(prefix[1]))
            {
                return prefix + ReadLine();
            }

            int digitCount = prefix[1] - '0';
            string lengthText = ReadExactAscii(digitCount);
            if (!int.TryParse(lengthText, out int payloadLength) || payloadLength < 0)
            {
                throw new VisaException("Cabeçalho de bloco inválido retornado pelo instrumento.", VisaNative.ViNull);
            }

            string payload = ReadExactAscii(payloadLength);

            try
            {
                _ = ReadLine(4);
            }
            catch
            {
            }

            return payload.Trim();
        }

        public void AssertTrigger()
        {
            EnsureNotDisposed();
            int status = VisaNative.ViAssertTrigger(_instrumentSession, VisaNative.ViTrigProtDefault);
            ThrowIfError(status, "Falha ao disparar o trigger VISA do instrumento.");
        }

        public void AssertRemote()
        {
            EnsureNotDisposed();
            int status = VisaNative.ViGpibControlRen(_instrumentSession, VisaNative.ViGpibRenAssert);
            ThrowIfError(status, "Falha ao colocar o instrumento GPIB em modo remoto.");
        }

        public void ReturnToLocal()
        {
            EnsureNotDisposed();
            int status = VisaNative.ViGpibControlRen(_instrumentSession, VisaNative.ViGpibRenDeassertGtl);
            ThrowIfError(status, "Falha ao retornar o instrumento GPIB para o modo local.");
        }

        public void TryReturnToLocalByScpi()
        {
            EnsureNotDisposed();

            string[] candidates =
            [
                "SYST:LOC",
                "SYSTEM:LOCAL",
                "SYSTem:LOCal"
            ];

            foreach (string command in candidates)
            {
                try
                {
                    Write(command);
                    return;
                }
                catch
                {
                }
            }
        }

        public bool TryClear()
        {
            EnsureNotDisposed();
            return VisaNative.ViClear(_instrumentSession) >= VisaNative.ViNull;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            VisaNative.ViClose(_instrumentSession);
            VisaNative.ViClose(_resourceManagerSession);
        }

        public static IReadOnlyList<string> FindResources(params string[] expressions)
        {
            int status = VisaNative.ViOpenDefaultResourceManager(out int resourceManagerSession);
            ThrowIfError(status, "Falha ao abrir o VISA Resource Manager.");

            HashSet<string> resources = new(StringComparer.OrdinalIgnoreCase);

            try
            {
                foreach (string expression in expressions)
                {
                    StringBuilder firstMatch = new(256);
                    int findStatus = VisaNative.ViFindResource(
                        resourceManagerSession,
                        expression,
                        out int findList,
                        out uint count,
                        firstMatch);

                    if (findStatus < VisaNative.ViNull)
                    {
                        continue;
                    }

                    try
                    {
                        if (count == 0)
                        {
                            continue;
                        }

                        if (firstMatch.Length > 0)
                        {
                            resources.Add(firstMatch.ToString());
                        }

                        for (int index = 1; index < count; index++)
                        {
                            StringBuilder current = new(256);
                            int itemStatus = VisaNative.ViFindNext(findList, current);
                            if (itemStatus < VisaNative.ViNull)
                            {
                                break;
                            }

                            if (current.Length > 0)
                            {
                                resources.Add(current.ToString());
                            }
                        }
                    }
                    finally
                    {
                        VisaNative.ViClose(findList);
                    }
                }
            }
            finally
            {
                VisaNative.ViClose(resourceManagerSession);
            }

            return resources.ToList();
        }

        private void Configure(int timeoutMilliseconds)
        {
            SetTimeout(timeoutMilliseconds);
            SetAttribute(VisaNative.ViAttrTermChar, '\n');
            SetAttribute(VisaNative.ViAttrTermCharEnable, _usesSocketTransport ? 1u : 0u);
            SetAttribute(VisaNative.ViAttrSendEndEnable, 1);
        }

        private T ExecuteWithTemporaryTimeout<T>(int timeoutMilliseconds, Func<T> action)
        {
            EnsureNotDisposed();

            int previousTimeout = _timeoutMilliseconds;
            if (timeoutMilliseconds == previousTimeout)
            {
                return action();
            }

            SetTimeout(timeoutMilliseconds);

            try
            {
                return action();
            }
            finally
            {
                SetTimeout(previousTimeout);
            }
        }

        private string? ReadLineCore(
            int bufferLength,
            bool acceptTimeoutAsNoResponse,
            bool acceptIoErrorAsNoResponse,
            string? command)
        {
            EnsureNotDisposed();

            List<byte[]> chunks = [];

            while (true)
            {
                byte[] buffer = new byte[bufferLength];
                int status = VisaNative.ViRead(_instrumentSession, buffer, (uint)buffer.Length, out uint readCount);
                if (status != VisaNative.ViNull &&
                    status != VisaNative.ViSuccessTermChar &&
                    status != VisaNative.ViSuccessMaxCount)
                {
                    if ((acceptTimeoutAsNoResponse && status == VisaNative.ViErrorTimeout) ||
                        (acceptIoErrorAsNoResponse && status == VisaNative.ViErrorIo))
                    {
                        return null;
                    }

                    string message = string.IsNullOrWhiteSpace(command)
                        ? "Falha ao ler a resposta do instrumento."
                        : $"Falha ao ler a resposta do comando '{command}'.";
                    ThrowIfError(status, message);
                }

                if (readCount > 0)
                {
                    byte[] chunk = new byte[readCount];
                    Array.Copy(buffer, chunk, (int)readCount);
                    chunks.Add(chunk);
                }

                if (status == VisaNative.ViNull || status == VisaNative.ViSuccessTermChar)
                {
                    break;
                }
            }

            if (chunks.Count == 0)
            {
                return string.Empty;
            }

            int totalLength = chunks.Sum(chunk => chunk.Length);
            byte[] allBytes = new byte[totalLength];
            int offset = 0;
            foreach (byte[] chunk in chunks)
            {
                Array.Copy(chunk, 0, allBytes, offset, chunk.Length);
                offset += chunk.Length;
            }

            return VisaNative.DecodeAscii(allBytes, (uint)allBytes.Length).Trim();
        }

        private string ReadExactAscii(int count)
        {
            if (count <= 0)
            {
                return string.Empty;
            }

            byte[] buffer = new byte[count];
            int offset = 0;

            while (offset < count)
            {
                byte[] chunk = new byte[count - offset];
                int status = VisaNative.ViRead(_instrumentSession, chunk, (uint)chunk.Length, out uint readCount);
                if (status != VisaNative.ViNull &&
                    status != VisaNative.ViSuccessTermChar &&
                    status != VisaNative.ViSuccessMaxCount)
                {
                    ThrowIfError(status, "Falha ao ler o bloco de dados do instrumento.");
                }

                if (readCount == 0)
                {
                    throw new VisaException("O instrumento retornou um bloco de dados incompleto.", VisaNative.ViNull);
                }

                Array.Copy(chunk, 0, buffer, offset, (int)readCount);
                offset += (int)readCount;
            }

            return VisaNative.DecodeAscii(buffer, (uint)buffer.Length);
        }

        private void SetAttribute(uint attribute, uint value)
        {
            int status = VisaNative.ViSetAttribute(_instrumentSession, attribute, value);
            ThrowIfError(status, $"Falha ao configurar o atributo VISA 0x{attribute:X8}.");
        }

        private void SetTimeout(int timeoutMilliseconds)
        {
            int normalizedTimeout = Math.Max(timeoutMilliseconds, 0);
            SetAttribute(VisaNative.ViAttrTmoValue, (uint)normalizedTimeout);
            _timeoutMilliseconds = normalizedTimeout;
        }

        private int WriteCore(string command)
        {
            string payload = command.EndsWith('\n') ? command : $"{command}\n";
            byte[] bytes = Encoding.ASCII.GetBytes(payload);
            return VisaNative.ViWrite(_instrumentSession, bytes, (uint)bytes.Length, out _);
        }

        private void EnsureNotDisposed()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
        }

        private static void ThrowIfError(int status, string message)
        {
            if (status < VisaNative.ViNull)
            {
                throw new VisaException(message, status);
            }
        }
    }
}
