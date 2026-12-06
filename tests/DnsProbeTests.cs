// NewWRLDPI - DnsProbe saf kisim testleri (STUN istegi kurma ve yanit ayristirma)
using System;
using System.Net;

namespace NewWRLDPI.Tests
{
    internal static class DnsProbeTests
    {
        public static void Register()
        {
            TestRunner.Add("Stun.BuildBinding: 20 bayt, magic cookie, islem kimligi", Build);
            TestRunner.Add("Stun.ParseMapped: XOR-MAPPED-ADDRESS IPv4 cozulur", ParseXor);
            TestRunner.Add("Stun.ParseMapped: yanlis islem kimligi / kisa paket -> null", ParseBad);
        }

        private static readonly byte[] Tx = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 };

        private static void Build()
        {
            byte[] req = Stun.BuildBinding(Tx);
            Assert.Equal(20, req.Length, "uzunluk");
            Assert.Equal(0x00, req[0], "tip ust bayt");
            Assert.Equal(0x01, req[1], "Binding Request");
            Assert.Equal(0, (req[2] << 8) | req[3], "mesaj uzunlugu 0");
            Assert.BytesEqual(new byte[] { 0x21, 0x12, 0xA4, 0x42 }, 0, req, 4, 4, "magic cookie");
            Assert.BytesEqual(Tx, 0, req, 8, 12, "islem kimligi");
        }

        private static byte[] Response(byte[] tx, int family, byte[] xport, byte[] xaddr)
        {
            int alen = 4 + xaddr.Length;
            var r = new byte[20 + 4 + alen];
            r[0] = 0x01; r[1] = 0x01;                                 // Binding Success
            r[2] = (byte)((4 + alen) >> 8); r[3] = (byte)(4 + alen);
            r[4] = 0x21; r[5] = 0x12; r[6] = 0xA4; r[7] = 0x42;
            Array.Copy(tx, 0, r, 8, 12);
            r[20] = 0x00; r[21] = 0x20;                               // XOR-MAPPED-ADDRESS
            r[22] = (byte)(alen >> 8); r[23] = (byte)alen;
            r[24] = 0; r[25] = (byte)family;
            r[26] = xport[0]; r[27] = xport[1];
            Array.Copy(xaddr, 0, r, 28, xaddr.Length);
            return r;
        }

        private static void ParseXor()
        {
            // Gercek adres 85.1.2.3:51234. XOR: port ^ 0x2112, adres ^ 0x2112A442.
            int port = 51234 ^ 0x2112;
            byte[] xport = { (byte)(port >> 8), (byte)port };
            byte[] xaddr = { (byte)(85 ^ 0x21), (byte)(1 ^ 0x12), (byte)(2 ^ 0xA4), (byte)(3 ^ 0x42) };
            IPEndPoint ep = Stun.ParseMapped(Response(Tx, 1, xport, xaddr), Tx);
            Assert.NotNull(ep, "uc nokta");
            Assert.Equal("85.1.2.3", ep.Address.ToString(), "adres");
            Assert.Equal(51234, ep.Port, "port");
        }

        private static void ParseBad()
        {
            byte[] other = { 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9 };
            byte[] ok = Response(Tx, 1, new byte[] { 0, 0 }, new byte[] { 0, 0, 0, 0 });
            Assert.Null(Stun.ParseMapped(ok, other), "islem kimligi uyusmaz");
            Assert.Null(Stun.ParseMapped(new byte[10], Tx), "kisa paket");
            Assert.Null(Stun.ParseMapped(null, Tx), "null");
        }
    }
}
