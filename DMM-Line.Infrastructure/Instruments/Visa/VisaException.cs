namespace DMM_Line.Infrastructure.Instruments.Visa
{
    internal sealed class VisaException : Exception
    {
        public VisaException(string message, int status, string? statusDescription = null)
            : base(BuildMessage(message, status, statusDescription))
        {
            Status = status;
        }

        public int Status { get; }

        public bool IsTimeout =>
            Status == unchecked((int)0xBFFF0015);

        public bool IsIoError =>
            Status == unchecked((int)0xBFFF003E);

        public bool IsConnectionLost =>
            Status == unchecked((int)0xBFFF00A6) ||
            Status == unchecked((int)0xBFFF000E);

        private static string BuildMessage(string message, int status, string? statusDescription)
        {
            string? description = !string.IsNullOrWhiteSpace(statusDescription)
                ? statusDescription.Trim()
                : GetKnownStatusDescription(status);

            string statusText = $"0x{status:X8}";
            return string.IsNullOrWhiteSpace(description)
                ? $"{message} (VISA status: {statusText})"
                : $"{message} (VISA status: {statusText}, {description})";
        }

        private static string? GetKnownStatusDescription(int status)
        {
            return status switch
            {
                unchecked((int)0xBFFF0011) => "VI_ERROR_RSRC_NFOUND: recurso VISA não encontrado ou indisponível.",
                unchecked((int)0xBFFF0015) => "VI_ERROR_TMO: tempo limite excedido.",
                unchecked((int)0xBFFF003E) => "VI_ERROR_IO: falha genérica durante a transferência de E/S.",
                unchecked((int)0xBFFF0060) => "VI_ERROR_NCIC: interface GPIB não está como Controller-In-Charge.",
                unchecked((int)0xBFFF0072) => "VI_ERROR_RSRC_BUSY: recurso VISA ocupado.",
                unchecked((int)0xBFFF00A6) => "VI_ERROR_CONN_LOST: conexão perdida.",
                unchecked((int)0xBFFF00A8) => "VI_ERROR_NPERMISSION: sem permissão para acessar o recurso.",
                _ => null
            };
        }
    }
}
