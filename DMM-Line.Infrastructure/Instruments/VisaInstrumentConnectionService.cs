using System.Collections.Concurrent;
using DMM_Line.Common.Instruments;
using DMM_Line.Infrastructure.Instruments.Visa;

namespace DMM_Line.Infrastructure.Instruments
{
    public sealed class VisaInstrumentConnectionService : IInstrumentConnectionService
    {
        private readonly ConcurrentDictionary<InstrumentKind, InstrumentConnectionContext> _connections = new();
        private readonly ConcurrentDictionary<InstrumentKind, Ty720ConnectionContext> _ty720Connections = new();
        public event EventHandler<InstrumentConnectionStateChangedEventArgs>? ConnectionStateChanged;

        public async Task<InstrumentConnectionResult> DetectAsync(InstrumentConnectionSettings settings, CancellationToken cancellationToken = default)
        {
            return await Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    return settings.Kind switch
                    {
                        InstrumentKind.YokogawaTy720 => DetectTy720(settings),
                        InstrumentKind.HantekHdm3065 => DetectHantek(settings),
                        _ => DetectHp(settings)
                    };
                }
                catch (Exception ex)
                {
                    return new InstrumentConnectionResult(false, ex.Message);
                }
            }, cancellationToken);
        }

        public async Task<InstrumentConnectionResult> ConnectAsync(InstrumentConnectionSettings settings, CancellationToken cancellationToken = default)
        {
            return await Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    if (settings.Kind == InstrumentKind.YokogawaTy720)
                    {
                        Ty720ConnectionContext ty720Context = CreateTy720Context(settings);

                        if (_ty720Connections.TryRemove(settings.Kind, out Ty720ConnectionContext? oldTy720Context))
                        {
                            oldTy720Context.Dispose();
                        }

                        _ty720Connections[settings.Kind] = ty720Context;
                        ConnectionStateChanged?.Invoke(
                            this,
                            new InstrumentConnectionStateChangedEventArgs(
                                settings.Kind,
                                isConnected: true,
                                ty720Context.Settings.ResourceName,
                                ty720Context.Identity));

                        return new InstrumentConnectionResult(
                            true,
                            $"TY720 conectado via {ty720Context.Settings.ResourceName}. {ty720Context.Identity}",
                            ty720Context.Identity,
                            ty720Context.Settings.ResourceName);
                    }

                    InstrumentConnectionContext newContext = settings.Kind switch
                    {
                        InstrumentKind.HantekHdm3065 => CreateHantekContext(settings),
                        InstrumentKind.Hp3478A => CreateHpContext(settings),
                        _ => CreateContext(settings)
                    };

                    if (_connections.TryRemove(settings.Kind, out InstrumentConnectionContext? oldContext))
                    {
                        oldContext.Dispose();
                    }

                    _connections[settings.Kind] = newContext;
                    ConnectionStateChanged?.Invoke(
                        this,
                        new InstrumentConnectionStateChangedEventArgs(
                            settings.Kind,
                            isConnected: true,
                            newContext.Settings.ResourceName,
                            newContext.Identity));

                    string message = settings.Kind switch
                    {
                        InstrumentKind.HantekHdm3065 when !string.IsNullOrWhiteSpace(newContext.Identity) =>
                            $"HDM3065 conectado via {newContext.Settings.ResourceName}. {newContext.Identity}",
                        InstrumentKind.HantekHdm3065 =>
                            $"HDM3065 conectado via {newContext.Settings.ResourceName}.",
                        _ => $"HP 3478A conectado via {newContext.Settings.ResourceName}."
                    };

                    return new InstrumentConnectionResult(
                        true,
                        message,
                        newContext.Identity,
                        newContext.Settings.ResourceName);
                }
                catch (Exception ex)
                {
                    return new InstrumentConnectionResult(false, ex.Message);
                }
            }, cancellationToken);
        }

        public async Task DisconnectAsync(InstrumentKind kind, CancellationToken cancellationToken = default)
        {
            await Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (_connections.TryRemove(kind, out InstrumentConnectionContext? context))
                {
                    if (kind == InstrumentKind.HantekHdm3065)
                    {
                        try
                        {
                            context.TryReturnToLocalByScpi();
                        }
                        catch
                        {
                        }
                    }
                    else if (kind == InstrumentKind.Hp3478A)
                    {
                        try
                        {
                            context.ReturnToLocal();
                        }
                        catch
                        {
                        }
                    }

                    context.Dispose();
                    ConnectionStateChanged?.Invoke(
                        this,
                        new InstrumentConnectionStateChangedEventArgs(kind, isConnected: false));
                }

                if (_ty720Connections.TryRemove(kind, out Ty720ConnectionContext? ty720Context))
                {
                    try
                    {
                        ty720Context.Session.Write("RR,0");
                    }
                    catch
                    {
                    }

                    ty720Context.Dispose();
                    ConnectionStateChanged?.Invoke(
                        this,
                        new InstrumentConnectionStateChangedEventArgs(kind, isConnected: false));
                }
            }, cancellationToken);
        }

        public async Task<string> QueryAsync(InstrumentKind kind, string command, CancellationToken cancellationToken = default)
        {
            if (kind == InstrumentKind.YokogawaTy720)
            {
                Ty720ConnectionContext ty720Context = GetRequiredTy720Context(kind);
                await ty720Context.SyncRoot.WaitAsync(cancellationToken);

                try
                {
                    return await Task.Run(
                        () => ty720Context.Session.Query(command, ty720Context.Settings.TimeoutMilliseconds),
                        cancellationToken);
                }
                finally
                {
                    ty720Context.SyncRoot.Release();
                }
            }

            InstrumentConnectionContext context = GetRequiredContext(kind);
            await context.SyncRoot.WaitAsync(cancellationToken);

            try
            {
                return await Task.Run(
                    () => ExecuteWithReconnect(context, session => session.Query(command), cancellationToken),
                    cancellationToken);
            }
            finally
            {
                context.SyncRoot.Release();
            }
        }

        public async Task<string> QueryWithTimeoutAsync(InstrumentKind kind, string command, int timeoutMilliseconds, CancellationToken cancellationToken = default)
        {
            if (kind == InstrumentKind.YokogawaTy720)
            {
                Ty720ConnectionContext ty720Context = GetRequiredTy720Context(kind);
                await ty720Context.SyncRoot.WaitAsync(cancellationToken);

                try
                {
                    return await Task.Run(
                        () => ty720Context.Session.Query(command, timeoutMilliseconds),
                        cancellationToken);
                }
                finally
                {
                    ty720Context.SyncRoot.Release();
                }
            }

            InstrumentConnectionContext context = GetRequiredContext(kind);
            await context.SyncRoot.WaitAsync(cancellationToken);

            try
            {
                return await Task.Run(
                    () => ExecuteWithReconnect(context, session => session.Query(command, timeoutMilliseconds), cancellationToken),
                    cancellationToken);
            }
            finally
            {
                context.SyncRoot.Release();
            }
        }

        public async Task<string?> TryQueryWithTimeoutAsync(InstrumentKind kind, string command, int timeoutMilliseconds, CancellationToken cancellationToken = default)
        {
            if (kind == InstrumentKind.YokogawaTy720)
            {
                Ty720ConnectionContext ty720Context = GetRequiredTy720Context(kind);
                await ty720Context.SyncRoot.WaitAsync(cancellationToken);

                try
                {
                    return await Task.Run(
                        () => ty720Context.Session.TryQuery(command, timeoutMilliseconds),
                        cancellationToken);
                }
                finally
                {
                    ty720Context.SyncRoot.Release();
                }
            }

            InstrumentConnectionContext context = GetRequiredContext(kind);
            await context.SyncRoot.WaitAsync(cancellationToken);

            try
            {
                // R? is the HDM3065's non-blocking reading-memory drain. Some USBTMC/VISA
                // combinations report VI_ERROR_IO instead of an empty response when no
                // completed reading is available yet. This status is tolerated only for
                // the read half of this specific query; write errors still propagate.
                bool acceptReadIoErrorAsNoResponse =
                    kind == InstrumentKind.HantekHdm3065 &&
                    IsHantekReadingMemoryQuery(command);

                return await Task.Run(
                    () =>
                    {
                        string? response = ExecuteWithReconnect(
                            context,
                            session => session.TryQuery(command, timeoutMilliseconds, acceptReadIoErrorAsNoResponse),
                            cancellationToken);

                        if (kind == InstrumentKind.HantekHdm3065 && response is null)
                        {
                            RecoverHantekSession(context);
                        }

                        return response;
                    },
                    cancellationToken);
            }
            finally
            {
                context.SyncRoot.Release();
            }
        }

        private static bool IsHantekReadingMemoryQuery(string command)
        {
            string trimmed = command.TrimStart();
            return trimmed.StartsWith("R?", StringComparison.OrdinalIgnoreCase) &&
                   (trimmed.Length == 2 || char.IsWhiteSpace(trimmed[2]));
        }

        private static void RecoverHantekSession(InstrumentConnectionContext context)
        {
            // A timed-out USBTMC read may leave both the transport and the trigger model
            // waiting for completion. Recovery commands are deliberately best effort: the
            // endpoint can still report VI_ERROR_IO briefly after viClear/reopen.
            context.Session.TryClear();
            _ = context.Session.TryWrite("ABOR");

            const int maximumAttempts = 2;
            for (int attempt = 0; attempt < maximumAttempts; attempt++)
            {
                context.Reconnect(refreshIdentity: false);
                context.Session.TryClear();

                if (context.Session.TryWrite("ABOR") &&
                    context.Session.TryWrite("*CLS"))
                {
                    return;
                }

                if (attempt + 1 < maximumAttempts)
                {
                    Thread.Sleep(100);
                }
            }

            // Leave a newly opened handle for the caller's fallback path even when the
            // instrument did not yet accept recovery commands.
            context.Reconnect(refreshIdentity: false);
        }

        public async Task<string> QueryBinaryBlockAsync(InstrumentKind kind, string command, CancellationToken cancellationToken = default)
        {
            if (kind == InstrumentKind.YokogawaTy720)
            {
                throw new NotSupportedException("O TY720 não suporta leitura em bloco binário.");
            }

            InstrumentConnectionContext context = GetRequiredContext(kind);
            await context.SyncRoot.WaitAsync(cancellationToken);

            try
            {
                return await Task.Run(
                    () => ExecuteWithReconnect(context, session => session.QueryBinaryBlock(command), cancellationToken),
                    cancellationToken);
            }
            finally
            {
                context.SyncRoot.Release();
            }
        }

        public async Task<string> ReadAsync(InstrumentKind kind, CancellationToken cancellationToken = default)
        {
            if (kind == InstrumentKind.YokogawaTy720)
            {
                Ty720ConnectionContext ty720Context = GetRequiredTy720Context(kind);
                await ty720Context.SyncRoot.WaitAsync(cancellationToken);

                try
                {
                    return await Task.Run(
                        () => ty720Context.Session.Read(),
                        cancellationToken);
                }
                finally
                {
                    ty720Context.SyncRoot.Release();
                }
            }

            InstrumentConnectionContext context = GetRequiredContext(kind);
            await context.SyncRoot.WaitAsync(cancellationToken);

            try
            {
                return await Task.Run(
                    () => ExecuteWithReconnect(context, session => session.Read(), cancellationToken),
                    cancellationToken);
            }
            finally
            {
                context.SyncRoot.Release();
            }
        }

        public async Task TriggerAsync(InstrumentKind kind, CancellationToken cancellationToken = default)
        {
            if (kind == InstrumentKind.YokogawaTy720)
            {
                return;
            }

            InstrumentConnectionContext context = GetRequiredContext(kind);
            await context.SyncRoot.WaitAsync(cancellationToken);

            try
            {
                await Task.Run(
                    () =>
                    {
                        ExecuteWithReconnect(
                            context,
                            session =>
                            {
                                session.AssertTrigger();
                                return string.Empty;
                            },
                            cancellationToken);
                    },
                    cancellationToken);
            }
            finally
            {
                context.SyncRoot.Release();
            }
        }

        public async Task WriteAsync(InstrumentKind kind, string command, CancellationToken cancellationToken = default)
        {
            if (kind == InstrumentKind.YokogawaTy720)
            {
                Ty720ConnectionContext ty720Context = GetRequiredTy720Context(kind);
                await ty720Context.SyncRoot.WaitAsync(cancellationToken);

                try
                {
                    await Task.Run(
                        () => ty720Context.Session.Write(command),
                        cancellationToken);
                }
                finally
                {
                    ty720Context.SyncRoot.Release();
                }

                return;
            }

            InstrumentConnectionContext context = GetRequiredContext(kind);
            await context.SyncRoot.WaitAsync(cancellationToken);

            try
            {
                await Task.Run(
                    () =>
                    {
                        ExecuteWithReconnect(
                            context,
                            session =>
                            {
                                session.Write(command);
                                return string.Empty;
                            },
                            cancellationToken);
                    },
                    cancellationToken);
            }
            finally
            {
                context.SyncRoot.Release();
            }
        }

        public bool IsConnected(InstrumentKind kind)
        {
            return _connections.ContainsKey(kind) || _ty720Connections.ContainsKey(kind);
        }

        private static InstrumentConnectionResult DetectTy720(InstrumentConnectionSettings settings)
        {
            List<string> candidates = BuildTy720Candidates(settings).ToList();
            List<string> failures = new();

            foreach (string candidate in candidates)
            {
                try
                {
                    using Ty720SerialSession session = new(candidate, settings.TimeoutMilliseconds);
                    string? response = session.TryQuery("RR,1", settings.TimeoutMilliseconds);
                    if (!string.IsNullOrWhiteSpace(response) &&
                        response.StartsWith("RR,", StringComparison.OrdinalIgnoreCase))
                    {
                        return new InstrumentConnectionResult(
                            true,
                            $"TY720 detectado em {candidate}.",
                            "Yokogawa,TY720,Serial,92015",
                            candidate);
                    }
                }
                catch (Exception ex)
                {
                    failures.Add($"{candidate}: {ex.Message}");
                }
            }

            if (candidates.Count == 0)
            {
                return new InstrumentConnectionResult(
                    false,
                    "Nenhuma porta serial foi encontrada para procurar o TY720.");
            }

            string details = failures.Count > 0
                ? $" Tentativas: {string.Join(" | ", failures.Take(3))}"
                : string.Empty;

            return new InstrumentConnectionResult(
                false,
                $"Nenhum TY720 respondeu nas portas seriais disponíveis.{details}");
        }

        private static InstrumentConnectionResult DetectHp(InstrumentConnectionSettings settings)
        {
            List<string> candidates = BuildHpCandidates(settings).ToList();
            List<string> failures = new();

            foreach (string candidate in candidates)
            {
                try
                {
                    using VisaSession _ = VisaSession.Open(candidate, settings.TimeoutMilliseconds);
                    return new InstrumentConnectionResult(
                        true,
                        $"Sessao GPIB VISA aberta com sucesso em {candidate}.",
                        ResolvedResourceName: candidate);
                }
                catch (Exception ex)
                {
                    failures.Add($"{candidate}: {ex.Message}");
                }
            }

            if (candidates.Count == 0)
            {
                return new InstrumentConnectionResult(
                    false,
                    "Nenhum recurso GPIB VISA foi encontrado para procurar o HP 3478A.");
            }

            string details = failures.Count > 0
                ? $" Tentativas: {string.Join(" | ", failures.Take(3))}"
                : string.Empty;

            return new InstrumentConnectionResult(
                false,
                $"Nenhum recurso GPIB VISA compativel foi encontrado para o HP 3478A.{details}");
        }

        private static InstrumentConnectionResult DetectHantek(InstrumentConnectionSettings settings)
        {
            List<string> candidates = BuildHantekCandidates(settings).ToList();
            List<string> failures = new();

            foreach (string candidate in candidates)
            {
                try
                {
                    using VisaSession session = VisaSession.Open(candidate, settings.TimeoutMilliseconds);
                    string? identity = TryQueryIdentity(InstrumentKind.HantekHdm3065, session);
                    if (!string.IsNullOrWhiteSpace(identity) &&
                        identity.IndexOf("HDM", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return new InstrumentConnectionResult(
                            true,
                            $"HDM3065 detectado: {identity}",
                            identity,
                            candidate);
                    }
                }
                catch (Exception ex)
                {
                    failures.Add($"{candidate}: {ex.Message}");
                }
            }

            if (candidates.Count == 0)
            {
                return new InstrumentConnectionResult(
                    false,
                    "Nenhum recurso VISA foi encontrado para procurar o HDM3065.");
            }

            string details = failures.Count > 0
                ? $" Tentativas: {string.Join(" | ", failures.Take(3))}"
                : string.Empty;

            return new InstrumentConnectionResult(
                false,
                $"Nenhum HDM3065 foi identificado nos recursos VISA disponiveis.{details}");
        }

        private static InstrumentConnectionContext CreateHantekContext(InstrumentConnectionSettings settings)
        {
            InstrumentConnectionResult detection = DetectHantek(settings);
            if (!detection.Success)
            {
                throw new InvalidOperationException(detection.Message);
            }

            string resolvedResource = detection.ResolvedResourceName ?? settings.ResourceName;
            InstrumentConnectionSettings normalizedSettings = settings with { ResourceName = resolvedResource };
            VisaSession session = VisaSession.Open(resolvedResource, settings.TimeoutMilliseconds);
            string? identity = TryQueryIdentity(InstrumentKind.HantekHdm3065, session);

            if (string.IsNullOrWhiteSpace(identity) ||
                identity.IndexOf("HDM", StringComparison.OrdinalIgnoreCase) < 0)
            {
                session.Dispose();
                throw new InvalidOperationException("O instrumento conectado nao retornou uma identificacao compativel com o HDM3065.");
            }

            InitializeHantekSession(session);

            return new InstrumentConnectionContext(normalizedSettings, session, identity, autoReconnect: true);
        }

        private static InstrumentConnectionContext CreateContext(InstrumentConnectionSettings settings)
        {
            VisaSession session = VisaSession.Open(settings.ResourceName, settings.TimeoutMilliseconds);
            if (settings.Kind == InstrumentKind.Hp3478A)
            {
                InitializeHpSession(session);
            }

            return new InstrumentConnectionContext(settings, session, identity: null, autoReconnect: false);
        }

        private static InstrumentConnectionContext CreateHpContext(InstrumentConnectionSettings settings)
        {
            InstrumentConnectionResult detection = DetectHp(settings);
            if (!detection.Success)
            {
                throw new InvalidOperationException(detection.Message);
            }

            string resolvedResource = detection.ResolvedResourceName ?? settings.ResourceName;
            InstrumentConnectionSettings normalizedSettings = settings with { ResourceName = resolvedResource };
            VisaSession session = VisaSession.Open(resolvedResource, settings.TimeoutMilliseconds);
            InitializeHpSession(session);
            return new InstrumentConnectionContext(normalizedSettings, session, identity: null, autoReconnect: false);
        }

        private static Ty720ConnectionContext CreateTy720Context(InstrumentConnectionSettings settings)
        {
            InstrumentConnectionResult detection = DetectTy720(settings);
            if (!detection.Success)
            {
                throw new InvalidOperationException(detection.Message);
            }

            string resolvedResource = detection.ResolvedResourceName ?? settings.ResourceName;
            InstrumentConnectionSettings normalizedSettings = settings with { ResourceName = resolvedResource };
            Ty720SerialSession session = new(resolvedResource, settings.TimeoutMilliseconds);
            _ = session.TryQuery("RR,0", Math.Min(settings.TimeoutMilliseconds, 1000));
            return new Ty720ConnectionContext(normalizedSettings, session, detection.Identity ?? "Yokogawa,TY720,Serial,92015");
        }

        private static IEnumerable<string> BuildHantekCandidates(InstrumentConnectionSettings settings)
        {
            string trimmed = settings.ResourceName.Trim();
            bool hasConcreteResource = !string.IsNullOrWhiteSpace(trimmed) &&
                                       !trimmed.Contains("0x0000", StringComparison.OrdinalIgnoreCase);

            if (hasConcreteResource)
            {
                yield return trimmed;
            }

            foreach (string resource in VisaSession.FindResources("USB?*INSTR", "?*SOCKET"))
            {
                if (!string.Equals(resource, trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    yield return resource;
                }
            }
        }

        private static IEnumerable<string> BuildHpCandidates(InstrumentConnectionSettings settings)
        {
            string trimmed = settings.ResourceName.Trim();
            string? requestedPrimaryAddress = TryExtractGpibPrimaryAddress(trimmed);
            HashSet<string> yielded = new(StringComparer.OrdinalIgnoreCase);

            if (!string.IsNullOrWhiteSpace(trimmed))
            {
                yielded.Add(trimmed);
                yield return trimmed;
            }

            IReadOnlyList<string> resources = VisaSession.FindResources("GPIB?*INSTR");

            foreach (string resource in resources)
            {
                if (requestedPrimaryAddress is not null &&
                    resource.EndsWith($"::{requestedPrimaryAddress}::INSTR", StringComparison.OrdinalIgnoreCase) &&
                    yielded.Add(resource))
                {
                    yield return resource;
                }
            }

            foreach (string resource in resources)
            {
                if (yielded.Add(resource))
                {
                    yield return resource;
                }
            }
        }

        private static IEnumerable<string> BuildTy720Candidates(InstrumentConnectionSettings settings)
        {
            string trimmed = settings.ResourceName.Trim();
            HashSet<string> yielded = new(StringComparer.OrdinalIgnoreCase);

            if (!string.IsNullOrWhiteSpace(trimmed))
            {
                yielded.Add(trimmed);
                yield return trimmed;
            }

            foreach (string portName in Ty720SerialSession.FindPorts())
            {
                if (yielded.Add(portName))
                {
                    yield return portName;
                }
            }
        }

        private static string? TryExtractGpibPrimaryAddress(string resourceName)
        {
            if (string.IsNullOrWhiteSpace(resourceName))
            {
                return null;
            }

            string[] parts = resourceName.Split("::", StringSplitOptions.RemoveEmptyEntries);
            return parts.Length >= 2 && int.TryParse(parts[1], out _)
                ? parts[1]
                : null;
        }

        private static string? TryQueryIdentity(InstrumentKind kind, VisaSession session)
        {
            try
            {
                return kind == InstrumentKind.HantekHdm3065
                    ? session.Query("*IDN?")
                    : null;
            }
            catch
            {
                return null;
            }
        }

        private static void InitializeHantekSession(VisaSession session)
        {
            session.Write("*CLS");
        }

        private static void InitializeHpSession(VisaSession session)
        {
            session.AssertRemote();
        }

        private static T ExecuteWithReconnect<T>(
            InstrumentConnectionContext context,
            Func<VisaSession, T> operation,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                return operation(context.Session);
            }
            catch (VisaException ex) when (
                context.AutoReconnect &&
                (ex.IsConnectionLost || ex.IsIoError))
            {
                context.Reconnect();
                return operation(context.Session);
            }
        }

        private InstrumentConnectionContext GetRequiredContext(InstrumentKind kind)
        {
            if (_connections.TryGetValue(kind, out InstrumentConnectionContext? context))
            {
                return context;
            }

            throw new InvalidOperationException($"O instrumento '{kind}' nao esta conectado.");
        }

        private Ty720ConnectionContext GetRequiredTy720Context(InstrumentKind kind)
        {
            if (_ty720Connections.TryGetValue(kind, out Ty720ConnectionContext? context))
            {
                return context;
            }

            throw new InvalidOperationException($"O instrumento '{kind}' nao esta conectado.");
        }

        private sealed class InstrumentConnectionContext : IDisposable
        {
            public InstrumentConnectionContext(
                InstrumentConnectionSettings settings,
                VisaSession session,
                string? identity,
                bool autoReconnect)
            {
                Settings = settings;
                Session = session;
                Identity = identity;
                AutoReconnect = autoReconnect;
            }

            public InstrumentConnectionSettings Settings { get; }

            public VisaSession Session { get; private set; }

            public string? Identity { get; private set; }

            public bool AutoReconnect { get; }

            public SemaphoreSlim SyncRoot { get; } = new(1, 1);

            public void Reconnect(bool refreshIdentity = true)
            {
                Session.Dispose();
                Session = VisaSession.Open(Settings.ResourceName, Settings.TimeoutMilliseconds);
                if (refreshIdentity)
                {
                    Identity = TryQueryIdentity(Settings.Kind, Session);
                }
            }

            public void Dispose()
            {
                Session.Dispose();
                SyncRoot.Dispose();
            }

            public void ReturnToLocal()
            {
                Session.ReturnToLocal();
            }

            public void TryReturnToLocalByScpi()
            {
                Session.TryReturnToLocalByScpi();
            }
        }

        private sealed class Ty720ConnectionContext : IDisposable
        {
            public Ty720ConnectionContext(
                InstrumentConnectionSettings settings,
                Ty720SerialSession session,
                string identity)
            {
                Settings = settings;
                Session = session;
                Identity = identity;
            }

            public InstrumentConnectionSettings Settings { get; }

            public Ty720SerialSession Session { get; }

            public string Identity { get; }

            public SemaphoreSlim SyncRoot { get; } = new(1, 1);

            public void Dispose()
            {
                Session.Dispose();
                SyncRoot.Dispose();
            }
        }
    }
}
