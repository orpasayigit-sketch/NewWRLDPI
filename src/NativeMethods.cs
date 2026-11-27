// NewWRLDDPI - WinDivert P/Invoke katmani
// WinDivert 2.2.x icin yonetilen (managed) baglayici.
// WinDivert, Basil00 tarafindan gelistirilen acik kaynakli bir paket yakalama
// kutuphanesidir (LGPLv3 / GPLv2). Bu dosya yalnizca yerel fonksiyonlari C#'a tasir.
using System;
using System.Runtime.InteropServices;

namespace NewWRLDDPI
{
    // WinDivert katman turleri
    internal enum WinDivertLayer
    {
        Network = 0,
        NetworkForward = 1,
        Flow = 2,
        Socket = 3,
        Reflect = 4
    }

    // WinDivertOpen bayraklari
    [Flags]
    internal enum WinDivertFlags : ulong
    {
        None = 0,
        Sniff = 0x0001,
        Drop = 0x0002,
        RecvOnly = 0x0004,
        SendOnly = 0x0008,
        NoInstall = 0x0010,
        Fragments = 0x0020
    }

    internal enum WinDivertShutdown
    {
        Recv = 0x1,
        Send = 0x2,
        Both = 0x3
    }

    internal static class NativeMethods
    {
        // WINDIVERT_ADDRESS yapisinin toplam boyutu (2.2.x) = 80 bayt.
        // Alanlari dogrudan yorumlamak yerine ham tampon olarak tutup,
        // gerekli bit bayraklarini (ofset 8'deki 32-bit alan) elle okuyoruz.
        public const int WINDIVERT_ADDRESS_SIZE = 80;

        // Maksimum paket boyutu: 40 + 0xFFFF (bkz. windivert.h WINDIVERT_MTU_MAX)
        public const int WINDIVERT_MTU_MAX = 40 + 0xFFFF;

        [DllImport("WinDivert.dll", SetLastError = true, CharSet = CharSet.Ansi,
            CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr WinDivertOpen(
            [MarshalAs(UnmanagedType.LPStr)] string filter,
            WinDivertLayer layer,
            short priority,
            WinDivertFlags flags);

        [DllImport("WinDivert.dll", SetLastError = true, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WinDivertRecv(
            IntPtr handle,
            byte[] pPacket,
            uint packetLen,
            out uint recvLen,
            byte[] pAddr);

        [DllImport("WinDivert.dll", SetLastError = true, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WinDivertSend(
            IntPtr handle,
            byte[] pPacket,
            uint packetLen,
            out uint sendLen,
            byte[] pAddr);

        [DllImport("WinDivert.dll", SetLastError = true, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WinDivertShutdown(IntPtr handle, WinDivertShutdown how);

        [DllImport("WinDivert.dll", SetLastError = true, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WinDivertClose(IntPtr handle);

        [DllImport("WinDivert.dll", SetLastError = true, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WinDivertHelperCalcChecksums(
            byte[] pPacket,
            uint packetLen,
            byte[] pAddr,
            ulong flags);

        // --- kernel32: DLL arama yolunu exe klasorune sabitlemek icin ---
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetDllDirectory(string lpPathName);

        public static readonly IntPtr INVALID_HANDLE_VALUE = new IntPtr(-1);

        // WINDIVERT_ADDRESS ham tamponundaki bayrak alani ofset 8'de baslar.
        // Bit sirasi (LSB'den): Layer(8), Event(8), Sniffed(1), Outbound(1),
        // Loopback(1), Impostor(1), IPv6(1), IPChecksum(1), TCPChecksum(1), UDPChecksum(1)
        private const int FLAGS_OFFSET = 8;

        private static uint GetFlags(byte[] addr)
        {
            return (uint)(addr[FLAGS_OFFSET]
                | (addr[FLAGS_OFFSET + 1] << 8)
                | (addr[FLAGS_OFFSET + 2] << 16)
                | (addr[FLAGS_OFFSET + 3] << 24));
        }

        public static bool AddrOutbound(byte[] addr)
        {
            return (GetFlags(addr) & (1u << 17)) != 0;
        }

        public static bool AddrIPv6(byte[] addr)
        {
            return (GetFlags(addr) & (1u << 20)) != 0;
        }
    }
}
