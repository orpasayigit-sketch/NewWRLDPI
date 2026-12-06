// NewWRLDPI - Cok segmentli TLS ClientHello takibi (M2)
//
// Chrome/Edge'in ML-KEM anahtar paylasimi ClientHello'yu ~1,7 KB'a cikarir; bu
// tek TCP segmentine sigmaz. Uzanti sirasi rastgele oldugundan SNI ikinci
// segmentte kalabilir: ilk segmentte SNI bulunamaz, devam segmenti ise TLS
// kayit basligiyla baslamadigi icin hic ClientHello sayilmaz.
//
// Bu sinif, SNI'si ilk segmentte bulunamayan ve kaydi segmentten uzun olan
// ClientHello'larin yukunu kisa sureligine akis anahtariyla saklar. Ayni akisin
// beklenen sira numarali devam segmenti gelince yukler birlestirilir ve SNI'nin
// bu segmentteki konumu bulunur. Yalnizca motor is parcacigindan cagrilir
// (kilit gerekmez). Paket icerigine dokunmaz; yalnizca konum hesaplar.
using System;
using System.Collections.Generic;
using System.Text;

namespace NewWRLDPI
{
    internal sealed class HelloTracker
    {
        // Saklanan en fazla akis; dolarsa tablo bosaltilir (bellek siniri).
        public const int MaxFlows = 128;
        // Devam segmenti bu sure icinde gelmezse kayit atilir (ms).
        public const int ExpireMs = 3000;
        // TLS kaydi en fazla 16 KB + 5 bayt baslik; daha uzun birlestirme yapilmaz.
        public const int MaxBuffered = 16384 + 5;

        private sealed class Entry
        {
            public uint NextSeq;      // beklenen devam segmentinin sira numarasi
            public byte[] Data;       // simdiye kadarki yuk (kayit basligindan itibaren)
            public int Length;        // Data icindeki gecerli bayt
            public int RecordLength;  // TLS kaydinin toplam uzunlugu (baslik dahil)
            public int Time;          // Environment.TickCount
        }

        private readonly Dictionary<string, Entry> _flows = new Dictionary<string, Entry>();
        private int _lastPurge;

        public int Count { get { return _flows.Count; } }

        // Akis anahtari: kaynak/hedef adres + kaynak/hedef port. Gecersiz pakette null.
        public static string FlowKey(byte[] packet, ParsedPacket p)
        {
            if (!p.IsValid) return null;
            int addrOff = p.IPv6 ? 8 : 12;
            int addrLen = p.IPv6 ? 32 : 8;
            int tcpOff = p.IpHeaderLen;
            if (addrOff + addrLen > packet.Length || tcpOff + 4 > packet.Length) return null;
            var sb = new StringBuilder((addrLen + 4) * 2 + 1);
            sb.Append(p.IPv6 ? '6' : '4');
            for (int i = 0; i < addrLen; i++) sb.Append(packet[addrOff + i].ToString("x2"));
            for (int i = 0; i < 4; i++) sb.Append(packet[tcpOff + i].ToString("x2"));
            return sb.ToString();
        }

        // ClientHello'nun ilk segmenti: SNI bu segmentte yoksa ve kayit segmentten
        // uzunsa yuku saklar. Saklandiysa true.
        public bool Remember(byte[] packet, ParsedPacket p, int now)
        {
            Purge(now, true);
            if (!p.IsValid || !PacketUtils.LooksLikeClientHello(packet, p)) return false;
            int nameLen;
            if (PacketUtils.FindSni(packet, p, out nameLen) >= 0) return false; // SNI burada
            int rec = PacketUtils.TlsRecordLength(packet, p);
            if (rec <= p.PayloadLength || rec > MaxBuffered) return false;      // tek segment / gecersiz
            if (p.PayloadOffset + p.PayloadLength > packet.Length) return false;

            string key = FlowKey(packet, p);
            if (key == null) return false;
            if (_flows.Count >= MaxFlows && !_flows.ContainsKey(key)) _flows.Clear();

            var e = new Entry();
            e.Data = new byte[p.PayloadLength];
            Array.Copy(packet, p.PayloadOffset, e.Data, 0, p.PayloadLength);
            e.Length = p.PayloadLength;
            e.NextSeq = unchecked(p.Seq + (uint)p.PayloadLength);
            e.RecordLength = rec;
            e.Time = now;
            _flows[key] = e;
            return true;
        }

        // Devam segmenti mi? Oyleyse SNI'nin BU segmentteki yuk-ici konumunu
        // (sniPos >= 0) ve bu segmentteki ad uzunlugunu verir, true doner.
        // SNI henuz gelmediyse (ucuncu segment bekleniyor) kaydi gunceller, false.
        public bool TryContinue(byte[] packet, ParsedPacket p, int now, out int sniPos, out int nameLen)
        {
            sniPos = -1;
            nameLen = 0;
            if (_flows.Count == 0 || !p.IsValid) return false;
            Purge(now, false);
            if (_flows.Count == 0) return false;

            string key = FlowKey(packet, p);
            Entry e;
            if (key == null || !_flows.TryGetValue(key, out e)) return false;
            if (unchecked(now - e.Time) > ExpireMs) { _flows.Remove(key); return false; }
            if (p.Seq != e.NextSeq) return false; // yeniden gonderim / sira disi: dokunma
            if (p.PayloadOffset + p.PayloadLength > packet.Length) { _flows.Remove(key); return false; }

            int prevLen = e.Length;
            int add = Math.Min(p.PayloadLength, e.RecordLength - prevLen);
            if (add <= 0) { _flows.Remove(key); return false; }

            var buf = new byte[prevLen + add];
            Array.Copy(e.Data, 0, buf, 0, prevLen);
            Array.Copy(packet, p.PayloadOffset, buf, prevLen, add);

            int nl;
            int sni = PacketUtils.FindSniIn(buf, 0, buf.Length, out nl);
            if (sni >= prevLen)
            {
                // Alan adi bu segmentte basliyor.
                _flows.Remove(key);
                sniPos = sni - prevLen;
                nameLen = Math.Min(nl, p.PayloadLength - sniPos);
                return nameLen > 0;
            }
            if (sni >= 0)
            {
                // Ad onceki segmentte basliyordu (beklenmez); bu segmente is yok.
                _flows.Remove(key);
                return false;
            }

            if (buf.Length < e.RecordLength && add == p.PayloadLength)
            {
                // SNI daha sonraki bir segmentte olabilir: birikeni sakla.
                e.Data = buf;
                e.Length = buf.Length;
                e.NextSeq = unchecked(p.Seq + (uint)p.PayloadLength);
                e.Time = now;
                return false;
            }

            _flows.Remove(key); // kayit bitti, SNI yok
            return false;
        }

        // Suresi dolan kayitlari at. force=false iken en fazla saniyede bir calisir.
        private void Purge(int now, bool force)
        {
            if (_flows.Count == 0) return;
            if (!force && unchecked(now - _lastPurge) < 1000) return;
            _lastPurge = now;
            List<string> old = null;
            foreach (var kv in _flows)
            {
                if (unchecked(now - kv.Value.Time) > ExpireMs)
                {
                    if (old == null) old = new List<string>();
                    old.Add(kv.Key);
                }
            }
            if (old != null)
                foreach (var k in old) _flows.Remove(k);
        }

        public void Clear()
        {
            _flows.Clear();
        }
    }
}
