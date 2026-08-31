using System.Runtime.InteropServices;
using System.Text;

namespace DMM_Line.Infrastructure.Instruments.Visa
{
    internal static class VisaNative
    {
        internal const string LibraryName = "visa32.dll";

        internal const int ViNull = 0;
        internal const uint ViNoLock = 0;
        internal const uint ViTmoImmediate = 0;
        internal const uint ViAttrTmoValue = 0x3FFF001A;
        internal const uint ViAttrTermChar = 0x3FFF0018;
        internal const uint ViAttrTermCharEnable = 0x3FFF0038;
        internal const uint ViAttrSendEndEnable = 0x3FFF0016;
        internal const int ViSuccessTermChar = 0x3FFF0005;
        internal const int ViSuccessMaxCount = 0x3FFF0006;
        internal const int ViErrorTimeout = unchecked((int)0xBFFF0015);
        internal const int ViErrorIo = unchecked((int)0xBFFF003E);

        [DllImport(LibraryName, EntryPoint = "viOpenDefaultRM", CallingConvention = CallingConvention.StdCall)]
        internal static extern int ViOpenDefaultResourceManager(out int session);

        [DllImport(LibraryName, EntryPoint = "viOpen", CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        internal static extern int ViOpen(
            int resourceManagerSession,
            string resourceName,
            uint accessMode,
            uint timeoutMilliseconds,
            out int instrumentSession);

        [DllImport(LibraryName, EntryPoint = "viClose", CallingConvention = CallingConvention.StdCall)]
        internal static extern int ViClose(int session);

        [DllImport(LibraryName, EntryPoint = "viSetAttribute", CallingConvention = CallingConvention.StdCall)]
        internal static extern int ViSetAttribute(int session, uint attribute, uint value);

        [DllImport(LibraryName, EntryPoint = "viWrite", CallingConvention = CallingConvention.StdCall)]
        internal static extern int ViWrite(int session, byte[] buffer, uint count, out uint returnCount);

        [DllImport(LibraryName, EntryPoint = "viRead", CallingConvention = CallingConvention.StdCall)]
        internal static extern int ViRead(int session, byte[] buffer, uint count, out uint returnCount);

        [DllImport(LibraryName, EntryPoint = "viClear", CallingConvention = CallingConvention.StdCall)]
        internal static extern int ViClear(int session);

        [DllImport(LibraryName, EntryPoint = "viAssertTrigger", CallingConvention = CallingConvention.StdCall)]
        internal static extern int ViAssertTrigger(int session, short protocol);

        [DllImport(LibraryName, EntryPoint = "viFindRsrc", CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        internal static extern int ViFindResource(
            int session,
            string expression,
            out int findList,
            out uint returnCount,
            StringBuilder description);

        [DllImport(LibraryName, EntryPoint = "viFindNext", CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
        internal static extern int ViFindNext(int findList, StringBuilder description);

        [DllImport(LibraryName, EntryPoint = "viGpibControlREN", CallingConvention = CallingConvention.StdCall)]
        internal static extern int ViGpibControlRen(int session, short mode);

        internal const short ViGpibRenDeassert = 0;
        internal const short ViGpibRenAssert = 1;
        internal const short ViGpibRenDeassertGtl = 2;
        internal const short ViTrigProtDefault = 0;

        internal static string DecodeAscii(byte[] buffer, uint count)
        {
            return Encoding.ASCII.GetString(buffer, 0, checked((int)count));
        }
    }
}
