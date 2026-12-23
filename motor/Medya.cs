// Resim, video, ses ve PDF eylemleri.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

static partial class Eylemler
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    // ---------------------------------------------------------------- Resim altyapisi
    static string Gecici(string uz) { return Path.Combine(Path.GetTempPath(), "rightmaxx_" + Guid.NewGuid().ToString("N") + uz); }

    /// Dosyayi kilitlemeden 32 bit bitmap acar, EXIF yonunu uygular. GDI+ taniyamazsa ffmpeg ile okur.
    static Bitmap ResimAc(string p)
    {
        try
        {
            using (var ms = new MemoryStream(File.ReadAllBytes(p))) using (var i = Image.FromStream(ms))
            {
                var y = i.PropertyItems.FirstOrDefault(x => x.Id == 0x112);
                switch (y == null ? 1 : y.Value[0])
                {
                    case 2: i.RotateFlip(RotateFlipType.RotateNoneFlipX); break; case 3: i.RotateFlip(RotateFlipType.Rotate180FlipNone); break;
                    case 4: i.RotateFlip(RotateFlipType.RotateNoneFlipY); break; case 5: i.RotateFlip(RotateFlipType.Rotate90FlipX); break;
                    case 6: i.RotateFlip(RotateFlipType.Rotate90FlipNone); break; case 7: i.RotateFlip(RotateFlipType.Rotate270FlipX); break;
                    case 8: i.RotateFlip(RotateFlipType.Rotate270FlipNone); break;
                }
                return Ciz(i.Width, i.Height, g => g.DrawImage(i, new Rectangle(0, 0, i.Width, i.Height)));
            }
        }
        catch (ArgumentException) { }
        var t = Gecici(".png");
        try { FFmpeg("-i", p, "-frames:v", "1", t); using (var ms = new MemoryStream(File.ReadAllBytes(t))) using (var i = Image.FromStream(ms)) return Ciz(i.Width, i.Height, g => g.DrawImage(i, new Rectangle(0, 0, i.Width, i.Height))); }
        finally { File.Delete(t); }
    }
    static Bitmap Ciz(int w, int h, Action<Graphics> f)
    {
        var b = new Bitmap(Math.Max(1, w), Math.Max(1, h), PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(b))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit; f(g);
        }
        return b;
    }
    static Bitmap Olcekle(Image i, int w, int h)
    {
        // TileFlipXY: kenar piksellerinin saydamla karisip soluklasmasini onler.
        return Ciz(w, h, g => { using (var a = new ImageAttributes()) { a.SetWrapMode(WrapMode.TileFlipXY); g.DrawImage(i, new Rectangle(0, 0, w, h), 0, 0, i.Width, i.Height, GraphicsUnit.Pixel, a); } });
    }
    static Bitmap Zeminli(Image i, Color z)
    {
        var b = new Bitmap(i.Width, i.Height, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(b)) { g.Clear(z); g.DrawImage(i, new Rectangle(0, 0, i.Width, i.Height)); }
        return b;
    }
    static byte[] Jpeg(Image i, long kalite)
    {
        using (var b = Zeminli(i, Color.White)) using (var ms = new MemoryStream()) using (var ep = new EncoderParameters(1))
        {
            ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, kalite);
            b.Save(ms, ImageCodecInfo.GetImageEncoders().First(x => x.MimeType == "image/jpeg"), ep); return ms.ToArray();
        }
    }
    static byte[] Png(Image i) { using (var ms = new MemoryStream()) { i.Save(ms, ImageFormat.Png); return ms.ToArray(); } }
    static void Ico(Image i, string p)
    {
        int[] b = { 16, 24, 32, 48, 64, 128, 256 }; int k = Math.Max(i.Width, i.Height);
        var parca = b.Select(n => { using (var o = Ciz(n, n, g => { float o2 = (float)n / k; g.DrawImage(i, (n - i.Width * o2) / 2, (n - i.Height * o2) / 2, i.Width * o2, i.Height * o2); })) return Png(o); }).ToList();
        using (var w = new BinaryWriter(File.Create(p)))
        {
            w.Write((short)0); w.Write((short)1); w.Write((short)b.Length); int yer = 6 + 16 * b.Length;
            for (int n = 0; n < b.Length; n++) { w.Write((byte)(b[n] % 256)); w.Write((byte)(b[n] % 256)); w.Write((short)0); w.Write((short)1); w.Write((short)32); w.Write(parca[n].Length); w.Write(yer); yer += parca[n].Length; }
            foreach (var x in parca) w.Write(x);
        }
    }
    static void Kaydet(Image i, string p, long kalite = 92)
    {
        switch (Path.GetExtension(p).ToLowerInvariant())
        {
            case ".jpg": case ".jpeg": case ".jfif": File.WriteAllBytes(p, Jpeg(i, kalite)); break;
            case ".bmp": using (var z = Zeminli(i, Color.White)) z.Save(p, ImageFormat.Bmp); break;
            case ".gif": i.Save(p, ImageFormat.Gif); break;
            case ".tif": case ".tiff": i.Save(p, ImageFormat.Tiff); break;
            case ".ico": Ico(i, p); break;
            case ".webp": case ".avif": case ".jxl":
                var t = Gecici(".png");
                try
                {
                    File.WriteAllBytes(t, Png(i));
                    if (p.EndsWith("webp", StringComparison.OrdinalIgnoreCase)) FFmpeg("-i", t, "-c:v", "libwebp", "-quality", kalite.ToString(), p);
                    else if (p.EndsWith("jxl", StringComparison.OrdinalIgnoreCase)) FFmpeg("-i", t, "-c:v", "libjxl", "-distance", N((100 - kalite) / 8.0), p);
                    else FFmpeg("-i", t, "-c:v", "libaom-av1", "-still-picture", "1", "-crf", ((int)(63 - kalite * 0.45)).ToString(), "-cpu-used", "6", "-pix_fmt", "yuv420p", p);
                }
                finally { File.Delete(t); }
                break;
            default: i.Save(p, ImageFormat.Png); break;
        }
    }
    /// HEIC gibi yazamadigimiz bicimler icin cikti PNG olur.
    static string YazUz(string p) { var u = Path.GetExtension(p).ToLowerInvariant(); return u == ".heic" || u == ".ico" ? ".png" : u; }
    static void ResimIsle(string ad, string yapilan, Func<Ctx, Func<Bitmap, Bitmap>> hazirla, Func<Ctx, string> ek, string uz = null)
    {
        E("resim." + ad, c => { var f = hazirla(c); var s = ek(c); Her(c.Dosyalar, yapilan, p => { using (var b = ResimAc(p)) using (var o = f(b)) Kaydet(o, D.Yan(p, s, uz ?? YazUz(p))); }); });
    }
    static Bitmap Matris(Image b, float[][] m) { return Ciz(b.Width, b.Height, g => { using (var a = new ImageAttributes()) { a.SetColorMatrix(new ColorMatrix(m)); g.DrawImage(b, new Rectangle(0, 0, b.Width, b.Height), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel, a); } }); }
    static float[] S(params float[] x) { return x; }
    static Bitmap Efekt(Bitmap b, string ad)
    {
        float[] w = S(0, 0, 0, 1, 0);
        switch (ad)
        {
            case "gri": return Matris(b, new[] { S(.299f, .299f, .299f, 0, 0), S(.587f, .587f, .587f, 0, 0), S(.114f, .114f, .114f, 0, 0), w, S(0, 0, 0, 0, 1) });
            case "sepya": return Matris(b, new[] { S(.393f, .349f, .272f, 0, 0), S(.769f, .686f, .534f, 0, 0), S(.189f, .168f, .131f, 0, 0), w, S(0, 0, 0, 0, 1) });
            case "negatif": return Matris(b, new[] { S(-1, 0, 0, 0, 0), S(0, -1, 0, 0, 0), S(0, 0, -1, 0, 0), w, S(1, 1, 1, 0, 1) });
            case "parlak": return Matris(b, new[] { S(1, 0, 0, 0, 0), S(0, 1, 0, 0, 0), S(0, 0, 1, 0, 0), w, S(.15f, .15f, .15f, 0, 1) });
            case "kontrast": return Matris(b, new[] { S(1.3f, 0, 0, 0, 0), S(0, 1.3f, 0, 0, 0), S(0, 0, 1.3f, 0, 0), w, S(-.15f, -.15f, -.15f, 0, 1) });
            case "bulanik": { int k = Math.Max(4, Math.Max(b.Width, b.Height) / 120); using (var kucuk = Olcekle(b, Math.Max(1, b.Width / k), Math.Max(1, b.Height / k))) return Olcekle(kucuk, b.Width, b.Height); }
            default: return EkEfekt(b, ad);
        }
    }
    static int[] Pikseller(Bitmap b)
    {
        var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb); var a = new int[b.Width * b.Height];
        Marshal.Copy(d.Scan0, a, 0, a.Length); b.UnlockBits(d); return a;
    }
    static void PikselYaz(Bitmap b, int[] a) { var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb); Marshal.Copy(a, 0, d.Scan0, a.Length); b.UnlockBits(d); }
    static Bitmap KenarKirp(Bitmap b)
    {
        var a = Pikseller(b); int w = b.Width, h = b.Height, z = a[0];
        Func<int, bool> dolu = v => { if (((v >> 24) & 255) < 8 && ((z >> 24) & 255) < 8) return false; return Math.Abs((v & 255) - (z & 255)) + Math.Abs(((v >> 8) & 255) - ((z >> 8) & 255)) + Math.Abs(((v >> 16) & 255) - ((z >> 16) & 255)) + Math.Abs(((v >> 24) & 255) - ((z >> 24) & 255)) > 30; };
        int x0 = w, y0 = h, x1 = -1, y1 = -1;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (dolu(a[y * w + x])) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
        if (x1 < 0) throw new Hata(Dil.T("Resim tek renk, kırpılacak içerik yok."));
        return b.Clone(new Rectangle(x0, y0, x1 - x0 + 1, y1 - y0 + 1), PixelFormat.Format32bppArgb);
    }
    static Bitmap Birlestir(List<Bitmap> l, string tur)
    {
        if (tur == "yatay") { int h = l.Min(b => b.Height); var g = l.Select(b => Math.Max(1, b.Width * h / b.Height)).ToList(); return Ciz(g.Sum(), h, k => { int x = 0; for (int i = 0; i < l.Count; i++) { k.DrawImage(l[i], new Rectangle(x, 0, g[i], h)); x += g[i]; } }); }
        if (tur == "dikey") { int w = l.Min(b => b.Width); var g = l.Select(b => Math.Max(1, b.Height * w / b.Width)).ToList(); return Ciz(w, g.Sum(), k => { int y = 0; for (int i = 0; i < l.Count; i++) { k.DrawImage(l[i], new Rectangle(0, y, w, g[i])); y += g[i]; } }); }
        int s = (int)Math.Ceiling(Math.Sqrt(l.Count)), r = (l.Count + s - 1) / s, n = 600, a = 12;
        return Ciz(s * n + (s + 1) * a, r * n + (r + 1) * a, k =>
        {
            k.Clear(Color.White);
            for (int i = 0; i < l.Count; i++) { var b = l[i]; float o = Math.Min((float)n / b.Width, (float)n / b.Height); float w = b.Width * o, h = b.Height * o; k.DrawImage(b, a + (i % s) * (n + a) + (n - w) / 2, a + (i / s) * (n + a) + (n - h) / 2, w, h); }
        });
    }
    /// JPEG akislarini dogrudan gomen kucuk PDF yazici.
    static void ResimPdf(List<string> l, string cikti)
    {
        using (var f = File.Create(cikti))
        {
            var yer = new List<long>(); Action<string> y = s => { var b = Encoding.ASCII.GetBytes(s); f.Write(b, 0, b.Length); };
            Action<string> nesne = s => { yer.Add(f.Position); y(yer.Count + " 0 obj\n" + s); };
            y("%PDF-1.4\n"); nesne("<</Type/Catalog/Pages 2 0 R>>\nendobj\n");
            nesne("<</Type/Pages/Count " + l.Count + "/Kids[" + string.Join(" ", l.Select((x, i) => (3 + i * 3) + " 0 R")) + "]>>\nendobj\n");
            P.Basla(l.Count, Dil.T("PDF hazırlanıyor"));
            foreach (var p in l)
            {
                P.Adim(D.Ad(p)); using (var b = ResimAc(p))
                {
                    var j = Jpeg(b, 92); int n = yer.Count + 1; double w = b.Width * .75, h = b.Height * .75, k = Math.Min(1, 14400 / Math.Max(w, h)); w *= k; h *= k;
                    string sw = w.ToString("0.##", Inv), sh = h.ToString("0.##", Inv), ic = "q " + sw + " 0 0 " + sh + " 0 0 cm /R Do Q";
                    nesne("<</Type/Page/Parent 2 0 R/MediaBox[0 0 " + sw + " " + sh + "]/Contents " + (n + 1) + " 0 R/Resources<</XObject<</R " + (n + 2) + " 0 R>>>>>>\nendobj\n");
                    nesne("<</Length " + ic.Length + ">>stream\n" + ic + "\nendstream\nendobj\n");
                    nesne("<</Type/XObject/Subtype/Image/Width " + b.Width + "/Height " + b.Height + "/ColorSpace/DeviceRGB/BitsPerComponent 8/Filter/DCTDecode/Length " + j.Length + ">>stream\n"); f.Write(j, 0, j.Length); y("\nendstream\nendobj\n");
                }
            }
            long son = f.Position; y("xref\n0 " + (yer.Count + 1) + "\n0000000000 65535 f \n" + string.Concat(yer.Select(v => v.ToString("0000000000") + " 00000 n \n")) + "trailer<</Size " + (yer.Count + 1) + "/Root 1 0 R>>\nstartxref\n" + son + "\n%%EOF\n");
        }
    }

    /// csc'nin eski surumu WinRT icin AsTask'i derleyemedigi icin islemi dogrudan yoklar.
    static T Bekle<T>(Windows.Foundation.IAsyncOperation<T> o)
    {
        while (o.Status == Windows.Foundation.AsyncStatus.Started) { P.Denetle(); System.Threading.Thread.Sleep(5); }
        if (o.Status != Windows.Foundation.AsyncStatus.Completed) throw new Hata(Dil.T("OCR başarısız: ") + (o.ErrorCode == null ? o.Status.ToString() : o.ErrorCode.Message)); return o.GetResults();
    }
    static string Ocr(Bitmap b)
    {
        var dil = Windows.Media.Ocr.OcrEngine.TryCreateFromUserProfileLanguages();
        if (dil == null) throw new Hata(Dil.T("Windows'ta OCR dil paketi kurulu değil (Ayarlar > Zaman ve dil > Dil)."));
        int sinir = (int)Windows.Media.Ocr.OcrEngine.MaxImageDimension; Bitmap k = b; double o = 1;
        if (Math.Max(b.Width, b.Height) > sinir) o = (double)sinir / Math.Max(b.Width, b.Height); else if (Math.Max(b.Width, b.Height) < 1000) o = 2;
        if (o != 1) k = Olcekle(b, (int)(b.Width * o), (int)(b.Height * o));
        try
        {
            using (var z = Zeminli(k, Color.White)) using (var ms = new MemoryStream()) using (var a = new Windows.Storage.Streams.InMemoryRandomAccessStream()) using (var w = new Windows.Storage.Streams.DataWriter(a))
            {
                z.Save(ms, ImageFormat.Bmp); w.WriteBytes(ms.ToArray()); Bekle(w.StoreAsync()); w.DetachStream(); a.Seek(0);
                var c = Bekle(Windows.Graphics.Imaging.BitmapDecoder.CreateAsync(a));
                using (var s = Bekle(c.GetSoftwareBitmapAsync(Windows.Graphics.Imaging.BitmapPixelFormat.Bgra8, Windows.Graphics.Imaging.BitmapAlphaMode.Premultiplied)))
                    return string.Join("\r\n", Bekle(dil.RecognizeAsync(s)).Lines.Select(x => x.Text));
            }
        }
        finally { if (k != b) k.Dispose(); }
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SystemParametersInfo(int a, int b, string c, int d);

    static void Resim()
    {
        E("resim.cevir", c => { var u = "." + c.Arg; Her(c.Dosyalar, c.Arg.ToUpperInvariant() + Dil.T(" yapıldı"), p => { using (var b = ResimAc(p)) Kaydet(b, D.Yan(p, "", u)); }); });
        ResimIsle("boyut", Dil.T("Boyutlandırıldı"), c =>
        {
            var a = c.Arg != "" ? c.Arg : c.Arg = U.Sor(Dil.T("Boyut: 1600 (en uzun kenar), %40 ya da 800x600:"), "1600").Replace(" ", "").ToLowerInvariant();
            var m = Regex.Match(a, @"^(?:%(\d+)|(\d+)%|(\d+)x(\d+)|(\d+))$"); if (!m.Success) throw new Hata(Dil.T("Boyut anlaşılamadı: ") + a);
            return b =>
            {
                if (m.Groups[3].Success) return Olcekle(b, SinirliBoyut(m.Groups[3].Value), SinirliBoyut(m.Groups[4].Value));
                double o = m.Groups[5].Success ? Math.Min(1.0, double.Parse(m.Groups[5].Value) / Math.Max(b.Width, b.Height)) : double.Parse(m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value) / 100;
                return Olcekle(b, SinirliBoyut((b.Width * o).ToString("0", Inv)), SinirliBoyut((b.Height * o).ToString("0", Inv)));
            };
        }, c => " " + c.Arg.Replace("%", Dil.T("yüzde")));
        ResimIsle("dondur", Dil.T("Döndürüldü"), c => b =>
        {
            b.RotateFlip(c.Arg == "90" ? RotateFlipType.Rotate90FlipNone : c.Arg == "180" ? RotateFlipType.Rotate180FlipNone : c.Arg == "270" ? RotateFlipType.Rotate270FlipNone : c.Arg == "yatay" ? RotateFlipType.RotateNoneFlipX : RotateFlipType.RotateNoneFlipY);
            return (Bitmap)b.Clone();
        }, c => Dil.T(" döndürülmüş"));
        ResimIsle("kirp", Dil.T("Kırpıldı"), c => b =>
        {
            var o = c.Arg.Split('x').Select(double.Parse).ToArray(); double r = o[0] / o[1]; int w = b.Width, h = b.Height;
            if ((double)w / h > r) w = Math.Max(1, (int)Math.Round(h * r)); else h = Math.Max(1, (int)Math.Round(w / r));
            return b.Clone(new Rectangle((b.Width - w) / 2, (b.Height - h) / 2, w, h), PixelFormat.Format32bppArgb);
        }, c => " " + c.Arg);
        ResimIsle("kenar-kirp", Dil.T("Kenarlar kırpıldı"), c => KenarKirp, c => Dil.T(" kırpılmış"));
        ResimIsle("kareye-tamamla", Dil.T("Kareye tamamlandı"), c => b => { int n = Math.Max(b.Width, b.Height); return Ciz(n, n, g => { g.Clear(Color.White); g.DrawImage(b, new Rectangle((n - b.Width) / 2, (n - b.Height) / 2, b.Width, b.Height)); }); }, c => Dil.T(" kare"));
        ResimIsle("efekt", Dil.T("Efekt uygulandı"), c => b => Efekt(b, c.Arg), c => " " + c.Arg);
        ResimIsle("yuvarla", Dil.T("Köşeler yuvarlatıldı"), c => b => Ciz(b.Width, b.Height, g =>
        {
            int r = Math.Max(2, Math.Min(b.Width, b.Height) / 5);
            using (var y = new GraphicsPath()) using (var f = new TextureBrush(b)) { y.AddArc(0, 0, r, r, 180, 90); y.AddArc(b.Width - r, 0, r, r, 270, 90); y.AddArc(b.Width - r, b.Height - r, r, r, 0, 90); y.AddArc(0, b.Height - r, r, r, 90, 90); y.CloseFigure(); g.FillPath(f, y); }
        }), c => Dil.T(" yuvarlak"), ".png");
        ResimIsle("cerceve", Dil.T("Çerçeve eklendi"), c => b => { int k = Math.Max(4, Math.Max(b.Width, b.Height) / 40); return Ciz(b.Width + 2 * k, b.Height + 2 * k, g => { g.Clear(Color.White); g.DrawImage(b, new Rectangle(k, k, b.Width, b.Height)); }); }, c => Dil.T(" çerçeveli"));
        ResimIsle("saydam", Dil.T("Zemin saydam yapıldı"), c => b =>
        {
            var a = Pikseller(b);
            for (int i = 0; i < a.Length; i++)
            {
                int v = a[i], en = Math.Min(v & 255, Math.Min((v >> 8) & 255, (v >> 16) & 255));
                // 235-255 arasi yumusak gecis: kenarlarda beyaz hale kalmasin.
                if (en >= 235) a[i] = (((v >> 24) & 255) * (255 - en) / 20 << 24) | (v & 0xFFFFFF);
            }
            var o = new Bitmap(b.Width, b.Height, PixelFormat.Format32bppArgb); PikselYaz(o, a); return o;
        }, c => Dil.T(" saydam"), ".png");
        E("resim.sikistir", c => { long k = long.Parse(c.Arg); Her(c.Dosyalar, Dil.T("Sıkıştırıldı"), p => { using (var b = ResimAc(p)) { var u = YazUz(p) == ".webp" ? ".webp" : ".jpg"; Kaydet(b, D.Yan(p, Dil.T(" sıkışık"), u), k); } }); });
        E("resim.hedef-boyut", c =>
        {
            long h = U.SorSayi(Dil.T("En fazla kaç KB olsun?"), 500, 5) * 1024L;
            Her(c.Dosyalar, Dil.T("Hedef boyuta indirildi"), p =>
            {
                using (var b = ResimAc(p))
                    for (double o = 1; ; o *= .8)
                    {
                        P.Denetle(); using (var s = o == 1 ? (Bitmap)b.Clone() : Olcekle(b, Math.Max(1, (int)(b.Width * o)), Math.Max(1, (int)(b.Height * o))))
                            foreach (var k in new long[] { 92, 85, 75, 65, 55, 45 }) { var j = Jpeg(s, k); if (j.Length <= h) { File.WriteAllBytes(D.Yan(p, Dil.T(" küçük"), ".jpg"), j); return; } }
                        if (b.Width * o < 16) throw new Hata(Dil.T("Bu kadar küçültülemedi."));
                    }
            });
        });
        ResimIsle("filigran", Dil.T("Filigran eklendi"), c =>
        {
            var s = U.Sor(Dil.T("Filigran metni:"), "© " + DateTime.Now.Year); return b => Ciz(b.Width, b.Height, g =>
            {
                g.DrawImage(b, new Rectangle(0, 0, b.Width, b.Height)); float n = Math.Max(10, Math.Min(b.Width, b.Height) / 18f);
                using (var f = new Font("Segoe UI Semibold", n, GraphicsUnit.Pixel)) using (var k = new SolidBrush(Color.FromArgb(110, 0, 0, 0))) using (var w = new SolidBrush(Color.FromArgb(210, 255, 255, 255)))
                { var o = g.MeasureString(s, f); float x = b.Width - o.Width - n * .6f, y = b.Height - o.Height - n * .4f; g.DrawString(s, f, k, x + n / 16, y + n / 16); g.DrawString(s, f, w, x, y); }
            });
        }, c => Dil.T(" filigranlı"));
        E("resim.birlestir", c =>
        {
            var l = new List<Bitmap>(); P.Basla(c.P.Count, Dil.T("Birleştiriliyor"));
            try { foreach (var p in Dogal(c.Dosyalar)) { P.Adim(D.Ad(p)); l.Add(ResimAc(p)); } using (var o = Birlestir(l, c.Arg)) { var y = D.Tekil(Path.Combine(c.Klasor, Dil.T("Birleşik.png"))); Kaydet(o, y); U.Bitti(Dil.T("Oluşturuldu: ") + D.Ad(y)); } }
            finally { l.ForEach(b => b.Dispose()); }
        });
        E("resim.pdf", c => { var l = Dogal(c.Dosyalar); var y = l.Count == 1 ? D.Yan(l[0], "", ".pdf") : D.Tekil(Path.Combine(c.Klasor, D.Ad(c.Klasor) + ".pdf")); ResimPdf(l, y); U.Bitti(Dil.T("Oluşturuldu: ") + D.Ad(y)); });
        E("resim.gif", c =>
        {
            int ms = U.SorSayi(Dil.T("Kare süresi (milisaniye):"), 500, 20, 60000); var k = Gecici(""); Directory.CreateDirectory(k);
            try
            {
                var l = Dogal(c.Dosyalar); int w = 0, h = 0; P.Basla(l.Count + 1, Dil.T("GIF hazırlanıyor"));
                for (int i = 0; i < l.Count; i++)
                {
                    P.Adim(D.Ad(l[i])); using (var b = ResimAc(l[i]))
                    {
                        if (i == 0) { double o = Math.Min(1.0, 800.0 / Math.Max(b.Width, b.Height)); w = Math.Max(2, (int)(b.Width * o)); h = Math.Max(2, (int)(b.Height * o)); }
                        float q = Math.Min((float)w / b.Width, (float)h / b.Height); using (var s = Ciz(w, h, g => { g.Clear(Color.White); g.DrawImage(b, (w - b.Width * q) / 2, (h - b.Height * q) / 2, b.Width * q, b.Height * q); })) File.WriteAllBytes(Path.Combine(k, i.ToString("00000") + ".png"), Png(s));
                    }
                }
                P.Adim("GIF"); var y = D.Tekil(Path.Combine(c.Klasor, Dil.T("Animasyon.gif")));
                FFmpeg("-framerate", "1000/" + ms, "-i", Path.Combine(k, "%05d.png"), "-vf", "split[a][b];[a]palettegen[p];[b][p]paletteuse", "-loop", "0", y); U.Bitti(Dil.T("Oluşturuldu: ") + D.Ad(y));
            }
            finally { Directory.Delete(k, true); }
        });
        E("resim.favicon", c =>
        {
            var k = D.Tekil(Path.Combine(c.Klasor, "favicon")); Directory.CreateDirectory(k);
            using (var b = ResimAc(c.P[0]))
            {
                int n = Math.Min(b.Width, b.Height); using (var kare = b.Clone(new Rectangle((b.Width - n) / 2, (b.Height - n) / 2, n, n), PixelFormat.Format32bppArgb))
                {
                    Ico(kare, Path.Combine(k, "favicon.ico"));
                    foreach (var s in new[] { 16, 32, 48, 180, 192, 512 }) using (var o = Olcekle(kare, s, s)) File.WriteAllBytes(Path.Combine(k, s == 180 ? "apple-touch-icon.png" : "icon-" + s + ".png"), Png(o));
                }
            }
            Yaz(k, "etiketler.html", "<link rel=\"icon\" href=\"/favicon.ico\" sizes=\"any\">\n<link rel=\"icon\" type=\"image/png\" sizes=\"32x32\" href=\"/icon-32.png\">\n<link rel=\"apple-touch-icon\" href=\"/apple-touch-icon.png\">\n"); U.Bitti(Dil.T("Favicon seti hazır: ") + D.Ad(k));
        });
        E("resim.ocr", c => { P.Basla(c.P.Count, Dil.T("Yazı okunuyor")); var s = string.Join("\r\n\r\n", Dogal(c.Dosyalar).Select(p => { P.Adim(D.Ad(p)); using (var b = ResimAc(p)) return Ocr(b); })).Trim(); if (s == "") throw new Hata(Dil.T("Resimde yazı bulunamadı.")); U.PanoYaz(s); U.Bitti(Dil.T("Yazı kopyalandı (") + s.Length + Dil.T(" karakter)")); });
        E("resim.ocr-txt", c => Her(c.Dosyalar, Dil.T("Yazı çıkarıldı"), p => { string s; using (var b = ResimAc(p)) s = Ocr(b); if (s.Trim() == "") throw new Hata(Dil.T("Yazı bulunamadı.")); File.WriteAllText(D.Yan(p, "", ".txt"), s, Utf8); }));
        E("resim.renkler", c =>
        {
            using (var b = ResimAc(c.P[0])) { var l = BaskinRenkler(b).Select(Onaltilik).ToList(); U.PanoYaz(Satirla(l)); U.Bitti(Dil.T("Kopyalandı: ") + string.Join(" ", l)); }
        });
        E("resim.exif-sil", c => Her(c.Dosyalar, Dil.T("Bilgiler temizlendi"), p => { using (var b = ResimAc(p)) Kaydet(b, D.Yan(p, Dil.T(" temiz"), YazUz(p)), 95); }));
        E("resim.bilgi", c =>
        {
            var o = new StringBuilder();
            foreach (var p in c.Dosyalar)
            {
                using (var b = ResimAc(p)) { int a = b.Width, d = b.Height; while (d != 0) { int t = a % d; a = d; d = t; } o.AppendLine(D.Ad(p)).AppendLine(Dil.T("  Boyut      : ") + b.Width + " x " + b.Height + " px (" + b.Width / a + ":" + b.Height / a + ", " + (b.Width * (double)b.Height / 1e6).ToString("0.0") + " MP)").AppendLine(Dil.T("  Dosya      : ") + D.Boyut(new FileInfo(p).Length)); }
                try
                {
                    using (var s = File.OpenRead(p)) using (var i = Image.FromStream(s, false, false))
                    {
                        o.AppendLine(Dil.T("  Çözünürlük : ") + i.HorizontalResolution + Dil.T(" dpi")); var ad = new Dictionary<int, string> { { 0x10F, Dil.T("Üretici") }, { 0x110, Dil.T("Model") }, { 0x131, Dil.T("Yazılım") }, { 0x9003, Dil.T("Çekim") } };
                        foreach (var x in i.PropertyItems) if (ad.ContainsKey(x.Id) && x.Value != null) o.AppendLine("  " + ad[x.Id].PadRight(10) + " : " + Encoding.ASCII.GetString(x.Value).TrimEnd('\0'));
                        o.AppendLine(Dil.T("  Konum      : ") + (i.PropertyItems.Any(x => x.Id == 2 || x.Id == 4) ? Dil.T("VAR (paylaşmadan önce temizle)") : Dil.T("yok")));
                    }
                }
                catch (ArgumentException) { }
                o.AppendLine();
            }
            U.Rapor(Dil.T("Resim bilgileri"), o.ToString());
        });
        E("resim.duvar", c =>
        {
            var y = Path.Combine(App.Veri, "duvar-kagidi.jpg"); Directory.CreateDirectory(App.Veri); using (var b = ResimAc(c.P[0])) File.WriteAllBytes(y, Jpeg(b, 95));
            U.Sistem("duvar", () => { if (!SystemParametersInfo(20, 0, y, 3)) throw new Hata(Dil.T("Arka plan ayarlanamadı.")); }); U.Bitti(Dil.T("Arka plan değişti"));
        });
    }
    static int SinirliBoyut(string s) { int n; if (!int.TryParse(s, out n) || n > 20000) throw new Hata(Dil.T("Boyut çok büyük (en fazla 20000 px).")); return Math.Max(1, n); }

    // ---------------------------------------------------------------- Video ve ses
    static void FFmpeg(params string[] a) { FFmpeg((IEnumerable<string>)a); }
    static void FFmpeg(IEnumerable<string> a)
    {
        var l = new[] { "-hide_banner", "-nostdin", "-loglevel", "error", "-n" }.Concat(a).ToList(); var cikti = l.Last();
        try { Sr.KosZorunlu(Arac.Yol("ffmpeg"), l); }
        catch { if (File.Exists(cikti)) try { File.Delete(cikti); } catch (IOException) { } throw; }
    }
    static string Probe(string p, params string[] a) { return Sr.KosZorunlu(Arac.Yol("ffprobe"), new[] { "-v", "error" }.Concat(a).Concat(new[] { "-of", "csv=p=0", p })).Trim(); }
    static double Sure(string p) { double d; if (!double.TryParse(Probe(p, "-show_entries", "format=duration"), NumberStyles.Float, Inv, out d) || d <= 0) throw new Hata(Dil.T("Süre okunamadı.")); return d; }
    static bool SesVar(string p) { return Probe(p, "-select_streams", "a", "-show_entries", "stream=index").Length > 0; }
    static readonly string[] H264 = { "-c:v", "libx264", "-preset", "fast", "-crf", "20", "-pix_fmt", "yuv420p", "-movflags", "+faststart" };
    const string CIFT = "scale=trunc(iw/2)*2:trunc(ih/2)*2";
    /// Her dosya icin ffmpeg calistirir: -i dosya + argumanlar + "ad ek.uzanti"
    static void FF(string ad, string yapilan, Func<Ctx, string> ek, Func<Ctx, string> uz, Func<Ctx, Func<string, IEnumerable<string>>> arg)
    {
        E(ad, c => { var f = arg(c); var e = ek(c); var u = uz(c); Her(c.Dosyalar, yapilan, p => FFmpeg(new[] { "-i", p }.Concat(f(p)).Concat(new[] { D.Yan(p, e, u) }))); });
    }
    static string[] A(params string[] a) { return a; }
    static double Zaman(string s)
    {
        double t = 0; foreach (var x in s.Trim().Replace(',', '.').Split(':')) { double d; if (!double.TryParse(x, NumberStyles.Float, Inv, out d) || d < 0) throw new Hata(Dil.T("Zaman anlaşılamadı: ") + s); t = t * 60 + d; } return t;
    }
    static string N(double d) { return d.ToString("0.###", Inv); }
    static void Kes(Ctx c, Func<string, string[]> kodek)
    {
        double a = Zaman(U.Sor(Dil.T("Başlangıç (sn, dk:sn ya da sa:dk:sn):"), "0:00")); var bs = U.Sor(Dil.T("Bitiş (boş bırakılırsa sona kadar):"), ""); double b = bs.Trim() == "" ? 0 : Zaman(bs);
        if (bs.Trim() != "" && b <= a) throw new Hata(Dil.T("Bitiş başlangıçtan sonra olmalı."));
        Her(c.Dosyalar, Dil.T("Kesildi"), p => FFmpeg(A("-ss", N(a), "-i", p).Concat(b > 0 ? A("-t", N(b - a)) : A()).Concat(kodek(p)).Concat(A(D.Yan(p, Dil.T(" kesit"), kodek(p).Contains("libx264") ? ".mp4" : null)))));
    }
    static void HedefVideo(string p, double mb)
    {
        double sure = Sure(p); bool ses = SesVar(p); double toplam = mb * 8 * 1024 * 1024 * .94 / sure / 1000; int sk = ses ? (toplam > 400 ? 96 : 48) : 0; int vk = (int)(toplam - sk);
        if (vk < 60) throw new Hata(Dil.T("Video bu boyut için çok uzun; önce kes ya da daha büyük hedef seç."));
        int en = vk < 500 ? 480 : vk < 1200 ? 720 : 1080; var y = D.Yan(p, " " + N(mb) + "MB", ".mp4"); var gunluk = Gecici("");
        // Iki gecis: hedef boyutu tutturmanin guvenilir yolu.
        var ortak = A("-i", p, "-c:v", "libx264", "-preset", "medium", "-b:v", vk + "k", "-pix_fmt", "yuv420p", "-vf", "scale=-2:'min(" + en + ",trunc(ih/2)*2)'", "-passlogfile", gunluk);
        try { FFmpeg(new[] { "-y" }.Concat(ortak).Concat(A("-pass", "1", "-an", "-f", "null", "NUL"))); FFmpeg(ortak.Concat(A("-pass", "2")).Concat(ses ? A("-c:a", "aac", "-b:a", sk + "k") : A("-an")).Concat(A("-movflags", "+faststart", y))); }
        finally { foreach (var f in Directory.GetFiles(Path.GetTempPath(), Path.GetFileName(gunluk) + "*")) File.Delete(f); }
    }
    static string Tempo(double h) { var l = new List<string>(); while (h > 2) { l.Add("atempo=2"); h /= 2; } while (h < .5) { l.Add("atempo=0.5"); h *= 2; } l.Add("atempo=" + N(h)); return string.Join(",", l); }

    static void Medya()
    {
        FF("video.cevir", Dil.T("Dönüştürüldü"), c => c.Arg == "h265" ? " h265" : "", c => c.Arg == "h265" ? ".mp4" : "." + c.Arg, c => p =>
        {
            switch (c.Arg)
            {
                case "mp4": return A("-vf", CIFT).Concat(H264).Concat(A("-c:a", "aac", "-b:a", "192k"));
                case "h265": return A("-vf", CIFT, "-c:v", "libx265", "-preset", "fast", "-crf", "26", "-x265-params", "log-level=error", "-tag:v", "hvc1", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "160k", "-movflags", "+faststart");
                case "webm": return A("-c:v", "libvpx-vp9", "-crf", "32", "-b:v", "0", "-row-mt", "1", "-cpu-used", "4", "-c:a", "libopus", "-b:a", "128k");
                case "mkv": return A("-map", "0", "-c", "copy");
                case "gif": return A("-vf", "fps=12,scale='min(640,iw)':-2:flags=lanczos,split[a][b];[a]palettegen[p];[b][p]paletteuse", "-loop", "0");
                case "webp": return A("-vf", "fps=15,scale='min(640,iw)':-2:flags=lanczos", "-c:v", "libwebp_anim", "-quality", "75", "-loop", "0", "-an");
                default: throw new Hata(Dil.T("Bilinmeyen biçim: ") + c.Arg);
            }
        });
        FF("video.sikistir", Dil.T("Sıkıştırıldı"), c => Dil.T(" sıkışık"), c => ".mp4", c => p => A("-vf", CIFT, "-c:v", "libx264", "-preset", "medium", "-crf", c.Arg, "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "112k", "-movflags", "+faststart"));
        E("video.hedef", c => { double mb = c.Arg != "" ? double.Parse(c.Arg, Inv) : U.SorSayi(Dil.T("En fazla kaç MB olsun?"), 50, 1, 100000); Her(c.Dosyalar, Dil.T("Hedef boyuta indirildi"), p => HedefVideo(p, mb)); });
        FF("video.boyut", Dil.T("Boyutlandırıldı"), c => " " + c.Arg + "p", c => ".mp4", c => p => A("-vf", "scale=-2:" + c.Arg).Concat(H264).Concat(A("-c:a", "aac")));
        FF("video.dikey", Dil.T("Dikey yapıldı"), c => Dil.T(" dikey"), c => ".mp4", c => p => A("-vf", "crop='min(iw,ih*9/16)':'min(ih,iw*16/9)'," + CIFT).Concat(H264).Concat(A("-c:a", "aac")));
        FF("video.hiz", Dil.T("Hız değişti"), c => " " + c.Arg + "x", c => ".mp4", c => { double h = double.Parse(c.Arg, Inv); return p => A("-vf", "setpts=PTS/" + N(h) + "," + CIFT).Concat(H264).Concat(SesVar(p) ? A("-af", Tempo(h), "-c:a", "aac") : A("-an")); });
        FF("video.dondur", Dil.T("Döndürüldü"), c => Dil.T(" döndürülmüş"), c => ".mp4", c => p => A("-vf", (c.Arg == "90" ? "transpose=1" : c.Arg == "270" ? "transpose=2" : "hflip,vflip") + "," + CIFT).Concat(H264).Concat(A("-c:a", "aac")));
        E("video.kes", c => Kes(c, p => A("-vf", CIFT).Concat(H264).Concat(A("-c:a", "aac")).ToArray()));
        E("video.birlestir", c =>
        {
            var l = Dogal(c.Dosyalar); var wh = Probe(l[0], "-select_streams", "v:0", "-show_entries", "stream=width,height").Split('\n')[0].Trim().Split(','); int w = int.Parse(wh[0]) / 2 * 2, h = int.Parse(wh[1]) / 2 * 2; bool ses = l.All(SesVar);
            var a = new List<string>(); var f = new StringBuilder(); P.Basla(1, Dil.T("Birleştiriliyor")); P.Adim(l.Count + Dil.T(" video"));
            for (int i = 0; i < l.Count; i++) { a.Add("-i"); a.Add(l[i]); f.Append(string.Format("[{0}:v:0]scale={1}:{2}:force_original_aspect_ratio=decrease,pad={1}:{2}:(ow-iw)/2:(oh-ih)/2,setsar=1,fps=30,format=yuv420p[v{0}];", i, w, h)); if (ses) f.Append("[" + i + ":a:0]aresample=48000,aformat=channel_layouts=stereo[a" + i + "];"); }
            for (int i = 0; i < l.Count; i++) f.Append("[v" + i + "]" + (ses ? "[a" + i + "]" : ""));
            f.Append("concat=n=" + l.Count + ":v=1:a=" + (ses ? "1[v][a]" : "0[v]")); var y = D.Tekil(Path.Combine(c.Klasor, Dil.T("Birleşik.mp4")));
            FFmpeg(a.Concat(A("-filter_complex", f.ToString(), "-map", "[v]")).Concat(ses ? A("-map", "[a]", "-c:a", "aac") : A()).Concat(H264).Concat(A(y))); U.Bitti(Dil.T("Oluşturuldu: ") + D.Ad(y));
        });
        E("video.bol", c =>
        {
            int n = U.SorSayi(Dil.T("Kaç eşit parça?"), 2, 2, 200); double s = Sure(c.P[0]) / n; P.Basla(n, Dil.T("Bölünüyor"));
            for (int i = 0; i < n; i++) { P.Adim(Dil.T("Parça ") + (i + 1)); FFmpeg(A("-ss", N(i * s), "-i", c.P[0], "-t", N(s), "-vf", CIFT).Concat(H264).Concat(A("-c:a", "aac", D.Yan(c.P[0], Dil.T(" parça ") + (i + 1).ToString().PadLeft(n.ToString().Length, '0'), ".mp4")))); }
            U.Bitti(n + Dil.T(" parça oluşturuldu"));
        });
        E("video.ters", c => Her(c.Dosyalar, Dil.T("Ters çevrildi"), p => { if (Sure(p) > 180) throw new Hata(Dil.T("Tersten oynatma belleğe sığmaz; en fazla 3 dakikalık video seç.")); FFmpeg(A("-i", p, "-vf", "reverse," + CIFT).Concat(H264).Concat(SesVar(p) ? A("-af", "areverse", "-c:a", "aac") : A()).Concat(A(D.Yan(p, Dil.T(" ters"), ".mp4")))); }));
        E("video.ses", c => Her(c.Dosyalar, Dil.T("Ses çıkarıldı"), p => { if (!SesVar(p)) throw new Hata(Dil.T("Videoda ses yok.")); FFmpeg(A("-i", p, "-vn").Concat(c.Arg == "mp3" ? A("-c:a", "libmp3lame", "-q:a", "2") : A("-c:a", "pcm_s16le")).Concat(A(D.Yan(p, "", "." + c.Arg)))); }));
        FF("video.sessiz", Dil.T("Ses kaldırıldı"), c => Dil.T(" sessiz"), c => null, c => p => A("-map", "0:v", "-c", "copy", "-an"));
        FF("video.ses-esitle", Dil.T("Ses eşitlendi"), c => Dil.T(" eşit"), c => ".mp4", c => p => A("-c:v", "copy", "-af", "loudnorm=I=-16:TP=-1.5:LRA=11", "-ar", "48000", "-c:a", "aac", "-b:a", "192k"));
        E("video.kare", c => Her(c.Dosyalar, Dil.T("Kare alındı"), p => FFmpeg("-ss", N(Sure(p) * .1), "-i", p, "-frames:v", "1", "-update", "1", "-q:v", "2", D.Yan(p, Dil.T(" kapak"), ".jpg"))));
        E("video.kareler", c => Her(c.Dosyalar, Dil.T("Kareler alındı"), p => { var k = D.Tekil(Path.Combine(c.Klasor, D.Govde(p) + Dil.T(" kareler"))); Directory.CreateDirectory(k); FFmpeg("-i", p, "-vf", "fps=1", "-q:v", "2", Path.Combine(k.Replace("%", "%%"), Dil.T("kare %04d.jpg"))); }));
        E("video.tablo", c => Her(c.Dosyalar, Dil.T("Önizleme hazır"), p => FFmpeg("-i", p, "-vf", "fps=" + N(Math.Max(.001, 16 / Sure(p))) + ",scale=320:-2,tile=4x4:padding=6:margin=6", "-frames:v", "1", "-update", "1", "-q:v", "3", D.Yan(p, Dil.T(" önizleme"), ".jpg"))));
        E("video.altyazi", c => Her(c.Dosyalar, Dil.T("Altyazı gömüldü"), p =>
        {
            var s = Path.ChangeExtension(p, ".srt"); if (!File.Exists(s)) throw new Hata(Dil.T("Aynı adlı .srt bulunamadı."));
            // Filtre sozdizimi Windows yollarinda sorun cikarir: sade adli gecici UTF-8 kopya kullan.
            var t = Gecici(".srt"); File.WriteAllText(t, Oku(s).Metin, Utf8);
            try { FFmpeg(A("-i", p, "-vf", "subtitles='" + t.Replace('\\', '/').Replace(":", "\\:") + "'," + CIFT).Concat(H264).Concat(A("-c:a", "aac", D.Yan(p, Dil.T(" altyazılı"), ".mp4")))); } finally { File.Delete(t); }
        }));
        E("medya.bilgi", c => U.Rapor(Dil.T("Medya bilgileri"), string.Join("\r\n\r\n", c.Dosyalar.Select(p =>
        {
            var s = Sr.KosZorunlu(Arac.Yol("ffprobe"), A("-v", "error", "-show_entries", "format=duration,bit_rate,format_long_name:stream=index,codec_type,codec_name,width,height,r_frame_rate,sample_rate,channels,bit_rate", "-of", "default=nw=1", p));
            return D.Ad(p) + Dil.T("\r\n  dosya boyutu=") + D.Boyut(new FileInfo(p).Length) + Dil.T("\r\n  süre=") + TimeSpan.FromSeconds(Sure(p)).ToString(@"hh\:mm\:ss") + "\r\n" + string.Join("\r\n", s.Trim().Split('\n').Select(x => "  " + x.Trim()));
        }))));

        FF("ses.cevir", Dil.T("Dönüştürüldü"), c => "", c => c.Arg == "mp3k" ? ".mp3" : "." + c.Arg, c => p =>
        {
            switch (c.Arg)
            {
                case "mp3": return A("-map", "0:a", "-c:a", "libmp3lame", "-b:a", "320k"); case "mp3k": return A("-map", "0:a", "-c:a", "libmp3lame", "-b:a", "128k"); case "wav": return A("-map", "0:a", "-c:a", "pcm_s16le");
                case "flac": return A("-map", "0:a", "-c:a", "flac"); case "m4a": return A("-map", "0:a", "-c:a", "aac", "-b:a", "256k"); case "ogg": return A("-map", "0:a", "-c:a", "libvorbis", "-q:a", "6"); case "opus": return A("-map", "0:a", "-c:a", "libopus", "-b:a", "128k");
                default: throw new Hata(Dil.T("Bilinmeyen biçim: ") + c.Arg);
            }
        });
        E("ses.kes", c => Kes(c, p => A("-map", "0:a")));
        E("ses.birlestir", c =>
        {
            var l = Dogal(c.Dosyalar); P.Basla(1, Dil.T("Birleştiriliyor")); P.Adim(l.Count + Dil.T(" ses")); var y = D.Tekil(Path.Combine(c.Klasor, Dil.T("Birleşik.mp3")));
            var f = string.Concat(l.Select((x, i) => "[" + i + ":a:0]aresample=44100,aformat=channel_layouts=stereo[a" + i + "];")) + string.Concat(l.Select((x, i) => "[a" + i + "]")) + "concat=n=" + l.Count + ":v=0:a=1[a]";
            FFmpeg(l.SelectMany(x => A("-i", x)).Concat(A("-filter_complex", f, "-map", "[a]", "-b:a", "256k", y))); U.Bitti(Dil.T("Oluşturuldu: ") + D.Ad(y));
        });
        Action<string, string, string, string> af = (ad, y, ek, s) => FF("ses." + ad, y, c => " " + ek, c => null, c => p => A("-map", "0:a", "-af", s));
        FF("ses.esitle", Dil.T("Ses eşitlendi"), c => Dil.T(" eşit"), c => null, c => p => A("-map", "0:a", "-af", "loudnorm=I=-16:TP=-1.5:LRA=11", "-ar", "48000"));
        af("yukselt", Dil.T("Ses yükseltildi"), Dil.T("yüksek"), "volume=6dB,alimiter=limit=0.97");
        af("sessizlik", Dil.T("Sessizlik atıldı"), Dil.T("kırpılmış"), "silenceremove=start_periods=1:start_threshold=-50dB,areverse,silenceremove=start_periods=1:start_threshold=-50dB,areverse");
        FF("ses.mono", Dil.T("Mono yapıldı"), c => Dil.T(" mono"), c => null, c => p => A("-map", "0:a", "-ac", "1"));
        FF("ses.gecis", Dil.T("Geçiş eklendi"), c => Dil.T(" geçişli"), c => null, c => p => { double s = Sure(p), g = Math.Min(3, s / 4); return A("-map", "0:a", "-af", "afade=t=in:d=" + N(g) + ",afade=t=out:st=" + N(s - g) + ":d=" + N(g)); });
        FF("ses.hiz", Dil.T("Hız değişti"), c => " " + c.Arg + "x", c => null, c => p => A("-map", "0:a", "-af", Tempo(double.Parse(c.Arg, Inv))));
    }

    // ---------------------------------------------------------------- PDF (Ghostscript)
    static void Gs(string cihaz, string cikti, IEnumerable<string> ek, params string[] girdi)
    {
        // Ciktidaki * sayfa numarasidir (Windows adlarinda gecemez). Ghostscript'in Unicode yol destegi derlemeye gore degisir: sade adli gecici dosyalarla calis.
        var k = Gecici(""); Directory.CreateDirectory(k);
        try
        {
            var g = girdi.Select((p, i) => { var t = Path.Combine(k, "g" + i + ".pdf"); File.Copy(p, t); return t; }).ToList(); bool cok = cikti.Contains("*"); var uz = Path.GetExtension(cikti.Replace("*", "")); var o = Path.Combine(k, cok ? "o%05d" + uz : "o" + uz);
            var s = Sr.Kos(Arac.Yol("gs"), A("-dSAFER", "-dBATCH", "-dNOPAUSE", "-q", "-sDEVICE=" + cihaz, "-sOutputFile=" + o).Concat(ek).Concat(g));
            var m = s.Cikti + s.Hata;
            // Ghostscript acamadigi PDF'te de 0 koduyla donup bos dosya birakir; iletisine bakmak sart.
            if (m.Contains("Password did not work") || m.Contains("requires a password")) throw new Hata(Dil.T("PDF parolalı ya da girilen parola yanlış."));
            if (m.Contains("Couldn't initialise file") || m.Contains("No pages will be processed")) throw new Hata(Dil.T("PDF açılamadı (bozuk olabilir)."));
            var cikan = Directory.GetFiles(k, "o*").OrderBy(x => x).ToList(); if (s.Kod != 0 || cikan.Count == 0) throw new Hata(Dil.T("PDF işlenemedi: ") + (s.Cikti + s.Hata).Trim().Split('\n')[0]);
            if (!cok) File.Move(cikan[0], cikti); else for (int i = 0; i < cikan.Count; i++) File.Move(cikan[i], cikti.Replace("*", (i + 1).ToString().PadLeft(Math.Max(2, cikan.Count.ToString().Length), '0')));
        }
        finally { Directory.Delete(k, true); }
    }
    static int Sayfa(string p)
    {
        var t = Gecici(".pdf"); File.Copy(p, t);
        try { var s = Sr.Kos(Arac.Yol("gs"), A("-q", "-dNODISPLAY", "-dNOSAFER", "-c", "(" + t.Replace('\\', '/') + ") (r) file runpdfbegin pdfpagecount = quit")); int n; if (!int.TryParse(s.Cikti.Trim().Split('\n').Last().Trim(), out n)) throw new Hata(Dil.T("Sayfa sayısı okunamadı (parolalı olabilir).")); return n; } finally { File.Delete(t); }
    }
    static string SayfaKlasoru(string p, string ad) { var k = D.Tekil(Path.Combine(Path.GetDirectoryName(p), D.Govde(p) + ad)); Directory.CreateDirectory(k); return k; }
    static void Pdf()
    {
        E("pdf.birlestir", c => { var y = D.Tekil(Path.Combine(c.Klasor, Dil.T("Birleşik.pdf"))); P.Basla(1, Dil.T("PDF birleştiriliyor")); P.Adim(c.P.Count + Dil.T(" dosya")); Gs("pdfwrite", y, A(), Dogal(c.Dosyalar).ToArray()); U.Bitti(Dil.T("Oluşturuldu: ") + D.Ad(y)); });
        E("pdf.ayir", c => Her(c.Dosyalar, Dil.T("Sayfalara ayrıldı"), p => Gs("pdfwrite", Path.Combine(SayfaKlasoru(p, Dil.T(" sayfalar")), Dil.T("Sayfa *.pdf")), A(), p)));
        E("pdf.aralik", c =>
        {
            int n = Sayfa(c.P[0]); var s = U.Sor(Dil.T("Sayfalar (1-") + n + Dil.T(" arası, ör. 1,3,5-8):"), "1").Replace(" ", ""); if (!Regex.IsMatch(s, @"^\d+(-\d+)?(,\d+(-\d+)?)*$") || Regex.Matches(s, @"\d+").Cast<Match>().Any(m => m.Value.Length > 6 || int.Parse(m.Value) < 1 || int.Parse(m.Value) > n)) throw new Hata(Dil.T("Sayfa aralığı geçersiz: ") + s);
            var y = D.Yan(c.P[0], Dil.T(" s") + s.Replace(",", "_")); Gs("pdfwrite", y, A("-sPageList=" + s), c.P[0]); U.Bitti(Dil.T("Oluşturuldu: ") + D.Ad(y));
        });
        E("pdf.sikistir", c => Her(c.Dosyalar, Dil.T("Sıkıştırıldı"), p => { var y = D.Yan(p, Dil.T(" sıkışık")); Gs("pdfwrite", y, A("-dPDFSETTINGS=/" + c.Arg), p); if (new FileInfo(y).Length >= new FileInfo(p).Length) { File.Delete(y); throw new Hata(Dil.T("Zaten olabildiğince küçük, yeni dosya oluşturulmadı.")); } }));
        E("pdf.gri", c => Her(c.Dosyalar, Dil.T("Gri yapıldı"), p => Gs("pdfwrite", D.Yan(p, Dil.T(" gri")), A("-sColorConversionStrategy=Gray", "-dProcessColorModel=/DeviceGray"), p)));
        E("pdf.resim", c => Her(c.Dosyalar, Dil.T("Resimlere çevrildi"), p => Gs(c.Arg == "png" ? "png16m" : "jpeg", Path.Combine(SayfaKlasoru(p, " " + c.Arg), Dil.T("Sayfa *.") + c.Arg), A("-r200", "-dTextAlphaBits=4", "-dGraphicsAlphaBits=4", "-dJPEGQ=90"), p)));
        E("pdf.metin", c => Her(c.Dosyalar, Dil.T("Metne çevrildi"), p => { var y = D.Yan(p, "", ".txt"); Gs("txtwrite", y, A(), p); if (File.ReadAllText(y).Trim() == "") { File.Delete(y); throw new Hata(Dil.T("PDF'de metin yok (taranmış olabilir): OCR seçeneğini kullan.")); } }));
        E("pdf.ocr", c => Her(c.Dosyalar, Dil.T("OCR ile okundu"), p =>
        {
            var k = Gecici(""); Directory.CreateDirectory(k);
            try { Gs("png16m", Path.Combine(k, "s*.png"), A("-r200", "-dTextAlphaBits=4"), p); var s = string.Join("\r\n\r\n", Directory.GetFiles(k).OrderBy(x => x).Select((x, i) => { P.Simdiki = D.Ad(p) + Dil.T(" - sayfa ") + (i + 1); using (var b = ResimAc(x)) return Dil.T("--- Sayfa ") + (i + 1) + " ---\r\n" + Ocr(b); })); File.WriteAllText(D.Yan(p, Dil.T(" ocr"), ".txt"), s, Utf8); }
            finally { Directory.Delete(k, true); }
        }));
        E("pdf.parola", c => { var s = PdfParola(true); Her(c.Dosyalar, Dil.T("Parola kondu"), p => Gs("pdfwrite", D.Yan(p, Dil.T(" parolalı")), A("-sOwnerPassword=" + s, "-sUserPassword=" + s, "-dEncryptionR=3", "-dKeyLength=128", "-dCompatibilityLevel=1.4"), p)); });
        E("pdf.parola-kaldir", c => { var s = PdfParola(false); Her(c.Dosyalar, Dil.T("Parola kaldırıldı"), p => Gs("pdfwrite", D.Yan(p, Dil.T(" parolasız")), A("-sPDFPassword=" + s), p)); });
        E("pdf.bilgi", c => U.Rapor(Dil.T("PDF bilgileri"), string.Join("\r\n", c.Dosyalar.Select(p => { string n; try { n = Sayfa(p) + Dil.T(" sayfa"); } catch (Hata e) { n = e.Message; } return D.Ad(p) + "\r\n  " + n + ", " + D.Boyut(new FileInfo(p).Length) + "\r\n"; }))));
    }
    static string PdfParola(bool yeni) { var s = U.Parola(yeni); if (s.Any(x => x < 33 || x > 126)) throw new Hata(Dil.T("PDF parolasında yalnız İngilizce harf, rakam ve işaret kullanılabilir (boşluk yok).")); return s; }
}
