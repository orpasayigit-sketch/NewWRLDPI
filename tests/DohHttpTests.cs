// NewWRLDPI - DohHttp testleri (RFC 8484 POST istegi ve HTTP/1.1 yanit ayristirma)
using System;
using System.Text;

namespace NewWRLDPI.Tests
{
    internal static class DohHttpTests
    {
        public static void Register()
        {
            TestRunner.Add("DohHttp.BuildRequest: POST basliklari", Build);
            TestRunner.Add("DohHttp.TryParse: Content-Length govde", ContentLength);
            TestRunner.Add("DohHttp.TryParse: chunked govde", Chunked);
            TestRunner.Add("DohHttp.TryParse: eksik veri -> false", Incomplete);
            TestRunner.Add("DohHttp.TryParse: 403 durum, govde yine okunur", NonOk);
            TestRunner.Add("DohHttp.TryParse: Connection: close algilanir", CloseHeader);
        }

        private static byte[] A(string s) { return Encoding.ASCII.GetBytes(s); }
        private static byte[] Cat(byte[] a, byte[] b)
        {
            var r = new byte[a.Length + b.Length];
            Array.Copy(a, r, a.Length); Array.Copy(b, 0, r, a.Length, b.Length);
            return r;
        }

        private static void Build()
        {
            string req = Encoding.ASCII.GetString(DohHttp.BuildRequest("cloudflare-dns.com", "/dns-query", 33));
            Assert.True(req.StartsWith("POST /dns-query HTTP/1.1\r\n"), "istek satiri: " + req);
            Assert.True(req.IndexOf("\r\nHost: cloudflare-dns.com\r\n") >= 0, "Host");
            Assert.True(req.IndexOf("\r\nContent-Type: application/dns-message\r\n") >= 0, "Content-Type");
            Assert.True(req.IndexOf("\r\nAccept: application/dns-message\r\n") >= 0, "Accept");
            Assert.True(req.IndexOf("\r\nContent-Length: 33\r\n") >= 0, "Content-Length");
            Assert.True(req.EndsWith("\r\n\r\n"), "bos satirla biter");
        }

        private static void ContentLength()
        {
            byte[] body = { 1, 2, 3, 4, 5 };
            byte[] raw = Cat(A("HTTP/1.1 200 OK\r\nContent-Type: application/dns-message\r\nContent-Length: 5\r\n\r\n"), body);
            int status, used; byte[] got; bool close;
            Assert.True(DohHttp.TryParseResponse(raw, raw.Length, out status, out got, out used, out close), "tamamlandi");
            Assert.Equal(200, status, "durum");
            Assert.Equal(5, got.Length, "govde uzunlugu");
            Assert.BytesEqual(body, 0, got, 0, 5, "govde");
            Assert.Equal(raw.Length, used, "tuketilen bayt");
            Assert.False(close, "keep-alive");
        }

        private static void Chunked()
        {
            byte[] raw = A("HTTP/1.1 200 OK\r\nTransfer-Encoding: chunked\r\n\r\n3\r\nabc\r\n2\r\nde\r\n0\r\n\r\n");
            int status, used; byte[] got; bool close;
            Assert.True(DohHttp.TryParseResponse(raw, raw.Length, out status, out got, out used, out close), "tamamlandi");
            Assert.Equal("abcde", Encoding.ASCII.GetString(got), "birlesik govde");
            Assert.Equal(raw.Length, used, "tuketilen bayt");
        }

        private static void Incomplete()
        {
            byte[] raw = A("HTTP/1.1 200 OK\r\nContent-Length: 10\r\n\r\nabc");
            int status, used; byte[] got; bool close;
            Assert.False(DohHttp.TryParseResponse(raw, raw.Length, out status, out got, out used, out close), "govde eksik");
            raw = A("HTTP/1.1 200 OK\r\nContent-Len");
            Assert.False(DohHttp.TryParseResponse(raw, raw.Length, out status, out got, out used, out close), "baslik eksik");
            raw = A("HTTP/1.1 200 OK\r\nTransfer-Encoding: chunked\r\n\r\n3\r\nab");
            Assert.False(DohHttp.TryParseResponse(raw, raw.Length, out status, out got, out used, out close), "chunk eksik");
        }

        private static void NonOk()
        {
            byte[] raw = A("HTTP/1.1 403 Forbidden\r\nContent-Length: 3\r\n\r\nnop");
            int status, used; byte[] got; bool close;
            Assert.True(DohHttp.TryParseResponse(raw, raw.Length, out status, out got, out used, out close), "tamamlandi");
            Assert.Equal(403, status, "durum");
            Assert.Equal(3, got.Length, "govde");
        }

        private static void CloseHeader()
        {
            byte[] raw = A("HTTP/1.1 200 OK\r\nConnection: close\r\nContent-Length: 0\r\n\r\n");
            int status, used; byte[] got; bool close;
            Assert.True(DohHttp.TryParseResponse(raw, raw.Length, out status, out got, out used, out close), "tamamlandi");
            Assert.True(close, "close algilandi");
            Assert.Equal(0, got.Length, "bos govde");
        }
    }
}
