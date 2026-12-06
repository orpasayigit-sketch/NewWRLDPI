// NewWRLDPI - DnsMessage testleri (DNS tel bicimi: sorgu kurma, yanit ayristirma)
using System;
using System.Collections.Generic;
using System.Net;

namespace NewWRLDPI.Tests
{
    internal static class DnsMessageTests
    {
        public static void Register()
        {
            TestRunner.Add("DnsMessage.BuildQuery: bilinen vektor (EDNS yok)", Build_Known);
            TestRunner.Add("DnsMessage.BuildQuery: EDNS0 OPT kaydi eklenir", Build_Edns);
            TestRunner.Add("DnsMessage.Parse: sikistirilmis CNAME + A yaniti", Parse_Compressed);
            TestRunner.Add("DnsMessage.Parse: NXDOMAIN rcode 3, yanit yok", Parse_Nxdomain);
            TestRunner.Add("DnsMessage.Parse: TC biti", Parse_Tc);
            TestRunner.Add("DnsMessage.Parse: AAAA adresi", Parse_Aaaa);
            TestRunner.Add("DnsMessage.Parse: bozuk girdi null, firlatmaz", Parse_Malformed);
            TestRunner.Add("DnsMessage.SetId/GetId: kimlik degisir", Id_RoundTrip);
            TestRunner.Add("DnsMessage.Truncate: uzun yanit TC ile kisalir", Truncate_Long);
            TestRunner.Add("DnsMessage.Truncate: kisa yanit aynen kalir", Truncate_Short);
            TestRunner.Add("DnsMessage.QuestionKey: buyuk/kucuk harf duyarsiz", Key_CaseFold);
            TestRunner.Add("DnsMessage.EdnsUdpSize: OPT yoksa 512, varsa ilan edilen", Edns_Size);
        }

        // --- yardimcilar ---
        private static byte[] Cat(params byte[][] parts)
        {
            var l = new List<byte>();
            foreach (var p in parts) l.AddRange(p);
            return l.ToArray();
        }
        private static byte[] U16(int v) { return new byte[] { (byte)(v >> 8), (byte)v }; }
        private static byte[] U32(long v) { return new byte[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v }; }
        private static byte[] Hdr(int id, int flags, int qd, int an, int ns, int ar)
        {
            return Cat(U16(id), U16(flags), U16(qd), U16(an), U16(ns), U16(ar));
        }
        // 7"example"3"com"0
        private static readonly byte[] ExampleCom =
        {
            7, (byte)'e', (byte)'x', (byte)'a', (byte)'m', (byte)'p', (byte)'l', (byte)'e',
            3, (byte)'c', (byte)'o', (byte)'m', 0
        };
        private static byte[] Question(byte[] name, int type) { return Cat(name, U16(type), U16(1)); }

        // Soru example.com A; cevap1 CNAME -> www.example.com (sikistirilmis), cevap2 A 93.184.216.34
        private static byte[] CompressedResponse()
        {
            byte[] q = Question(ExampleCom, 1);                      // 12..29
            byte[] a1 = Cat(new byte[] { 0xC0, 0x0C }, U16(5), U16(1), U32(300), U16(6),
                            new byte[] { 3, (byte)'w', (byte)'w', (byte)'w', 0xC0, 0x0C });   // 29..47, rdata @41
            byte[] a2 = Cat(new byte[] { 0xC0, 41 }, U16(1), U16(1), U32(60), U16(4),
                            new byte[] { 93, 184, 216, 34 });
            return Cat(Hdr(0xABCD, 0x8180, 1, 2, 0, 0), q, a1, a2);
        }

        private static void Build_Known()
        {
            byte[] w = DnsMessage.BuildQuery("example.com", DnsMessage.TypeA, 0x1234, false);
            byte[] expected = Cat(Hdr(0x1234, 0x0100, 1, 0, 0, 0), Question(ExampleCom, 1));
            Assert.Equal(expected.Length, w.Length, "uzunluk");
            Assert.BytesEqual(expected, 0, w, 0, expected.Length, "bayt dizisi");
        }

