namespace DMM_Line.Infrastructure.Instruments.Visa
{
    internal sealed class VisaException : Exception
    {
        public VisaException(string message, int status)
            : base($"{message} (VISA status: 0x{status:X8})")
        {
            Status = status;
        }

        public int Status { get; }

        public bool IsTimeout =>
            Status == unchecked((int)0xBFFF0015);

        public bool IsConnectionLost =>
            Status == unchecked((int)0xBFFF00A6) ||
            Status == unchecked((int)0xBFFF003E) ||
            Status == unchecked((int)0xBFFF000E);
    }
}
