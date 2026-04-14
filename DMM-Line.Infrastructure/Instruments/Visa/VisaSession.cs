using System.Text;

namespace DMM_Line.Infrastructure.Instruments.Visa
{
    internal sealed class VisaSession : IDisposable
    {
        private readonly int _resourceManagerSession;
        private readonly int _instrumentSession;
        private bool _disposed;

        private VisaSession(int resourceManagerSession, int instrumentSession)
        {
            _resourceManagerSession = resourceManagerSession;
            _instrumentSession = instrumentSession;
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

                VisaSession session = new(resourceManagerSession, instrumentSession);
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

            string payload = command.EndsWith('\n') ? command : $"{command}\n";
            byte[] bytes = Encoding.ASCII.GetBytes(payload);
            int status = VisaNative.ViWrite(_instrumentSession, bytes, (uint)bytes.Length, out _);
            ThrowIfError(status, $"Falha ao escrever o comando '{command}'.");
        }

        public string ReadLine(int bufferLength = 2048)
        {
            EnsureNotDisposed();

            byte[] buffer = new byte[bufferLength];
            int status = VisaNative.ViRead(_instrumentSession, buffer, (uint)buffer.Length, out uint readCount);
            if (status != VisaNative.ViNull &&
                status != VisaNative.ViSuccessTermChar &&
                status != VisaNative.ViSuccessMaxCount)
            {
                ThrowIfError(status, "Falha ao ler a resposta do instrumento.");
            }

            return VisaNative.DecodeAscii(buffer, readCount).Trim();
        }

        public string Query(string command)
        {
            Write(command);
            return ReadLine();
        }

        public string Read()
        {
            return ReadLine();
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
            SetAttribute(VisaNative.ViAttrTmoValue, (uint)Math.Max(timeoutMilliseconds, 0));
            SetAttribute(VisaNative.ViAttrTermChar, '\n');
            SetAttribute(VisaNative.ViAttrTermCharEnable, 1);
            SetAttribute(VisaNative.ViAttrSendEndEnable, 1);
        }

        private void SetAttribute(uint attribute, uint value)
        {
            int status = VisaNative.ViSetAttribute(_instrumentSession, attribute, value);
            ThrowIfError(status, $"Falha ao configurar o atributo VISA 0x{attribute:X8}.");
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