        private static void Build_Edns()
        {
            byte[] w = DnsMessage.BuildQuery("example.com", DnsMessage.TypeA, 1, true);
            byte[] opt = Cat(new byte[] { 0 }, U16(41), U16(4096), U32(0), U16(0));
            byte[] expected = Cat(Hdr(1, 0x0100, 1, 0, 0, 1), Question(ExampleCom, 1), opt);
            Assert.Equal(expected.Length, w.Length, "uzunluk");
            Assert.BytesEqual(expected, 0, w, 0, expected.Length, "OPT kaydi");
            Assert.Equal(4096, DnsMessage.EdnsUdpSize(w), "ilan edilen UDP boyutu");
        }

        private static void Parse_Compressed()
        {
            var r = DnsMessage.Parse(CompressedResponse());
            Assert.NotNull(r, "yanit");
            Assert.Equal(0xABCD, r.Id, "id");
            Assert.Equal(0, r.Rcode, "rcode");
            Assert.False(r.Tc, "tc");
            Assert.Equal("example.com", r.QName, "soru adi");
            Assert.Equal(1, r.QType, "soru tipi");
            Assert.Equal(2, r.Answers.Count, "cevap sayisi");
            Assert.Equal(DnsMessage.TypeCname, r.Answers[0].Type, "cevap1 tipi");
            Assert.Equal("example.com", r.Answers[0].Name, "cevap1 adi (isaretci)");
            Assert.Equal("www.example.com", r.Answers[0].Target, "cevap1 CNAME hedefi");
            Assert.Equal(300, r.Answers[0].Ttl, "cevap1 ttl");
            Assert.Equal(DnsMessage.TypeA, r.Answers[1].Type, "cevap2 tipi");
            Assert.Equal("www.example.com", r.Answers[1].Name, "cevap2 adi (rdata icine isaretci)");
            Assert.Equal("93.184.216.34", r.Answers[1].Address.ToString(), "cevap2 adres");
            Assert.Equal(60, r.MinTtl, "en kucuk ttl");
            var ips = r.Addresses();
            Assert.Equal(1, ips.Count, "Addresses yalnizca A/AAAA");
        }

        private static void Parse_Nxdomain()
        {
            var r = DnsMessage.Parse(Cat(Hdr(7, 0x8183, 1, 0, 0, 0), Question(ExampleCom, 1)));
            Assert.NotNull(r, "yanit");
            Assert.Equal(3, r.Rcode, "rcode NXDOMAIN");
            Assert.Equal(0, r.Answers.Count, "cevap yok");
            Assert.Equal(0, r.MinTtl, "ttl yok -> 0");
        }

        private static void Parse_Tc()
        {
            var r = DnsMessage.Parse(Cat(Hdr(7, 0x8380, 1, 0, 0, 0), Question(ExampleCom, 1)));
            Assert.NotNull(r, "yanit");
            Assert.True(r.Tc, "TC biti okunur");
        }

        private static void Parse_Aaaa()
        {
            byte[] v6 = IPAddress.Parse("2606:4700:4700::1111").GetAddressBytes();
            byte[] a = Cat(new byte[] { 0xC0, 0x0C }, U16(28), U16(1), U32(10), U16(16), v6);
            var r = DnsMessage.Parse(Cat(Hdr(1, 0x8180, 1, 1, 0, 0), Question(ExampleCom, 28), a));
            Assert.NotNull(r, "yanit");
            Assert.Equal("2606:4700:4700::1111", r.Answers[0].Address.ToString(), "AAAA adresi");
        }

