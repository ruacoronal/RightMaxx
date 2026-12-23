// Ek araclar: medya, PDF ve Office.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

static partial class Eylemler
{
    /// ffmpeg filtre sozdiziminde Windows yolu.
    static string FYol(string p) { return "'" + p.Replace('\\', '/').Replace(":", "\\:") + "'"; }
    static string FFGunluk(params string[] a) { return Sr.Kos(Arac.Yol("ffmpeg"), A("-hide_banner", "-nostdin").Concat(a)).Hata; }
    static string YeniKlasor(string p, string ek) { var k = D.Tekil(Path.Combine(Path.GetDirectoryName(p), D.Govde(p) + ek)); Directory.CreateDirectory(k); return k; }

    // ---------------------------------------------------------------- Resim
    static int Sinirla(double v) { return v < 0 ? 0 : v > 255 ? 255 : (int)v; }
    static int Renk(int a, double r, double g, double b) { return a << 24 | Sinirla(r) << 16 | Sinirla(g) << 8 | Sinirla(b); }
    static Bitmap Resimden(int[] a, int w, int h) { var o = new Bitmap(w, h, PixelFormat.Format32bppArgb); PikselYaz(o, a); return o; }
    static double Gri(int v) { return ((v >> 16) & 255) * .299 + ((v >> 8) & 255) * .587 + (v & 255) * .114; }
    static Bitmap EkEfekt(Bitmap b, string ad)
    {
        int w = b.Width, h = b.Height; float[] al = S(0, 0, 0, 1, 0);
        switch (ad)
        {
            case "sicak": return Matris(b, new[] { S(1.1f, 0, 0, 0, 0), S(0, 1.02f, 0, 0, 0), S(0, 0, .86f, 0, 0), al, S(.02f, .01f, 0, 0, 1) });
            case "soguk": return Matris(b, new[] { S(.88f, 0, 0, 0, 0), S(0, 1, 0, 0, 0), S(0, 0, 1.12f, 0, 0), al, S(0, 0, .02f, 0, 1) });
            case "canli": { const float d = 1.4f; float r = .299f * (1 - d), g = .587f * (1 - d), m = .114f * (1 - d); return Matris(b, new[] { S(r + d, r, r, 0, 0), S(g, g + d, g, 0, 0), S(m, m, m + d, 0, 0), al, S(0, 0, 0, 0, 1) }); }
            case "mozaik": { int k = Math.Max(6, Math.Max(w, h) / 60); using (var s = Olcekle(b, Math.Max(1, w / k), Math.Max(1, h / k))) return Ciz(w, h, g => { g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(s, new Rectangle(0, 0, w, h)); }); }
            case "keskin":
            {
                var a = Pikseller(b); var o = (int[])a.Clone();
                for (int y = 1; y < h - 1; y++) for (int x = 1; x < w - 1; x++)
                {
                    int i = y * w + x; Func<int, double> k = s => ((a[i] >> s) & 255) * 2.2 - (((a[i - 1] >> s) & 255) + ((a[i + 1] >> s) & 255) + ((a[i - w] >> s) & 255) + ((a[i + w] >> s) & 255)) * .3;
                    o[i] = Renk((a[i] >> 24) & 255, k(16), k(8), k(0));
                }
                return Resimden(o, w, h);
            }
            case "vinyet":
            {
                var a = Pikseller(b); double cx = w / 2.0, cy = h / 2.0;
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { double u = ((x - cx) * (x - cx) / (cx * cx) + (y - cy) * (y - cy) / (cy * cy)) / 2, k = 1 - .75 * u * u; int v = a[y * w + x]; a[y * w + x] = Renk((v >> 24) & 255, ((v >> 16) & 255) * k, ((v >> 8) & 255) * k, (v & 255) * k); }
                return Resimden(a, w, h);
            }
            case "otomatik":
            {
                // Her kanalda uctaki %0.5'i atip kalan araligi 0-255'e yayar.
                var a = Pikseller(b); var alt = new int[3]; var ust = new int[3];
                for (int k = 0; k < 3; k++) { var hs = new int[256]; foreach (var v in a) hs[(v >> (k * 8)) & 255]++; int sinir = a.Length / 200, t = 0; while (alt[k] < 254 && (t += hs[alt[k]]) <= sinir) alt[k]++; t = 0; ust[k] = 255; while (ust[k] > alt[k] + 1 && (t += hs[ust[k]]) <= sinir) ust[k]--; }
                Func<int, int, double> y2 = (v, k) => (((v >> (k * 8)) & 255) - alt[k]) * 255.0 / Math.Max(1, ust[k] - alt[k]);
                for (int i = 0; i < a.Length; i++) a[i] = Renk((a[i] >> 24) & 255, y2(a[i], 2), y2(a[i], 1), y2(a[i], 0));
                return Resimden(a, w, h);
            }
            case "belge":
            {
                // Bulanik kopya kagidin aydinlatmasidir: ona bolmek golgeleri siler, yaziyi birakir.
                using (var kucuk = Olcekle(b, Math.Max(1, w / 24), Math.Max(1, h / 24))) using (var zemin = Olcekle(kucuk, w, h))
                {
                    var a = Pikseller(b); var z = Pikseller(zemin);
                    for (int i = 0; i < a.Length; i++) { double v = Gri(a[i]) / Math.Max(1, Gri(z[i])); v = (v - .55) / .35 * 255; a[i] = Renk(255, v, v, v); }
                    return Resimden(a, w, h);
                }
            }
            default: throw new Hata(Dil.T("Bilinmeyen efekt: ") + ad);
        }
    }
    static Bitmap OranaKirp(Bitmap b, double r)
    {
        int w = b.Width, h = b.Height; if ((double)w / h > r) w = Math.Max(1, (int)Math.Round(h * r)); else h = Math.Max(1, (int)Math.Round(w / r));
        return b.Clone(new Rectangle((b.Width - w) / 2, (b.Height - h) / 2, w, h), PixelFormat.Format32bppArgb);
    }
    static List<Color> BaskinRenkler(Bitmap b)
    {
        using (var k = Olcekle(b, Math.Min(b.Width, 120), Math.Min(b.Height, 120)))
            return Pikseller(k).Where(v => ((v >> 24) & 255) > 127).GroupBy(v => ((v >> 20) & 15) << 8 | ((v >> 12) & 15) << 4 | ((v >> 4) & 15)).OrderByDescending(g => g.Count()).Take(8)
                .Select(g => Color.FromArgb((int)g.Average(v => (v >> 16) & 255), (int)g.Average(v => (v >> 8) & 255), (int)g.Average(v => v & 255))).ToList();
    }
    static string Onaltilik(Color c) { return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B); }

    static void EkResim()
    {
        ResimIsle("doldur", Dil.T("Ölçüye getirildi"), c => { var o = c.Arg.Split('x').Select(int.Parse).ToArray(); return b => { using (var k = OranaKirp(b, (double)o[0] / o[1])) return Olcekle(k, o[0], o[1]); }; }, c => " " + c.Arg);
        ResimIsle("bulanik-zemin", Dil.T("Bulanık zemin eklendi"), c => { var o = c.Arg.Split('x').Select(double.Parse).ToArray(); double r = o[0] / o[1]; return b =>
        {
            int w = b.Width, h = b.Height; if ((double)w / h > r) h = (int)Math.Round(w / r); else w = (int)Math.Round(h * r); SinirliBoyut(Math.Max(w, h).ToString());
            using (var k = OranaKirp(b, r)) using (var kucuk = Olcekle(k, 24, Math.Max(1, (int)(24 / r)))) using (var z = Olcekle(kucuk, w, h)) return Ciz(w, h, g => { g.DrawImage(z, new Rectangle(0, 0, w, h)); g.DrawImage(b, new Rectangle((w - b.Width) / 2, (h - b.Height) / 2, b.Width, b.Height)); });
        }; }, c => " " + c.Arg + Dil.T(" bulanık"));
        ResimIsle("golge", Dil.T("Gölge eklendi"), c => b =>
        {
            int k = Math.Max(8, Math.Max(b.Width, b.Height) / 25), w = b.Width + 4 * k, h = b.Height + 4 * k;
            using (var sil = Matris(b, new[] { S(0, 0, 0, 0, 0), S(0, 0, 0, 0, 0), S(0, 0, 0, 0, 0), S(0, 0, 0, .5f, 0), S(0, 0, 0, 0, 1) })) using (var yer = Ciz(w, h, g => g.DrawImage(sil, new Rectangle(2 * k, 2 * k + k / 2, b.Width, b.Height)))) using (var s = Olcekle(yer, Math.Max(1, w * 2 / k), Math.Max(1, h * 2 / k)))
                return Ciz(w, h, g => { g.DrawImage(s, new Rectangle(0, 0, w, h)); g.DrawImage(b, new Rectangle(2 * k, 2 * k, b.Width, b.Height)); });
        }, c => Dil.T(" gölgeli"), ".png");
        ResimIsle("polaroid", Dil.T("Polaroid yapıldı"), c => b => { int k = Math.Max(6, Math.Max(b.Width, b.Height) / 18); return Ciz(b.Width + 2 * k, b.Height + 5 * k, g => { g.Clear(Color.FromArgb(250, 249, 245)); g.DrawImage(b, new Rectangle(k, k, b.Width, b.Height)); }); }, c => Dil.T(" polaroid"));
        ResimIsle("logo", Dil.T("Logo eklendi"), c =>
        {
            var y = U.DosyaSec(Dil.T("Eklenecek logo"), Dil.T("Resim|*.png;*.jpg;*.jpeg;*.webp;*.bmp"), c.Klasor);
            return b => { using (var l = ResimAc(y)) return Ciz(b.Width, b.Height, g => { g.DrawImage(b, new Rectangle(0, 0, b.Width, b.Height)); double o = Math.Min(b.Width * .22 / l.Width, b.Height * .22 / l.Height); int w = Math.Max(1, (int)(l.Width * o)), h = Math.Max(1, (int)(l.Height * o)), k = Math.Min(b.Width, b.Height) / 30; g.DrawImage(l, new Rectangle(b.Width - w - k, b.Height - h - k, w, h)); }); };
        }, c => Dil.T(" logolu"));
        E("resim.izgara-bol", c =>
        {
            var o = c.Arg.Split('x').Select(int.Parse).ToArray(); Her(c.Dosyalar, Dil.T("Parçalara bölündü"), p =>
            {
                using (var b = ResimAc(p)) { if (b.Width < o[0] || b.Height < o[1]) throw new Hata(Dil.T("Resim çok küçük.")); var k = YeniKlasor(p, Dil.T(" parçalar")); for (int s = 0; s < o[1]; s++) for (int i = 0; i < o[0]; i++) { int x = b.Width * i / o[0], y = b.Height * s / o[1]; using (var q = b.Clone(new Rectangle(x, y, b.Width * (i + 1) / o[0] - x, b.Height * (s + 1) / o[1] - y), PixelFormat.Format32bppArgb)) Kaydet(q, Path.Combine(k, (s * o[0] + i + 1).ToString("00") + YazUz(p)), 95); } }
            });
        });
        E("resim.az-renk", c => Her(c.Dosyalar, Dil.T("Küçültüldü"), p =>
        {
            var t = Gecici(".png"); var y = D.Yan(p, Dil.T(" az renk"), ".png");
            try { using (var b = ResimAc(p)) File.WriteAllBytes(t, Png(b)); FFmpeg("-i", t, "-vf", "split[a][b];[a]palettegen[p];[b][p]paletteuse=dither=sierra2_4a", "-update", "1", "-frames:v", "1", y); } finally { File.Delete(t); }
        }));
        E("resim.fark", c =>
        {
            var l = Dogal(c.Dosyalar); using (var a = ResimAc(l[0])) using (var ham = ResimAc(l[1])) using (var b = Olcekle(ham, a.Width, a.Height))
            {
                var x = Pikseller(a); var y = Pikseller(b); int n = 0;
                for (int i = 0; i < x.Length; i++) { int f = 0; for (int s = 0; s < 32; s += 8) f = Math.Max(f, Math.Abs(((x[i] >> s) & 255) - ((y[i] >> s) & 255))); if (f > 24) { n++; x[i] = Renk(255, 230, 20, 40); } else { double v = 200 + Gri(x[i]) * .2; x[i] = Renk(255, v, v, v); } }
                if (n == 0) { U.Rapor(Dil.T("Resim farkı"), Dil.T("Görünür fark yok.") + (ham.Size != a.Size ? Dil.T(" (Boyutları farklı: ") + a.Width + "x" + a.Height + Dil.T(" ve ") + ham.Width + "x" + ham.Height + ")" : "")); return; }
                var o = D.Yan(l[0], Dil.T(" fark"), ".png"); using (var r = Resimden(x, a.Width, a.Height)) Kaydet(r, o); U.Bitti(Dil.T("Piksellerin %") + (100.0 * n / x.Length).ToString("0.##", TR) + Dil.T("'i farklı: ") + D.Ad(o));
            }
        });
        E("resim.qr-oku", c =>
        {
            var o = new List<string>(); P.Basla(c.P.Count, Dil.T("QR kod okunuyor"));
            foreach (var p in c.Dosyalar)
            {
                P.Adim(D.Ad(p)); var t = Gecici(".png");
                // Kare bitince yeni "lavfi." satiri ya da "frame:" gelir; aradaki satirlar cok satirli icerigin parcasidir.
                try { using (var b = ResimAc(p)) using (var z = Zeminli(b, Color.White)) File.WriteAllBytes(t, Png(z)); var s = Sr.KosZorunlu(Arac.Yol("ffmpeg"), A("-v", "error", "-nostdin", "-i", t, "-vf", "quirc,metadata=mode=print:file=-", "-f", "null", "-")).Replace("\r\n", "\n"); o.AddRange(Regex.Matches(s, @"^lavfi\.quirc\.\d+\.payload=(.*?)(?=^lavfi\.|^frame:|\z)", RegexOptions.Singleline | RegexOptions.Multiline).Cast<Match>().Select(m => m.Groups[1].Value.TrimEnd('\n'))); } finally { File.Delete(t); }
            }
            if (o.Count == 0) throw new Hata(Dil.T("QR kod bulunamadı.")); U.PanoYaz(Satirla(o)); U.Bitti(Dil.T("QR içeriği kopyalandı: ") + o[0]);
        });
        E("resim.palet", c =>
        {
            using (var b = ResimAc(c.P[0])) { var l = BaskinRenkler(b); using (var f = new Font("Segoe UI", 15, GraphicsUnit.Pixel)) using (var o = Ciz(l.Count * 120, 160, g => { g.Clear(Color.White); for (int i = 0; i < l.Count; i++) { using (var r = new SolidBrush(l[i])) g.FillRectangle(r, i * 120, 0, 120, 124); g.DrawString(Onaltilik(l[i]), f, Brushes.Black, i * 120 + 24, 132); } })) { var y = D.Yan(c.P[0], Dil.T(" palet"), ".png"); Kaydet(o, y); U.Bitti(Dil.T("Oluşturuldu: ") + D.Ad(y)); } }
        });
    }

    // ---------------------------------------------------------------- Video ve ses
    static void EkMedya()
    {
        Action<string, string, string, string> vf = (ad, y, ek, f) => FF("video." + ad, y, c => " " + ek, c => ".mp4", c => p => A("-vf", f + "," + CIFT).Concat(H264).Concat(A("-c:a", "aac", "-b:a", "192k")));
        FF("video.nvenc", Dil.T("Dönüştürüldü"), c => Dil.T(" hızlı"), c => ".mp4", c => p => A("-vf", CIFT, "-c:v", "h264_nvenc", "-preset", "p5", "-cq", "24", "-b:v", "0", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart"));
        FF("video.fps", Dil.T("Kare hızı değişti"), c => " " + c.Arg + "fps", c => ".mp4", c => p => A("-vf", (c.Arg == "60" ? "minterpolate=fps=60:mi_mode=mci:mc_mode=aobmc:me_mode=bidir," : "fps=" + c.Arg + ",") + CIFT).Concat(H264).Concat(A("-c:a", "aac")));
        vf("gurultu", Dil.T("Gürültü azaltıldı"), "temiz", "hqdn3d=4:3:6:4.5"); vf("canli", Dil.T("Renkler canlandı"), Dil.T("canlı"), "eq=saturation=1.35:contrast=1.06"); vf("gri", Dil.T("Siyah beyaz yapıldı"), "gri", "hue=s=0"); vf("keskin", Dil.T("Keskinleştirildi"), "keskin", "unsharp=5:5:0.9"); vf("aydinlat", Dil.T("Aydınlatıldı"), Dil.T("aydınlık"), "eq=gamma=1.35");
        E("video.sabitle", c => Her(c.Dosyalar, Dil.T("Titreşim giderildi"), p =>
        {
            var t = Gecici(".trf"); try { FFmpeg("-y", "-i", p, "-vf", "vidstabdetect=shakiness=6:result=" + FYol(t), "-f", "null", "NUL"); FFmpeg(A("-i", p, "-vf", "vidstabtransform=smoothing=20:input=" + FYol(t) + ",unsharp=5:5:0.5," + CIFT).Concat(H264).Concat(A("-c:a", "aac", D.Yan(p, Dil.T(" sabit"), ".mp4")))); } finally { File.Delete(t); }
        }));
        E("video.siyah-kirp", c => Her(c.Dosyalar, Dil.T("Siyah kenarlar kırpıldı"), p =>
        {
            var m = Regex.Matches(FFGunluk("-ss", N(Sure(p) * .1), "-i", p, "-t", "30", "-vf", "cropdetect=24:2:0", "-an", "-f", "null", "-"), @"crop=(\d+):(\d+):\d+:\d+"); if (m.Count == 0) throw new Hata(Dil.T("Kenar algılanamadı."));
            var s = m[m.Count - 1]; var wh = Probe(p, "-select_streams", "v:0", "-show_entries", "stream=width,height").Split('\n')[0].Trim().Split(','); if (int.Parse(wh[0]) - int.Parse(s.Groups[1].Value) < 8 && int.Parse(wh[1]) - int.Parse(s.Groups[2].Value) < 8) throw new Hata(Dil.T("Siyah kenar yok."));
            FFmpeg(A("-i", p, "-vf", s.Value + "," + CIFT).Concat(H264).Concat(A("-c:a", "aac", D.Yan(p, Dil.T(" kırpılmış"), ".mp4"))));
        }));
        E("video.bulanik-dikey", c => Her(c.Dosyalar, Dil.T("Dikey yapıldı"), p => FFmpeg(A("-i", p, "-filter_complex", "[0:v]split[a][b];[a]scale=1080:1920:force_original_aspect_ratio=increase,crop=1080:1920,boxblur=24:3[z];[b]scale=1080:1920:force_original_aspect_ratio=decrease[o];[z][o]overlay=(W-w)/2:(H-h)/2,setsar=1[v]", "-map", "[v]", "-map", "0:a?").Concat(H264).Concat(A("-c:a", "aac", D.Yan(p, Dil.T(" dikey bulanık"), ".mp4"))))));
        E("video.yazi", c =>
        {
            var t = Gecici(".txt"); File.WriteAllText(t, U.Sor(Dil.T("Videoya yazılacak metin:"), "© " + DateTime.Now.Year), Utf8); var f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "segoeuib.ttf");
            try { Her(c.Dosyalar, Dil.T("Yazı eklendi"), p => FFmpeg(A("-i", p, "-vf", "drawtext=fontfile=" + FYol(f) + ":textfile=" + FYol(t) + ":expansion=none:fontsize=h/18:fontcolor=white@0.9:shadowcolor=black@0.6:shadowx=2:shadowy=2:x=w-tw-h/28:y=h-th-h/28," + CIFT).Concat(H264).Concat(A("-c:a", "aac", D.Yan(p, Dil.T(" yazılı"), ".mp4"))))); } finally { File.Delete(t); }
        });
        E("video.logo", c =>
        {
            var l = U.DosyaSec(Dil.T("Eklenecek logo"), Dil.T("Resim|*.png;*.jpg;*.jpeg;*.webp"), c.Klasor);
            Her(c.Dosyalar, Dil.T("Logo eklendi"), p => FFmpeg(A("-i", p, "-i", l, "-filter_complex", "[1:v][0:v]scale=w='trunc(rw*0.16)':h=-1[l];[0:v][l]overlay=W-w-H/28:H-h-H/28," + CIFT + "[v]", "-map", "[v]", "-map", "0:a?").Concat(H264).Concat(A("-c:a", "aac", D.Yan(p, Dil.T(" logolu"), ".mp4")))));
        });
        E("video.ses-ekle", c => { var s = U.DosyaSec(Dil.T("Videoya konacak ses"), Dil.T("Ses|*.mp3;*.wav;*.m4a;*.flac;*.ogg;*.opus;*.aac"), c.Klasor); Her(c.Dosyalar, Dil.T("Ses değişti"), p => FFmpeg("-i", p, "-stream_loop", "-1", "-i", s, "-map", "0:v:0", "-map", "1:a:0", "-c:v", "copy", "-c:a", "aac", "-b:a", "192k", "-t", N(Sure(p)), D.Yan(p, Dil.T(" yeni ses"), ".mp4"))); });
        E("video.altyazi-cikar", c => Her(c.Dosyalar, Dil.T("Altyazı çıkarıldı"), p => { if (Probe(p, "-select_streams", "s", "-show_entries", "stream=index").Length == 0) throw new Hata(Dil.T("Videoda ayrı bir altyazı izi yok (görüntüye gömülü olabilir).")); FFmpeg("-i", p, "-map", "0:s:0", D.Yan(p, "", ".srt")); }));
        E("video.altyazi-iz", c => Her(c.Dosyalar, Dil.T("Altyazı izi eklendi"), p =>
        {
            var s = Path.ChangeExtension(p, ".srt"); if (!File.Exists(s)) throw new Hata(Dil.T("Aynı adlı .srt bulunamadı.")); var t = Gecici(".srt"); File.WriteAllText(t, Oku(s).Metin, Utf8);
            try { FFmpeg("-i", p, "-i", t, "-map", "0:v", "-map", "0:a?", "-map", "1:0", "-c", "copy", "-c:s", "srt", "-metadata:s:s:0", "language=tur", D.Yan(p, Dil.T(" altyazı izli"), ".mkv")); } finally { File.Delete(t); }
        }));
        E("video.gif-kesit", c =>
        {
            double a = Zaman(U.Sor(Dil.T("GIF başlangıcı (sn ya da dk:sn):"), "0:00")); int s = U.SorSayi(Dil.T("Kaç saniye sürsün?"), 5, 1, 60);
            Her(c.Dosyalar, Dil.T("GIF yapıldı"), p => FFmpeg("-ss", N(a), "-t", s.ToString(), "-i", p, "-vf", "fps=15,scale='min(720,iw)':-2:flags=lanczos,split[a][b];[a]palettegen[p];[b][p]paletteuse", "-loop", "0", D.Yan(p, Dil.T(" kesit"), ".gif")));
        });
        E("video.sahneler", c => Her(c.Dosyalar, Dil.T("Sahne kareleri alındı"), p => { var k = YeniKlasor(p, Dil.T(" sahneler")); FFmpeg("-i", p, "-vf", "select='eq(n,0)+gt(scene,0.3)'", "-fps_mode", "vfr", "-q:v", "2", Path.Combine(k.Replace("%", "%%"), Dil.T("sahne %03d.jpg"))); }));
        E("video.dongu", c => { int n = U.SorSayi(Dil.T("Toplam kaç kez oynasın?"), 3, 2, 100); Her(c.Dosyalar, Dil.T("Döngü yapıldı"), p => FFmpeg("-stream_loop", (n - 1).ToString(), "-i", p, "-c", "copy", D.Yan(p, Dil.T(" x") + n))); });
        E("video.bumerang", c => Her(c.Dosyalar, Dil.T("Bumerang yapıldı"), p => { if (Sure(p) > 60) throw new Hata(Dil.T("Bumerang için en fazla 1 dakikalık video seç.")); FFmpeg(A("-i", p, "-filter_complex", "[0:v]" + CIFT + ",split[a][b];[b]reverse[r];[a][r]concat=n=2:v=1:a=0[v]", "-map", "[v]").Concat(H264).Concat(A(D.Yan(p, Dil.T(" bumerang"), ".mp4")))); }));
        E("video.son-kare", c => Her(c.Dosyalar, Dil.T("Son kare alındı"), p => FFmpeg("-sseof", "-1", "-i", p, "-update", "1", "-q:v", "2", D.Yan(p, Dil.T(" son kare"), ".jpg"))));
        E("video.bol-sn", c => { int n = c.Arg != "" ? int.Parse(c.Arg) : U.SorSayi(Dil.T("Her parça kaç saniye olsun?"), 60, 1, 36000); Her(c.Dosyalar, Dil.T("Bölündü"), p => FFmpeg(A("-i", p, "-vf", CIFT).Concat(H264).Concat(A("-c:a", "aac", "-force_key_frames", "expr:gte(t,n_forced*" + n + ")", "-f", "segment", "-segment_time", n.ToString(), "-reset_timestamps", "1", Path.Combine(YeniKlasor(p, " " + n + Dil.T(" sn parçalar")).Replace("%", "%%"), Dil.T("parça %03d.mp4")))))); });
        FF("medya.temizle", Dil.T("Etiket ve konum bilgisi silindi"), c => Dil.T(" temiz"), c => null, c => p => A("-map", "0", "-map_metadata", "-1", "-map_chapters", "-1", "-c", "copy"));

        Action<string, string, string, string> af = (ad, y, ek, s) => FF("ses." + ad, y, c => " " + ek, c => null, c => p => A("-map", "0:a", "-af", s));
        af("gurultu", Dil.T("Gürültü azaltıldı"), "temiz", "afftdn=nr=18:nf=-30:tn=1"); af("konusma", Dil.T("Konuşma netleşti"), "net", "highpass=f=80,afftdn=nr=12:nf=-35,equalizer=f=3000:t=q:w=1:g=3,dynaudnorm=f=250:g=11"); af("bas", Dil.T("Bas güçlendi"), "bas", "bass=g=7,alimiter=limit=0.97"); af("tiz", Dil.T("Tiz güçlendi"), "tiz", "treble=g=5,alimiter=limit=0.97"); af("ters", Dil.T("Ters çevrildi"), "ters", "areverse");
        FF("ses.karaoke", Dil.T("Vokal kısıldı"), c => Dil.T(" karaoke"), c => null, c => p => { if (Probe(p, "-select_streams", "a:0", "-show_entries", "stream=channels").Trim(',') != "2") throw new Hata(Dil.T("Bu işlem için iki kanallı (stereo) ses gerekir.")); return A("-map", "0:a", "-af", "pan=stereo|c0=c0-c1|c1=c1-c0,volume=3dB"); });
        FF("ses.perde", Dil.T("Perde değişti"), c => Dil.T(" perde") + c.Arg, c => null, c => p => A("-map", "0:a", "-af", "rubberband=pitch=" + Math.Pow(2, double.Parse(c.Arg, Inv) / 12).ToString("0.#####", Inv)));
        FF("ses.zil", Dil.T("Zil sesi yapıldı"), c => Dil.T(" zil"), c => ".m4r", c => p => A("-map", "0:a", "-t", "30", "-af", "afade=t=out:st=" + N(Math.Max(0, Math.Min(30, Sure(p)) - 1.5)) + ":d=1.5", "-c:a", "aac", "-b:a", "192k", "-f", "ipod"));
        E("ses.dalga", c => Her(c.Dosyalar, Dil.T("Dalga resmi hazır"), p => FFmpeg("-i", p, "-filter_complex", "aformat=channel_layouts=mono,showwavespic=s=1600x400:colors=0x0078D4", "-frames:v", "1", "-update", "1", D.Yan(p, Dil.T(" dalga"), ".png"))));
        E("ses.spektrum", c => Her(c.Dosyalar, Dil.T("Spektrum hazır"), p => FFmpeg("-i", p, "-lavfi", "showspectrumpic=s=1600x600:legend=1", "-frames:v", "1", "-update", "1", D.Yan(p, Dil.T(" spektrum"), ".png"))));
        E("ses.video", c => Her(c.Dosyalar, Dil.T("Video yapıldı"), p => FFmpeg(A("-i", p, "-filter_complex", "color=c=0x101820:s=1280x720:r=25[z];[0:a]showwaves=s=1280x300:mode=cline:colors=0x4CC2FF:r=25[w];[z][w]overlay=0:210:shortest=1[v]", "-map", "[v]", "-map", "0:a").Concat(H264).Concat(A("-c:a", "aac", "-b:a", "192k", "-shortest", D.Yan(p, Dil.T(" dalgalı"), ".mp4"))))));
        E("ses.kapak", c => Her(c.Dosyalar, Dil.T("Kapak çıkarıldı"), p => { if (Probe(p, "-select_streams", "v", "-show_entries", "stream=index").Length == 0) throw new Hata(Dil.T("Dosyada kapak resmi yok.")); FFmpeg("-i", p, "-map", "0:v:0", "-frames:v", "1", "-update", "1", "-q:v", "2", D.Yan(p, Dil.T(" kapak"), ".jpg")); }));
        E("ses.etiket", c =>
        {
            var a = new List<string>(); foreach (var x in new[] { Dil.T("Başlık=title"), Dil.T("Sanatçı=artist"), Dil.T("Albüm=album") }) { var s = U.Sor(x.Split('=')[0] + Dil.T(" (boş bırakırsan değişmez):")).Trim(); if (s != "") { a.Add("-metadata"); a.Add(x.Split('=')[1] + "=" + s); } }
            if (a.Count == 0) throw new IptalEx(); Her(c.Dosyalar, Dil.T("Etiketlendi"), p => FFmpeg(A("-i", p, "-map", "0", "-c", "copy").Concat(a).Concat(A(D.Yan(p, Dil.T(" etiketli"))))));
        });
        E("ses.etiket-ad", c => Her(c.Dosyalar, Dil.T("Etikete göre adlandırıldı"), p =>
        {
            Func<string, string> e = x => Probe(p, "-show_entries", "format_tags=" + x).Trim('"', ',', ' '); string b = e("title"), s = e("artist"); if (b == "") throw new Hata(Dil.T("Dosyada başlık etiketi yok.")); D.Tasi(p, Path.Combine(Path.GetDirectoryName(p), Gecerli((s == "" ? "" : s + " - ") + b) + Path.GetExtension(p)));
        }));
        E("ses.bol", c => { int n = U.SorSayi(Dil.T("Kaç eşit parça?"), 2, 2, 200); Her(c.Dosyalar, Dil.T("Bölündü"), p => { double s = Sure(p) / n; for (int i = 0; i < n; i++) FFmpeg("-ss", N(i * s), "-i", p, "-t", N(s), "-map", "0:a", D.Yan(p, Dil.T(" parça ") + (i + 1).ToString().PadLeft(n.ToString().Length, '0'))); }); });
        E("ses.bol-sessiz", c => Her(c.Dosyalar, Dil.T("Sessizliklerden bölündü"), p =>
        {
            var g = FFGunluk("-i", p, "-map", "0:a", "-af", "silencedetect=n=-35dB:d=0.6", "-f", "null", "-"); var bas = Regex.Matches(g, @"silence_start: (-?[\d.]+)").Cast<Match>().Select(m => double.Parse(m.Groups[1].Value, Inv)).ToList(); var son = Regex.Matches(g, @"silence_end: ([\d.]+)").Cast<Match>().Select(m => double.Parse(m.Groups[1].Value, Inv)).ToList();
            double t = Sure(p); var k = new List<double> { 0 }; for (int i = 0; i < Math.Min(bas.Count, son.Count); i++) if (bas[i] > .3 && son[i] < t - .3) k.Add((bas[i] + son[i]) / 2); k.Add(t); if (k.Count < 3) throw new Hata(Dil.T("Bölünecek bir sessizlik bulunamadı."));
            for (int i = 0; i + 1 < k.Count; i++) FFmpeg("-ss", N(k[i]), "-i", p, "-t", N(k[i + 1] - k[i]), "-map", "0:a", D.Yan(p, Dil.T(" bölüm ") + (i + 1).ToString("00")));
        }));
    }

    // ---------------------------------------------------------------- PDF
    static string SayfaListesi(string s, int n)
    {
        s = s.Replace(" ", ""); if (!Regex.IsMatch(s, @"^\d{1,6}(-\d{1,6})?(,\d{1,6}(-\d{1,6})?)*$")) throw new Hata(Dil.T("Sayfa aralığı geçersiz: ") + s);
        var l = new SortedSet<int>(); foreach (var x in s.Split(',')) { var q = x.Split('-').Select(int.Parse).ToArray(); if (q[0] < 1 || q.Last() > n || q.Last() < q[0]) throw new Hata(Dil.T("Sayfa aralığı geçersiz: ") + x); for (int i = q[0]; i <= q.Last(); i++) l.Add(i); } return string.Join(",", l);
    }
    /// Metni, Turkce harfleri de iceren ozel kodlamali bir PostScript dizgisine cevirir.
    static string PsMetin(string s, out string yazi)
    {
        var ad = new Dictionary<char, string> { { 'Ş', "Scedilla" }, { 'ş', "scedilla" }, { 'Ğ', "Gbreve" }, { 'ğ', "gbreve" }, { 'İ', "Idotaccent" }, { 'ı', "dotlessi" }, { 'Ç', "Ccedilla" }, { 'ç', "ccedilla" }, { 'Ö', "Odieresis" }, { 'ö', "odieresis" }, { 'Ü', "Udieresis" }, { 'ü', "udieresis" }, { '©', "copyright" }, { '–', "endash" }, { '€', "Euro" } }; var sira = ad.Keys.ToList();
        yazi = "/TRF /Helvetica-Bold findfont dup length dict begin {1 index /FID ne {def} {pop pop} ifelse} forall /Encoding Encoding 256 array copy def " + string.Concat(sira.Select((c, i) => "Encoding " + (128 + i) + " /" + ad[c] + " put ")) + "currentdict end definefont pop ";
        var b = new StringBuilder("("); foreach (var c in s) { int i = sira.IndexOf(c); if (i >= 0) b.Append("\\" + Convert.ToString(128 + i, 8)); else if (c < 32 || c > 126) throw new Hata(Dil.T("Bu karakter PDF'e yazılamıyor: ") + c); else { if (c == '(' || c == ')' || c == '\\') b.Append('\\'); b.Append(c); } } return b.Append(')').ToString();
    }
    static void EkPdf()
    {
        E("pdf.dondur", c => Her(c.Dosyalar, Dil.T("Döndürüldü"), p => Gs("pdfwrite", D.Yan(p, Dil.T(" döndürülmüş")), A("-dAutoRotatePages=/None", "-c", "<</EndPage {exch pop 2 ne dup {[{ThisPage} <</Rotate " + c.Arg + ">> /PUT pdfmark} if}>> setpagedevice", "-f"), p)));
        E("pdf.numara", c => Her(c.Dosyalar, Dil.T("Sayfa numarası eklendi"), p => Gs("pdfwrite", D.Yan(p, Dil.T(" numaralı")), A("-c", "<</EndPage {2 ne {gsave initgraphics /Helvetica findfont 11 scalefont setfont currentpagedevice /PageSize get aload pop pop 2 div 24 moveto 1 add 10 string cvs dup stringwidth pop 2 div neg 0 rmoveto show grestore true} {pop false} ifelse}>> setpagedevice", "-f"), p)));
        E("pdf.filigran", c =>
        {
            string yazi, s = U.Sor(Dil.T("Sayfalara yazılacak filigran:"), Dil.T("TASLAK")); if (s.Trim() == "") throw new Hata(Dil.T("Metin boş.")); var m = PsMetin(s.Trim(), out yazi); int boy = Math.Max(18, Math.Min(90, 760 / Math.Max(4, s.Trim().Length)));
            Her(c.Dosyalar, Dil.T("Filigran eklendi"), p => Gs("pdfwrite", D.Yan(p, Dil.T(" filigranlı")), A("-c", yazi + "<</EndPage {2 ne {pop gsave initgraphics /TRF findfont " + boy + " scalefont setfont .8 setgray currentpagedevice /PageSize get aload pop 2 div exch 2 div exch translate 45 rotate " + m + " dup stringwidth pop 2 div neg 0 moveto show grestore true} {pop false} ifelse}>> setpagedevice", "-f"), p));
        });
        E("pdf.sayfalar", c => Her(c.Dosyalar, Dil.T("Sayfalar ayrıldı"), p => { if (c.Arg == "even" && Sayfa(p) < 2) throw new Hata(Dil.T("PDF tek sayfa.")); Gs("pdfwrite", D.Yan(p, c.Arg == "even" ? Dil.T(" çift sayfalar") : Dil.T(" tek sayfalar")), A("-sPageList=" + c.Arg), p); }));
        E("pdf.sil", c =>
        {
            var p = c.P[0]; int n = Sayfa(p); var sil = SayfaListesi(U.Sor(Dil.T("Silinecek sayfalar (1-") + n + Dil.T(" arası, ör. 2,5-7):")), n).Split(',').Select(int.Parse).ToList(); var kal = Enumerable.Range(1, n).Except(sil).ToList(); if (kal.Count == 0) throw new Hata(Dil.T("Bütün sayfalar silinemez."));
            var y = D.Yan(p, Dil.T(" eksiltilmiş")); Gs("pdfwrite", y, A("-sPageList=" + string.Join(",", kal)), p); U.Bitti(sil.Count + Dil.T(" sayfa çıkarıldı: ") + D.Ad(y));
        });
        E("pdf.ters", c => Her(c.Dosyalar, Dil.T("Sıra ters çevrildi"), p =>
        {
            // Ghostscript azalan sayfa sirasini kabul etmez: sayfalara ayirip tersten birlestir.
            var k = Gecici(""); Directory.CreateDirectory(k); try { Gs("pdfwrite", Path.Combine(k, "s*.pdf"), A(), p); Gs("pdfwrite", D.Yan(p, Dil.T(" ters")), A(), Directory.GetFiles(k).OrderByDescending(x => x.Length).ThenByDescending(x => x).ToArray()); } finally { Directory.Delete(k, true); }
        }));
        E("pdf.bol", c => { int a = U.SorSayi(Dil.T("Her dosyada kaç sayfa olsun?"), 10); Her(c.Dosyalar, Dil.T("Bölündü"), p => { int n = Sayfa(p), t = (n + a - 1) / a; for (int i = 0; i < t; i++) Gs("pdfwrite", D.Yan(p, Dil.T(" bölüm ") + (i + 1).ToString().PadLeft(t.ToString().Length, '0')), A("-sPageList=" + (i * a + 1) + "-" + Math.Min(n, (i + 1) * a)), p); }); });
        E("pdf.a4", c => Her(c.Dosyalar, Dil.T("A4 yapıldı"), p => Gs("pdfwrite", D.Yan(p, " A4"), A("-sPAPERSIZE=a4", "-dFIXEDMEDIA", "-dPDFFitPage"), p)));
        E("pdf.ikili", c => Her(c.Dosyalar, Dil.T("Yerleştirildi"), p => Gs("pdfwrite", D.Yan(p, " " + c.Arg), A("-sNupControl=" + c.Arg), p)));
        E("pdf.uzun-resim", c => Her(c.Dosyalar, Dil.T("Tek resim yapıldı"), p =>
        {
            var k = Gecici(""); Directory.CreateDirectory(k); var l = new List<Bitmap>(); try { if (Sayfa(p) > 40) throw new Hata(Dil.T("Tek resim için en fazla 40 sayfa.")); Gs("png16m", Path.Combine(k, "s*.png"), A("-r110", "-dTextAlphaBits=4", "-dGraphicsAlphaBits=4"), p); foreach (var x in Directory.GetFiles(k).OrderBy(x => x)) l.Add(ResimAc(x)); using (var o = Birlestir(l, "dikey")) Kaydet(o, D.Yan(p, Dil.T(" uzun"), ".png")); } finally { l.ForEach(b => b.Dispose()); Directory.Delete(k, true); }
        }));
    }

    // ---------------------------------------------------------------- Office
    static string OfisTuru(string p)
    {
        switch (Path.GetExtension(p).ToLowerInvariant()) { case ".doc": case ".docx": case ".rtf": case ".odt": case ".docm": return "word"; case ".xls": case ".xlsx": case ".xlsm": case ".ods": return "excel"; case ".ppt": case ".pptx": case ".odp": return "powerpoint"; default: throw new Hata(Dil.T("Office belgesi değil: ") + D.Ad(p)); }
    }
    /// Office'i gorunmez acar, makrolari kapatir, her dosyaya uygular ve yalniz kendi actigini kapatir.
    static void Ofis(Ctx c, string tur, string yapilan, Action<dynamic, string> f)
    {
        var t = Type.GetTypeFromProgID(tur == "word" ? "Word.Application" : tur == "excel" ? "Excel.Application" : "PowerPoint.Application"); if (t == null) throw new Hata("Microsoft " + tur + Dil.T(" kurulu değil."));
        // PowerPoint tek ornek calisir: kullanici zaten acmissa kapatma.
        var exe = tur == "word" ? "WINWORD" : tur == "excel" ? "EXCEL" : "POWERPNT"; var once = System.Diagnostics.Process.GetProcessesByName(exe).Select(x => x.Id).ToList();
        bool acikti = tur == "powerpoint" && once.Count > 0, dondu = false;
        // Bekci: gorunmeyen bir soru penceresinde takilan Office'i kapatir. Sureye degil islemci kullanimina bakar, buyuk belge yarida kesilmez.
        var sonCpu = TimeSpan.Zero; var sonIs = DateTime.UtcNow; var bekci = new System.Threading.Timer(x =>
        {
            try
            {
                var s = System.Diagnostics.Process.GetProcessesByName(exe).FirstOrDefault(y => !once.Contains(y.Id)); if (acikti || s == null) return;
                if ((s.TotalProcessorTime - sonCpu).Duration().TotalSeconds > .3) { sonCpu = s.TotalProcessorTime; sonIs = DateTime.UtcNow; } else if ((DateTime.UtcNow - sonIs).TotalSeconds > 45) { dondu = true; s.Kill(); }
            }
            catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { }
        }, null, 5000, 5000);
        dynamic u = Activator.CreateInstance(t);
        // Iptal dugmesi, yanit vermeyen Office'i kapatabilsin (yalniz bizim actigimizi).
        // Yuk altinda surec listeye gec dusebilir; bulunamazsa Office arkada acik kalirdi.
        System.Diagnostics.Process surec = null; for (int i = 0; i < 20 && surec == null && !acikti; i++) { if (i > 0) System.Threading.Thread.Sleep(100); surec = System.Diagnostics.Process.GetProcessesByName(exe).Where(x => !once.Contains(x.Id)).OrderByDescending(x => x.StartTime).FirstOrDefault(); }
        P.Cocuk(surec);
        try { if (tur != "powerpoint") { u.Visible = false; u.DisplayAlerts = tur == "word" ? (dynamic)0 : false; } u.AutomationSecurity = 3; Her(c.Dosyalar.Where(p => OfisTuru(p) == tur).ToList(), yapilan, p => f(u, p)); }
        finally
        {
            // Belgeler bu noktada yazilmis ve kapanmistir: kapanis sirasindaki COM hatasi isin sonucunu degistirmez.
            P.Cocuk(null); try { if (!acikti) u.Quit(); } catch (COMException) { } try { Marshal.FinalReleaseComObject(u); } catch (COMException) { }
            // Burada cop toplayiciyi bekleme: Word yanit vermiyorsa asagidaki sureli kapatmaya hic sira gelmez.
            u = null;
            // Ara nesneler (Documents, Workbooks...) birakilmadan Excel kapanmaz. Sinirsiz beklemeden, sureli bekleme icinde birakilirlar.
            if (!acikti && surec != null) try { bool cikti = false; for (int i = 0; i < 4 && !cikti; i++) { GC.Collect(); cikti = surec.WaitForExit(2000); } if (!cikti) { surec.Kill(); surec.WaitForExit(3000); } } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { }
            bekci.Dispose(); if (dondu) U.Hatalar.Add(Dil.T("Office yanıt vermediği için kapatıldı."));
        }
    }
    // Yanlis parola vermek, korumali dosyada gizli bir parola penceresinde takilmak yerine hata dondurur.
    static void Belge(dynamic u, string p, Action<dynamic> f) { dynamic d = u.Documents.Open(FileName: p, ConfirmConversions: false, ReadOnly: true, AddToRecentFiles: false, PasswordDocument: "?"); try { f(d); } finally { d.Close(0); } }
    static void Kitap(dynamic u, string p, Action<dynamic> f) { dynamic d = u.Workbooks.Open(Filename: p, UpdateLinks: 0, ReadOnly: true, Password: "?"); try { f(d); } finally { d.Close(false); } }
    static void Sunum(dynamic u, string p, Action<dynamic> f) { dynamic d = u.Presentations.Open(p, -1, 0, 0); try { f(d); } finally { d.Close(); } }
    static void OfisHepsi(Ctx c, string yapilan, Action<dynamic, string> b, Action<dynamic, string> k, Action<dynamic, string> s)
    {
        foreach (var t in c.Dosyalar.Select(OfisTuru).Distinct().ToList()) Ofis(c, t, yapilan, (u, p) => { if (t == "word") Belge(u, p, new Action<dynamic>(d => b(d, p))); else if (t == "excel") Kitap(u, p, new Action<dynamic>(d => k(d, p))); else Sunum(u, p, new Action<dynamic>(d => s(d, p))); });
    }
    static string ZipOku(ZipArchive z, string ad) { var e = z.GetEntry(ad); if (e == null) return ""; using (var r = new StreamReader(e.Open(), Encoding.UTF8)) return r.ReadToEnd(); }
    static string XmlMetin(string x, string paragraf) { x = Regex.Replace(x, @"<w:tab\s*/>", "\t"); x = Regex.Replace(x, @"<(w|a):br\b[^>]*/>|</" + paragraf + ">", "\n"); return System.Net.WebUtility.HtmlDecode(Regex.Replace(x, "<[^>]+>", "")).Trim(); }
    static ZipArchive OfisZip(string p) { try { return ZipFile.OpenRead(p); } catch (InvalidDataException) { throw new Hata(Dil.T("Dosya açılamadı (eski biçim ya da parolalı).")); } }
    static string OfisMetin(string p)
    {
        using (var z = OfisZip(p))
        {
            if (z.GetEntry("word/document.xml") != null) return XmlMetin(Regex.Replace(ZipOku(z, "word/document.xml"), @"<w:instrText.*?</w:instrText>", "", RegexOptions.Singleline), "w:p");
            var sl = z.Entries.Select(e => Regex.Match(e.FullName, @"^ppt/slides/slide(\d+)\.xml$")).Where(m => m.Success).OrderBy(m => int.Parse(m.Groups[1].Value)).ToList(); if (sl.Count > 0) return string.Join("\n\n", sl.Select(m => "--- Slayt " + m.Groups[1].Value + " ---\n" + XmlMetin(ZipOku(z, m.Value), "a:p")));
            var ort = Regex.Matches(ZipOku(z, "xl/sharedStrings.xml"), "<si>(.*?)</si>", RegexOptions.Singleline).Cast<Match>().Select(m => XmlMetin(m.Groups[1].Value, "yok")).ToList(); var o = new StringBuilder();
            foreach (var e in z.Entries.Where(x => Regex.IsMatch(x.FullName, @"^xl/worksheets/sheet\d+\.xml$")).OrderBy(x => x.FullName.Length).ThenBy(x => x.FullName).ToList())
            {
                o.Append("--- " + Path.GetFileNameWithoutExtension(e.Name) + " ---\n");
                foreach (Match r in Regex.Matches(ZipOku(z, e.FullName), @"<row\b[^>]*>(.*?)</row>", RegexOptions.Singleline)) o.Append(string.Join("\t", Regex.Matches(r.Groups[1].Value, @"<c\b([^>]*?)(?:/>|>(.*?)</c>)", RegexOptions.Singleline).Cast<Match>().Select(h => { var v = Regex.Match(h.Groups[2].Value, "<v>(.*?)</v>"); return h.Groups[1].Value.Contains("t=\"s\"") && v.Success ? ort[int.Parse(v.Groups[1].Value)] : v.Success ? System.Net.WebUtility.HtmlDecode(v.Groups[1].Value) : XmlMetin(h.Groups[2].Value, "yok"); })) + "\n");
            }
            return o.ToString();
        }
    }
    static void EkOfis()
    {
        E("ofis.pdf", c => OfisHepsi(c, Dil.T("PDF yapıldı"), (d, p) => d.ExportAsFixedFormat(D.Yan(p, "", ".pdf"), 17), (d, p) => d.ExportAsFixedFormat(0, D.Yan(p, "", ".pdf")), (d, p) => d.SaveAs(D.Yan(p, "", ".pdf"), 32)));
        E("ofis.yeni-bicim", c => OfisHepsi(c, Dil.T("Yeni biçime çevrildi"), (d, p) => d.SaveAs2(D.Yan(p, "", ".docx"), 16), (d, p) => d.SaveAs(D.Yan(p, "", ".xlsx"), 51), (d, p) => d.SaveAs(D.Yan(p, "", ".pptx"), 24)));
        E("ofis.html", c => Ofis(c, "word", Dil.T("HTML yapıldı"), (u, p) => Belge(u, p, new Action<dynamic>(d => { d.WebOptions.Encoding = 65001; d.SaveAs2(D.Yan(p, "", ".html"), 10); }))));
        E("ofis.csv", c => Ofis(c, "excel", Dil.T("CSV yapıldı"), (u, p) => Kitap(u, p, new Action<dynamic>(d => { int n = d.Worksheets.Count; for (int i = 1; i <= n; i++) { dynamic s = d.Worksheets.Item(i); string ad = s.Name; s.Copy(); dynamic y = u.ActiveWorkbook; try { y.SaveAs(Filename: D.Yan(p, n == 1 ? "" : " " + Gecerli(ad), ".csv"), FileFormat: 62, Local: true); } finally { y.Close(false); } } }))));
        E("ofis.slayt", c => Ofis(c, "powerpoint", Dil.T("Slaytlar resme çevrildi"), (u, p) => Sunum(u, p, new Action<dynamic>(d => { var k = YeniKlasor(p, Dil.T(" slaytlar")); int n = d.Slides.Count; double o = (double)d.PageSetup.SlideHeight / d.PageSetup.SlideWidth; for (int i = 1; i <= n; i++) d.Slides.Item(i).Export(Path.Combine(k, Dil.T("Slayt ") + i.ToString("00") + ".png"), "PNG", 1920, (int)Math.Round(1920 * o)); }))));
        E("ofis.birlestir", c =>
        {
            var l = Dogal(c.Dosyalar); var y = D.Tekil(Path.Combine(c.Klasor, Dil.T("Birleşik.docx"))); var tek = new Ctx { Klasor = c.Klasor }; tek.P.Add(l[0]);
            Ofis(tek, "word", Dil.T("Belgeler birleşti"), (u, ilk) => { dynamic d = u.Documents.Add(); try { for (int i = 0; i < l.Count; i++) { dynamic r = d.Content; r.Collapse(0); if (i > 0) { r.InsertBreak(7); r = d.Content; r.Collapse(0); } r.InsertFile(l[i], "", false); } d.SaveAs2(y, 16); } finally { d.Close(0); } }); U.Bitti(Dil.T("Oluşturuldu: ") + D.Ad(y));
        });
        E("ofis.metin", c => Her(c.Dosyalar, Dil.T("Metin çıkarıldı"), p => { var s = OfisMetin(p); if (s.Trim() == "") throw new Hata(Dil.T("Belgede metin yok.")); File.WriteAllText(D.Yan(p, "", ".txt"), s.Replace("\n", "\r\n"), Utf8); }));
        E("ofis.resimler", c => Her(c.Dosyalar, Dil.T("Resimler çıkarıldı"), p => { using (var z = OfisZip(p)) { var l = z.Entries.Where(e => Regex.IsMatch(e.FullName, @"^(word|xl|ppt)/media/[^/\\]+$")).ToList(); if (l.Count == 0) throw new Hata(Dil.T("Belgede resim yok.")); var k = YeniKlasor(p, Dil.T(" resimler")); foreach (var e in l) e.ExtractToFile(Path.Combine(k, Gecerli(e.Name))); } }));
        E("ofis.bilgi", c => U.Rapor(Dil.T("Belge bilgileri"), string.Join("\r\n", c.Dosyalar.Select(p =>
        {
            using (var z = OfisZip(p)) { var x = ZipOku(z, "docProps/core.xml") + ZipOku(z, "docProps/app.xml"); Func<string, string, string> a = (ad, et) => { var m = Regex.Match(x, "<" + et + "\\b[^>]*>(.*?)</" + et + ">", RegexOptions.Singleline); return m.Success && m.Groups[1].Value != "" ? "  " + ad.PadRight(14) + ": " + System.Net.WebUtility.HtmlDecode(m.Groups[1].Value) + "\r\n" : ""; }; return D.Ad(p) + "\r\n" + a(Dil.T("Başlık"), "dc:title") + a(Dil.T("Yazan"), "dc:creator") + a(Dil.T("Son kaydeden"), "cp:lastModifiedBy") + a(Dil.T("Oluşturma"), "dcterms:created") + a(Dil.T("Değiştirme"), "dcterms:modified") + a(Dil.T("Kurum"), "Company") + a(Dil.T("Sayfa"), "Pages") + a(Dil.T("Kelime"), "Words") + a(Dil.T("Slayt"), "Slides") + a("Program", "Application"); }
        }))));
        E("ofis.temizle", c => Her(c.Dosyalar, Dil.T("Kişisel bilgiler silindi"), p =>
        {
            OfisZip(p).Dispose(); var y = D.Yan(p, Dil.T(" temiz")); File.Copy(p, y); File.SetAttributes(y, FileAttributes.Normal);
            using (var z = ZipFile.Open(y, ZipArchiveMode.Update)) foreach (var ad in new[] { "docProps/core.xml", "docProps/app.xml" }) { var s = ZipOku(z, ad); if (s == "") continue; s = Regex.Replace(s, "(<(dc:creator|cp:lastModifiedBy|Company|Manager)\\b[^>]*>).*?(</\\2>)", "$1$3", RegexOptions.Singleline); z.GetEntry(ad).Delete(); using (var w = new StreamWriter(z.CreateEntry(ad).Open(), Utf8)) w.Write(s); }
        }));
    }
}
