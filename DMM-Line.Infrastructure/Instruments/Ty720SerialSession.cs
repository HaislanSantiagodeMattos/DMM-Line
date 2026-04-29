using System.IO.Ports;
using System.Text;

namespace DMM_Line.Infrastructure.Instruments
{
    internal sealed class Ty720SerialSession : IDisposable
    {
        private readonly SerialPort _serialPort;

        public Ty720SerialSession(string portName, int timeoutMilliseconds)
        {
            _serialPort = new SerialPort(portName)
            {
                BaudRate = 9600,
                Parity = Parity.None,
                DataBits = 8,
                StopBits = StopBits.Two,
                Handshake = Handshake.None,
                NewLine = "\r\n",
                ReadTimeout = timeoutMilliseconds,
                WriteTimeout = timeoutMilliseconds,
                Encoding = Encoding.ASCII
            };

            _serialPort.Open();
            PortName = portName;
        }

        public string PortName { get; }

        public static IReadOnlyList<string> FindPorts()
        {
            return SerialPort.GetPortNames()
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        public string Query(string command, int? timeoutMilliseconds = null)
        {
            if (timeoutMilliseconds.HasValue)
            {
                _serialPort.ReadTimeout = timeoutMilliseconds.Value;
                _serialPort.WriteTimeout = timeoutMilliseconds.Value;
            }

            _serialPort.DiscardInBuffer();
            _serialPort.DiscardOutBuffer();
            _serialPort.Write($"{command}\r\n");
            return _serialPort.ReadLine().Trim();
        }

        public string? TryQuery(string command, int timeoutMilliseconds)
        {
            try
            {
                return Query(command, timeoutMilliseconds);
            }
            catch (TimeoutException)
            {
                return null;
            }
        }

        public void Write(string command)
        {
            _serialPort.Write($"{command}\r\n");
        }

        public string Read()
        {
            return _serialPort.ReadLine().Trim();
        }

        public void Dispose()
        {
            try
            {
                if (_serialPort.IsOpen)
                {
                    _serialPort.Close();
                }
            }
            finally
            {
                _serialPort.Dispose();
            }
        }
    }
}