        private static void Parse_Malformed()
        {
            Assert.Null(DnsMessage.Parse(null), "null girdi");
            Assert.Null(DnsMessage.Parse(new byte[5]), "basliktan kisa");
            // Kendine isaret eden ad: sonsuz dongu olmamali.
            Assert.Null(DnsMessage.Parse(Cat(Hdr(1, 0x8180, 1, 0, 0, 0), new byte[] { 0xC0, 0x0C }, U16(1), U16(1))), "isaretci dongusu");
            // rdlen veriden uzun.
            byte[] bad = Cat(Hdr(1, 0x8180, 1, 1, 0, 0), Question(ExampleCom, 1),
                new byte[] { 0xC0, 0x0C }, U16(1), U16(1), U32(1), U16(40), new byte[] { 1, 2, 3, 4 });
            Assert.Null(DnsMessage.Parse(bad), "rdlen tasmasi");
            // Etiket uzunlugu paket disina tasiyor.
            Assert.Null(DnsMessage.Parse(Cat(Hdr(1, 0x8180, 1, 0, 0, 0), new byte[] { 60, (byte)'a' })), "etiket tasmasi");
            Assert.Null(DnsMessage.QuestionKey(new byte[3]), "QuestionKey bozuk -> null");
        }

        private static void Id_RoundTrip()
        {
            byte[] w = DnsMessage.BuildQuery("example.com", DnsMessage.TypeA, 0x0102, false);
            Assert.Equal(0x0102, DnsMessage.GetId(w), "ilk id");
            DnsMessage.SetId(w, 0xBEEF);
            Assert.Equal(0xBEEF, DnsMessage.GetId(w), "yeni id");
            Assert.Equal(0xBEEF, DnsMessage.Parse(w).Id, "Parse ayni id");
        }

        private static byte[] LongResponse()
        {
            var parts = new List<byte[]> { Hdr(0x0505, 0x8180, 1, 40, 0, 0), Question(ExampleCom, 1) };
            for (int i = 0; i < 40; i++)
                parts.Add(Cat(new byte[] { 0xC0, 0x0C }, U16(1), U16(1), U32(60), U16(4), new byte[] { 10, 0, 0, (byte)i }));
            return Cat(parts.ToArray());
        }

        private static void Truncate_Long()
        {
            byte[] w = LongResponse();
            Assert.True(w.Length > 512, "test verisi 512'den uzun");
            byte[] t = DnsMessage.Truncate(w, 512);
            Assert.True(t.Length <= 512, "kisaltilmis uzunluk");
            var r = DnsMessage.Parse(t);
            Assert.NotNull(r, "kisaltilmis yanit ayristirilir");
            Assert.True(r.Tc, "TC biti set");
            Assert.Equal(0x0505, r.Id, "id korunur");
            Assert.Equal(0, r.Answers.Count, "cevaplar atildi");
            Assert.Equal(DnsMessage.QuestionKey(w), DnsMessage.QuestionKey(t), "soru korunur");
        }

        private static void Truncate_Short()
        {
            byte[] w = CompressedResponse();
            byte[] t = DnsMessage.Truncate(w, 512);
            Assert.True(object.ReferenceEquals(w, t) || t.Length == w.Length, "sigan yanit degismez");
            Assert.False(DnsMessage.Parse(t).Tc, "TC set edilmez");
        }

        private static void Key_CaseFold()
        {
            byte[] a = DnsMessage.BuildQuery("ExAmPle.COM", DnsMessage.TypeA, 1, false);
            byte[] b = DnsMessage.BuildQuery("example.com", DnsMessage.TypeA, 2, true);
            Assert.Equal("example.com|1|1", DnsMessage.QuestionKey(a), "anahtar bicimi");
            Assert.Equal(DnsMessage.QuestionKey(a), DnsMessage.QuestionKey(b), "id ve EDNS anahtari etkilemez");
            Assert.True(DnsMessage.QuestionKey(DnsMessage.BuildQuery("example.com", DnsMessage.TypeAaaa, 1, false)) != DnsMessage.QuestionKey(a), "tip anahtara girer");
        }

        private static void Edns_Size()
        {
            Assert.Equal(512, DnsMessage.EdnsUdpSize(DnsMessage.BuildQuery("a.b", DnsMessage.TypeA, 1, false)), "OPT yok");
            Assert.Equal(4096, DnsMessage.EdnsUdpSize(DnsMessage.BuildQuery("a.b", DnsMessage.TypeA, 1, true)), "OPT var");
        }
    }
}
