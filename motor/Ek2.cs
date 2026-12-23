// Ek araclar: metin, pano, uretme, dosya duzeni, guvenlik, analiz, git ve sistem.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

static partial class Eylemler
{
    // ---------------------------------------------------------------- Metin ve pano
    static string UrlKodla(string s) { var b = new StringBuilder(); for (int i = 0; i < s.Length;) { int n = Math.Min(30000, s.Length - i); if (i + n < s.Length && char.IsHighSurrogate(s[i + n - 1])) n--; b.Append(Uri.EscapeDataString(s.Substring(i, n))); i += n; } return b.ToString(); }
    static string TekSatir(string s) { return string.Join(", ", s.Split('\n').Select(x => x.Trim()).Where(x => x != "")); }
    static string Karistir(string s) { return Satirlarla(l => { var r = new Random(); return l.OrderBy(x => r.Next()).ToList(); })(s); }
    static string XmlGuzel(string s)
    {
        var d = new System.Xml.XmlDocument { XmlResolver = null }; try { d.LoadXml(s.TrimStart('\uFEFF')); } catch (System.Xml.XmlException e) { throw new Hata(Dil.T("Geçersiz XML: ") + e.Message); }
        var b = new StringBuilder(); using (var w = System.Xml.XmlWriter.Create(b, new System.Xml.XmlWriterSettings { Indent = true, NewLineChars = "\n", OmitXmlDeclaration = true })) d.Save(w);
        var bas = d.FirstChild as System.Xml.XmlDeclaration; return (bas != null ? bas.OuterXml + "\n" : "") + b + "\n";
    }
    static string YamlDeger(object o)
    {
        var s = o as string; if (o == null) return "null"; if (s == null) return JsonDeger(o);
        return Regex.IsMatch(s, @"^[\p{L}_][\p{L}\p{N} _./-]*$") && !s.EndsWith(" ") && !Regex.IsMatch(s, "^(true|false|null|yes|no|on|off|y|n)$", RegexOptions.IgnoreCase) ? s : JsonMetin(s);
    }
    static void Yaml(object o, int d, StringBuilder b)
    {
        var g = new string(' ', d * 2); var n = o as Dictionary<string, object>; var l = o as object[];
        Action<string, object> yaz = (bas, v) => { var vn = v as Dictionary<string, object>; var vl = v as object[]; if (vn != null && vn.Count == 0) b.Append(g + bas + " {}\n"); else if (vl != null && vl.Length == 0) b.Append(g + bas + " []\n"); else if (vn != null || vl != null) { b.Append(g + bas + "\n"); Yaml(v, d + 1, b); } else b.Append(g + bas + " " + YamlDeger(v) + "\n"); };
        if (n != null) foreach (var x in n) yaz(YamlDeger(x.Key) + ":", x.Value); else if (l != null) foreach (var x in l) yaz("-", x); else b.Append(g + YamlDeger(o) + "\n");
    }
    /// Turkce ve Ingilizce sayi yazimlarini tanir: 1.234,5  1,234.5  12,5  12.5
    static bool Sayi(string s, out double d)
    {
        s = s.Trim(); int v = s.LastIndexOf(','), n = s.LastIndexOf('.');
        if (v >= 0 && n >= 0) s = v > n ? s.Replace(".", "").Replace(',', '.') : s.Replace(",", ""); else if (v >= 0) s = Regex.IsMatch(s, @"^-?\d{1,3}(,\d{3}){2,}$") ? s.Replace(",", "") : s.Replace(',', '.'); else if (Regex.IsMatch(s, @"^-?\d{1,3}(\.\d{3})+$")) s = s.Replace(".", "");
        return double.TryParse(s, System.Globalization.NumberStyles.AllowLeadingSign | System.Globalization.NumberStyles.AllowDecimalPoint, Inv, out d);
    }
    static List<string> Ayikla(string s, string tur)
    {
        var r = tur == "eposta" ? @"[\w.+-]+@[\w-]+(\.[\w-]+)+" : tur == "url" ? @"https?://[^\s""'<>\])}]+" : tur == "telefon" ? @"(?<![\d.])(\+\d{1,3}[ -]?)?\(?0?\d{3}\)?[ -]?\d{3}[ -]?\d{2}[ -]?\d{2}(?![\d.])" : @"\b(?:(?:25[0-5]|2[0-4]\d|1?\d?\d)\.){3}(?:25[0-5]|2[0-4]\d|1?\d?\d)\b";
        return Regex.Matches(s, r).Cast<Match>().Select(m => m.Value.TrimEnd('.', ',', ';').Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
    static void EkMetin()
    {
        // Ayni donusum hem dosyada (metin.) hem panoda (pano.) kullanilir.
        Action<string, string, Func<string, string>> iki = (ad, y, f) => { Yerinde(ad, y, c => f); PanoIsle(ad, y, f); };
        iki("buyuk", Dil.T("Büyük harf yapıldı"), s => s.ToUpper(TR)); iki("kucuk", Dil.T("Küçük harf yapıldı"), s => s.ToLower(TR)); iki("baslik", Dil.T("Baş harfler büyütüldü"), s => TR.TextInfo.ToTitleCase(s.ToLower(TR))); iki("ascii", Dil.T("Türkçe harfler sadeleşti"), Ascii);
        iki("url-coz", Dil.T("URL çözüldü"), Uri.UnescapeDataString); iki("html-kac", Dil.T("HTML için kaçışlandı"), HtmlKac); iki("html-coz", Dil.T("HTML kaçışları çözüldü"), WebUtility.HtmlDecode); iki("tek-bosluk", Dil.T("Fazla boşluklar silindi"), s => Regex.Replace(s, @"(?<=\S)[ \t]{2,}", " ")); iki("xml-guzel", Dil.T("XML güzelleştirildi"), XmlGuzel);
        Yerinde("karistir", Dil.T("Satırlar karıştırıldı"), c => Karistir); Yerinde("url-kodla", Dil.T("Satırlar URL için kodlandı"), c => Satirlarla(l => l.Select(UrlKodla)));
        Yerinde("basa", Dil.T("Satır başlarına eklendi"), c => { var a = U.Sor(Dil.T("Her satırın başına eklenecek:")); return Satirlarla(l => l.Select(x => a + x)); }); Yerinde("sona", Dil.T("Satır sonlarına eklendi"), c => { var a = U.Sor(Dil.T("Her satırın sonuna eklenecek:")); return Satirlarla(l => l.Select(x => x + a)); });
        Yerinde("regex", Dil.T("Değiştirildi"), c => { Regex r; try { r = new Regex(U.Sor(Dil.T("Regex kalıbı:")), RegexOptions.Multiline); } catch (ArgumentException e) { throw new Hata(Dil.T("Regex hatalı: ") + e.Message); } if (r.ToString() == "") throw new Hata(Dil.T("Kalıp boş.")); var b = U.Sor(Dil.T("Yerine ($1, $2 kullanılabilir):")); return s => r.Replace(s, b); });
        E("metin.cikar", c => { var l = c.Dosyalar.SelectMany(p => Ayikla(Oku(p).Metin, c.Arg)).Distinct(StringComparer.OrdinalIgnoreCase).ToList(); if (l.Count == 0) throw new Hata(Dil.T("Hiç bulunamadı.")); U.PanoYaz(Satirla(l)); U.Bitti(l.Count + Dil.T(" sonuç kopyalandı")); });
        E("metin.sik", c => { var g = c.Dosyalar.SelectMany(p => Regex.Matches(Oku(p).Metin.ToLower(TR), @"\p{L}{3,}").Cast<Match>().Select(m => m.Value)).GroupBy(x => x).OrderByDescending(x => x.Count()).ThenBy(x => x.Key).Take(100).ToList(); U.Rapor(Dil.T("En sık geçen kelimeler"), g.Count == 0 ? Dil.T("Kelime yok.") : string.Join("\r\n", g.Select(x => x.Count().ToString().PadLeft(7) + "  " + x.Key))); });
        E("metin.hatalar", c =>
        {
            var o = new StringBuilder(); int n = 0; foreach (var p in c.Dosyalar) { var l = Satirlar(p); for (int i = 0; i < l.Length; i++) if (Regex.IsMatch(l[i], @"\b(error|exception|fatal|fail(ed|ure)?|critical|panic|traceback|hata|başarısız)\b", RegexOptions.IgnoreCase) && ++n <= 3000) o.AppendLine(D.Ad(p) + ":" + (i + 1) + ": " + l[i].Trim()); }
            U.Rapor(Dil.T("Hata satırları (") + n + ")", n == 0 ? Dil.T("Hata satırı yok.") : o.ToString());
        });
        E("metin.json-yaml", c => Her(c.Dosyalar, Dil.T("YAML yapıldı"), p => { var b = new StringBuilder(); Yaml(JsonCoz(Oku(p).Metin), 0, b); File.WriteAllText(D.Yan(p, "", ".yaml"), b.ToString(), Utf8); }));
        E("metin.csv-excel", c => Her(c.Dosyalar, Dil.T("Excel'e uygun kaydedildi"), p => File.WriteAllText(D.Yan(p, Dil.T(" excel"), ".csv"), string.Join("\r\n", CsvOku(Oku(p).Metin).Select(r => string.Join(";", r.Select(h => CsvHucre(h))))) + "\r\n", new UTF8Encoding(true))));
        E("metin.csv-md", c => Her(c.Dosyalar, Dil.T("Markdown tablosu yapıldı"), p =>
        {
            var l = CsvOku(Oku(p).Metin); if (l.Count == 0) throw new Hata(Dil.T("CSV boş.")); int n = l.Max(r => r.Count); Func<List<string>, string> sat = r => "| " + string.Join(" | ", Enumerable.Range(0, n).Select(i => i < r.Count ? Regex.Replace(r[i].Replace("|", "\\|"), "\r?\n", "<br>") : "")) + " |\n";
            File.WriteAllText(D.Yan(p, "", ".md"), sat(l[0]) + "|" + string.Concat(Enumerable.Repeat(" --- |", n)) + "\n" + string.Concat(l.Skip(1).Select(sat)), Utf8);
        }));
        E("metin.csv-ozet", c => U.Rapor(Dil.T("CSV özeti"), string.Join("\r\n", c.Dosyalar.Select(p =>
        {
            var l = CsvOku(Oku(p).Metin); if (l.Count < 2) return D.Ad(p) + Dil.T(": veri yok\r\n"); var o = new StringBuilder(D.Ad(p) + "  (" + (l.Count - 1) + Dil.T(" satır, ") + l[0].Count + Dil.T(" sütun)\r\n"));
            for (int i = 0; i < l[0].Count; i++) { var v = l.Skip(1).Where(r => i < r.Count && r[i].Trim() != "").Select(r => r[i]).ToList(); double d = 0; var s = v.Where(x => Sayi(x, out d)).Select(x => { double y; Sayi(x, out y); return y; }).ToList(); o.AppendLine("  " + l[0][i].PadRight(22) + Dil.T(" dolu ") + v.Count + Dil.T(", farklı ") + v.Distinct().Count() + (v.Count > 0 && s.Count == v.Count ? Dil.T(", en az ") + s.Min().ToString("0.##", TR) + Dil.T(", en çok ") + s.Max().ToString("0.##", TR) + Dil.T(", ortalama ") + s.Average().ToString("0.##", TR) + Dil.T(", toplam ") + s.Sum().ToString("0.##", TR) : "")); } return o.ToString();
        }))));

        PanoIsle("duz", Dil.T("Biçimsiz metne çevrildi"), s => s); PanoIsle("kirp", Dil.T("Boşluklar temizlendi"), s => Regex.Replace(string.Join("\n", s.Replace("\r\n", "\n").Split('\n').Select(x => x.Trim())), "\n{3,}", "\n\n").Trim().Replace("\n", "\r\n")); PanoIsle("sirala", Dil.T("Sıralandı"), Satirlarla(l => l.OrderBy(x => x, StringComparer.Create(TR, true)))); PanoIsle("tekil", Dil.T("Yinelenenler silindi"), Satirlarla(l => l.Distinct()));
        PanoIsle("tek-satir", Dil.T("Tek satır yapıldı"), TekSatir); PanoIsle("tirnak", Dil.T("Tırnaklı liste yapıldı"), s => string.Join(", ", s.Split('\n').Select(x => x.Trim()).Where(x => x != "").Select(x => "'" + x.Replace("'", "''") + "'"))); PanoIsle("slug", Dil.T("Web uyumlu yapıldı"), Slug); PanoIsle("json", Dil.T("JSON güzelleştirildi"), s => JsonBicim(s, true));
        PanoIsle("url-kodla", Dil.T("URL için kodlandı"), UrlKodla); PanoIsle("base64", Dil.T("Base64 yapıldı"), s => Convert.ToBase64String(Encoding.UTF8.GetBytes(s))); PanoIsle("base64-coz", Dil.T("Base64 çözüldü"), s => { try { return new UTF8Encoding(false, true).GetString(Convert.FromBase64String(Regex.Replace(s, @"\s", ""))); } catch (Exception) { throw new Hata(Dil.T("Panodaki metin geçerli Base64 değil ya da metin içermiyor.")); } });
        PanoIsle("url-temiz", Dil.T("İzleme ekleri silindi"), s => Regex.Replace(s, @"https?://\S+", m => { var q = m.Value.Split(new[] { '#' }, 2); var u = q[0].Split(new[] { '?' }, 2); var a = u.Length < 2 ? "" : string.Join("&", u[1].Split('&').Where(x => !Regex.IsMatch(x, @"^(utm_\w+|fbclid|gclid|gbraid|wbraid|dclid|msclkid|yclid|igshid|igsh|mc_[ce]id|_hs\w+|si|ref_src)(=|$)", RegexOptions.IgnoreCase))); return u[0] + (a == "" ? "" : "?" + a) + (q.Length > 1 ? "#" + q[1] : ""); }));
        E("pano.toplam", c => { double t = 0, d; int n = 0; foreach (Match m in Regex.Matches(U.PanoMetin(), @"(?<![\w.,])-?\d[\d.,]*")) if (Sayi(m.Value.TrimEnd('.', ','), out d)) { t += d; n++; } if (n == 0) throw new Hata(Dil.T("Panoda sayı yok.")); var s = t.ToString("0.######", TR); U.PanoYaz(s); U.Bitti(n + Dil.T(" sayının toplamı kopyalandı: ") + s + Dil.T(" (ortalama ") + (t / n).ToString("0.##", TR) + ")"); });
        E("pano.say", c => { var s = U.PanoMetin(); U.Bitti(s.Length + Dil.T(" karakter, ") + Regex.Matches(s, @"\S+").Count + Dil.T(" kelime, ") + s.TrimEnd('\r', '\n').Split('\n').Length + Dil.T(" satır")); });
        E("pano.ocr", c => { string s; using (var i = U.PanoGorsel()) using (var b = Ciz(i.Width, i.Height, g => g.DrawImage(i, 0, 0, i.Width, i.Height))) s = Ocr(b); if (s.Trim() == "") throw new Hata(Dil.T("Panodaki görselde yazı bulunamadı.")); U.PanoYaz(s); U.Bitti(Dil.T("Yazı kopyalandı (") + s.Length + Dil.T(" karakter)")); });
        E("pano.temizle", c => U.Sistem("pano-temizle", () => { System.Windows.Forms.Clipboard.Clear(); U.Bitti(Dil.T("Pano temizlendi")); }));

        // ---- Uret
        E("uret.parola", c => { const string h = "abcdefghjkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789!@#$%*-_=+?"; int n = c.Arg != "" ? int.Parse(c.Arg) : U.SorSayi(Dil.T("Parola kaç karakter olsun?"), 20, 8, 256); var b = new StringBuilder(); var x = new byte[1]; using (var r = RandomNumberGenerator.Create()) while (b.Length < n) { r.GetBytes(x); if (x[0] < 256 / h.Length * h.Length) b.Append(h[x[0] % h.Length]); } U.PanoGizli(b.ToString()); U.Bitti(n + Dil.T(" karakterlik parola kopyalandı (pano geçmişine yazılmadı)")); });
        E("uret.uuid", c => { var s = Guid.NewGuid().ToString(); U.PanoYaz(s); U.Bitti(Dil.T("Kopyalandı: ") + s); });
        E("uret.zaman", c => { var z = DateTime.Now; var s = c.Arg == "unix" ? ((long)(z.ToUniversalTime() - new DateTime(1970, 1, 1)).TotalSeconds).ToString() : c.Arg == "iso" ? z.ToString("yyyy-MM-ddTHH:mm:sszzz", Inv) : z.ToString(Dil.T("d MMMM yyyy, dddd"), Dil.Kultur); U.PanoYaz(s); U.Bitti(Dil.T("Kopyalandı: ") + s); });
        E("uret.lorem", c => { int n = U.SorSayi(Dil.T("Kaç paragraf?"), 3, 1, 50); var k = "Lorem ipsum dolor sit amet, consectetur adipiscing elit, sed do eiusmod tempor incididunt ut labore et dolore magna aliqua. Ut enim ad minim veniam, quis nostrud exercitation ullamco laboris nisi ut aliquip ex ea commodo consequat. Duis aute irure dolor in reprehenderit in voluptate velit esse cillum dolore eu fugiat nulla pariatur. Excepteur sint occaecat cupidatat non proident, sunt in culpa qui officia deserunt mollit anim id est laborum."; U.PanoYaz(string.Join("\r\n\r\n", Enumerable.Repeat(k, n))); U.Bitti(n + Dil.T(" paragraf kopyalandı")); });
        E("uret.qr", c => { var y = D.Tekil(Path.Combine(c.Yer, "QR " + DateTime.Now.ToString("yyyy-MM-dd HH.mm") + ".png")); Qr(U.PanoMetin().Trim(), y); U.Bitti(Dil.T("Oluşturuldu: ") + D.Ad(y)); });
        E("uret.wifi-qr", c => { Func<string, string> k = s => Regex.Replace(s, @"([\\;,:""])", "\\$1"); var ad = U.Sor(Dil.T("Wi-Fi ağının adı:")).Trim(); if (ad == "") throw new Hata(Dil.T("Ağ adı boş.")); var s2 = U.Sor(Dil.T("Wi-Fi parolası (QR kodun içine yazılır):"), "", true); var y = D.Tekil(Path.Combine(c.Yer, "Wi-Fi " + Gecerli(ad) + ".png")); Qr("WIFI:T:" + (s2 == "" ? "nopass" : "WPA") + ";S:" + k(ad) + ";P:" + k(s2) + ";;", y); U.Bitti(Dil.T("Oluşturuldu: ") + D.Ad(y)); });
        E("uret.url-kisayol", c => { var u = U.PanoMetin().Trim(); Uri a; if (!Uri.TryCreate(u, UriKind.Absolute, out a) || !Regex.IsMatch(a.Scheme, "^https?$")) throw new Hata(Dil.T("Panoda bir web adresi yok.")); var y = D.Tekil(Path.Combine(c.Yer, Gecerli(a.Host + a.AbsolutePath.TrimEnd('/')) + ".url")); File.WriteAllText(y, "[InternetShortcut]\r\nURL=" + a.AbsoluteUri + "\r\n", Encoding.Default); U.Bitti(Dil.T("Oluşturuldu: ") + D.Ad(y)); });
        E("yeni.proje-eklenti", c =>
        {
            var k = D.Tekil(Path.Combine(c.Yer, Gecerli(U.Sor(Dil.T("Eklenti adı:"), Dil.T("eklentim"))))); Yaz(k, "manifest.json", "{\n  \"manifest_version\": 3,\n  \"name\": " + JsonMetin(D.Ad(k)) + ",\n  \"version\": \"1.0.0\",\n  \"action\": { \"default_popup\": \"popup.html\" },\n  \"permissions\": []\n}\n"); Yaz(k, "popup.html", Sablon("html").Replace("</body>", Dil.T("  <h1>Merhaba</h1>\n  <script src=\"popup.js\"></script>\n</body>"))); Yaz(k, "popup.js", ""); U.Bitti(Dil.T("Tarayıcı eklentisi hazır: ") + D.Ad(k));
        });
    }
    static void PanoIsle(string ad, string yapilan, Func<string, string> f) { E("pano." + ad, c => { U.PanoYaz(f(U.PanoMetin())); U.Bitti(Dil.T("Pano: ") + yapilan); }); }
    static void Qr(string s, string y)
    {
        if (Encoding.UTF8.GetByteCount(s) > 1600) throw new Hata(Dil.T("Metin QR kod için çok uzun (en çok 1600 bayt).")); var t = Gecici(".txt"); File.WriteAllText(t, s, Utf8);
        try { FFmpeg("-f", "lavfi", "-i", "qrencodesrc=textfile=" + FYol(t) + ":expansion=none:level=M:q=800:Q=900", "-frames:v", "1", "-update", "1", y); } finally { File.Delete(t); }
    }

    // ---------------------------------------------------------------- Dosya duzeni, ad, guvenlik, analiz
    static List<List<FileInfo>> Yinelenenler(string k)
    {
        var o = new List<List<FileInfo>>(); var g = D.DosyaGez(k).Where(f => f.Length > 0).GroupBy(f => f.Length).Where(x => x.Count() > 1).ToList(); P.Basla(g.Count, Dil.T("Karşılaştırılıyor"));
        foreach (var x in g) { P.Adim(D.Boyut(x.Key)); o.AddRange(x.GroupBy(f => { try { return Ozet(f.FullName, "SHA256"); } catch (IOException) { return Guid.NewGuid().ToString(); } catch (UnauthorizedAccessException) { return Guid.NewGuid().ToString(); } }).Where(y => y.Count() > 1).Select(y => y.OrderBy(f => f.CreationTimeUtc).ThenBy(f => f.FullName.Length).ToList())); } return o;
    }
    static string Turu(byte[] b, out string uz)
    {
        Func<int, string, bool> v = (n, s) => b.Length >= n + s.Length && !s.Where((c, i) => b[n + i] != (byte)c).Any();
        var t = new[] { "0|\u0089PNG|png|PNG resmi", "0|\u00FF\u00D8\u00FF|jpg jpeg jfif|JPEG resmi", "0|GIF8|gif|GIF resmi", "8|WEBP|webp|WebP resmi", "8|WAVE|wav|WAV sesi", "8|AVI |avi|AVI videosu", "4|ftypavif|avif|AVIF resmi", "4|ftyphei|heic heif|HEIC resmi", "4|ftypM4A|m4a m4b|M4A sesi", "4|ftypqt|mov|QuickTime videosu", "4|ftyp|mp4 m4v mov m4a 3gp|MP4 videosu", "0|%PDF|pdf|PDF belgesi", "0|PK\u0003\u0004|zip docx xlsx pptx jar apk epub odt ods odp docm xlsm nupkg vsix crx|ZIP tabanlı dosya", "0|Rar!|rar|RAR arşivi", "0|7z\u00BC\u00AF|7z|7-Zip arşivi", "0|\u001F\u008B|gz tgz|GZIP arşivi", "0|MZ|exe dll sys scr ocx cpl|Windows programı", "0|ID3|mp3|MP3 sesi", "0|\u00FF\u00FB|mp3|MP3 sesi", "0|fLaC|flac|FLAC sesi", "0|OggS|ogg opus oga ogv|OGG sesi", "0|\u001AE\u00DF\u00A3|mkv webm mka|Matroska/WebM videosu", "0|\u00D0\u00CF\u0011\u00E0|doc xls ppt msi msg|Eski Office ya da MSI", "0|SQLite format 3|db sqlite sqlite3|SQLite veritabanı", "0|II*|tif tiff cr2 nef dng|TIFF/RAW resmi", "0|MM\0*|tif tiff nef|TIFF/RAW resmi", "0|BM|bmp|BMP resmi", "0|\0\0\u0001\0|ico|Windows simgesi", "0|wOF2|woff2|Web yazı tipi", "0|L\0\0\0\u0001\u0014\u0002\0|lnk|Windows kısayolu", "257|ustar|tar|TAR arşivi", "0|{\\rtf|rtf|RTF belgesi" };
        foreach (var x in t.Select(s => s.Split('|'))) if (v(int.Parse(x[0]), x[1])) { uz = x[2]; return Dil.T(x[3]); }
        uz = null; return b.Length == 0 ? Dil.T("Boş dosya") : b.Contains((byte)0) ? Dil.T("Bilinmeyen ikili dosya") : Dil.T("Düz metin");
    }
    static string AnlikYol(string k) { using (var m = MD5.Create()) return Path.Combine(App.Veri, "anlik", BitConverter.ToString(m.ComputeHash(Encoding.UTF8.GetBytes(k.TrimEnd('\\').ToLowerInvariant()))).Replace("-", "") + ".txt"); }
    static Dictionary<string, string> Anlik(string k) { return D.DosyaGez(k).ToDictionary(f => Goreli(f.FullName, k), f => f.Length + " " + f.LastWriteTimeUtc.Ticks, StringComparer.OrdinalIgnoreCase); }
    static void EkDosya()
    {
        E("duzen.harfe-gore", c => Ayir(c, f => { var h = f.Name.Substring(0, 1).ToUpper(TR); return char.IsLetter(h[0]) ? h : "0-9"; }));
        E("duzen.boyuta-gore", c => Ayir(c, f => f.Length < 1 << 20 ? Dil.T("1 MB altı") : f.Length < 100 << 20 ? "1-100 MB" : f.Length < 1L << 30 ? "100 MB - 1 GB" : Dil.T("1 GB üstü")));
        E("duzen.nli", c => { int n = U.SorSayi(Dil.T("Her klasörde kaç dosya olsun?"), 100); var s = Dogal(Directory.GetFiles(c.Yer)).Select((p, i) => new { p, i }).ToDictionary(x => x.p, x => x.i, StringComparer.OrdinalIgnoreCase); Ayir(c, f => Dil.T("Grup ") + (s[f.FullName] / n + 1).ToString("000")); });
        E("duzen.eskiler", c =>
        {
            int g = U.SorSayi(Dil.T("Kaç günden beri değişmeyenler \"Eski\" klasörüne taşınsın?"), 180, 1, 36500); var z = DateTime.Now.AddDays(-g); var l = new DirectoryInfo(c.Yer).GetFiles().Where(f => f.LastWriteTime < z && (f.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0).Select(f => f.FullName).ToList(); if (l.Count == 0) throw new Hata(Dil.T("Bu kadar eski dosya yok."));
            U.Onay(l.Count + Dil.T(" dosya \"Eski\" klasörüne taşınacak. Geri alınabilir. Devam edilsin mi?")); var k = Path.Combine(c.Yer, Dil.T("Eski")); D.KlasorAc(k); Her(l, Dil.T("Taşındı"), p => D.Tasi(p, Path.Combine(k, D.Ad(p))));
        });
        E("duzen.yapi-kopyala", c => { var h = D.Tekil(c.Yer.TrimEnd('\\') + Dil.T(" yapısı")); var l = D.Gez(c.Yer, true).OfType<DirectoryInfo>().Select(d => Goreli(d.FullName, c.Yer)).ToList(); Directory.CreateDirectory(h); foreach (var x in l) Directory.CreateDirectory(Path.Combine(h, x)); U.Bitti(l.Count + Dil.T(" klasörlük yapı oluşturuldu: ") + D.Ad(h)); });
        E("duzen.esitle", c =>
        {
            var k = U.KlasorSec(Dil.T("Yedek nereye alınsın?"), c.Klasor); var h = Path.Combine(k, D.Ad(c.Yer)); if (D.Icinde(h, c.Yer)) throw new Hata(Dil.T("Yedek, klasörün kendi içine alınamaz."));
            U.Onay(Dil.T("Yeni ve değişen dosyalar kopyalanacak:\n") + c.Yer + "\n→ " + h + Dil.T("\n\nHedefteki hiçbir dosya silinmez; daha yeni olanlara dokunulmaz.")); P.Basla(1, Dil.T("Yedekleniyor")); P.Adim(D.Ad(c.Yer));
            var s = Sr.Kos("robocopy.exe", new[] { c.Yer.TrimEnd('\\'), h, "/E", "/XO", "/XJ", "/R:1", "/W:1", "/NP", "/NDL", "/NJH", "/NS", "/NC", "/NJS", "/XX" }, null, Oem); if (s.Kod >= 8) throw new Hata(Dil.T("Bazı dosyalar kopyalanamadı:\n") + Sr.Son(s.Cikti, 6)); U.Bitti(Dil.T("Yedek güncel, ") + s.Cikti.Split('\n').Count(x => x.Trim() != "") + Dil.T(" dosya kopyalandı: ") + h);
        });
        E("duzen.yinelenen-sil", c =>
        {
            var g = Yinelenenler(c.Yer); if (g.Count == 0) throw new Hata(Dil.T("Yinelenen dosya yok.")); var l = g.SelectMany(x => x.Skip(1)).ToList();
            U.Onay(l.Count + Dil.T(" fazla kopya (") + D.Boyut(l.Sum(f => f.Length)) + Dil.T(") Geri Dönüşüm Kutusu'na atılacak. Her gruptan en eski dosya kalır.\n\n") + string.Join("\n", l.Take(12).Select(f => Goreli(f.FullName, c.Yer))) + (l.Count > 12 ? "\n..." : "")); Her(l.Select(f => f.FullName).ToList(), Dil.T("Çöpe atıldı"), D.Cop);
        });
        Adla("pano", c => { var l = U.PanoMetin().Replace("\r\n", "\n").Split('\n').Select(x => x.Trim()).Where(x => x != "").ToList(); if (l.Count != c.P.Count) throw new Hata(Dil.T("Panoda ") + l.Count + Dil.T(" satır var ama ") + c.P.Count + Dil.T(" öğe seçili.")); return (g, i) => l[i]; });
        Adla("sifir", c => { int n = Math.Max(2, c.P.SelectMany(p => Regex.Matches(D.Govde(p), @"\d+").Cast<Match>()).Select(m => m.Length).DefaultIfEmpty(0).Max()); return (g, i) => Regex.Replace(g, @"\d+", m => m.Value.PadLeft(n, '0')); });
        Adla("ilk-sil", c => { int n = U.SorSayi(Dil.T("Baştan kaç karakter silinsin?"), 1, 1, 200); return (g, i) => g.Length > n ? g.Substring(n) : ""; }); Adla("son-sil", c => { int n = U.SorSayi(Dil.T("Sondan kaç karakter silinsin?"), 1, 1, 200); return (g, i) => g.Length > n ? g.Substring(0, g.Length - n) : ""; });
        E("ad.tarih-sira", c => { var l = c.P.OrderBy(File.GetLastWriteTimeUtc).ToList(); int n = Math.Max(2, l.Count.ToString().Length), i = 0; Her(l, Dil.T("Tarih sırasına göre numaralandı"), p => D.Tasi(p, Path.Combine(Path.GetDirectoryName(p), (++i).ToString().PadLeft(n, '0') + " " + D.Ad(p)))); });
        E("ad.cozunurluk", c => Her(c.Dosyalar, Dil.T("Çözünürlük eklendi"), p => { string e; using (var b = ResimAc(p)) e = " " + b.Width + "x" + b.Height; D.Tasi(p, D.Yan(p, e)); }));
        E("ad.ozet", c => Her(c.Dosyalar, Dil.T("Özetle adlandırıldı"), p => D.Tasi(p, Path.Combine(Path.GetDirectoryName(p), Ozet(p, "SHA256").Substring(0, 16) + Path.GetExtension(p)))));

        E("guvenlik.tur", c => U.Rapor(Dil.T("Gerçek dosya türü"), string.Join("\r\n", c.Dosyalar.Select(p => { var b = new byte[512]; int n; using (var f = File.OpenRead(p)) n = f.Read(b, 0, 512); string uz; var t = Turu(b.Take(n).ToArray(), out uz); var u = Path.GetExtension(p).TrimStart('.').ToLowerInvariant(); bool uy = uz == null || uz.Split(' ').Contains(u); return D.Ad(p) + Dil.T("\r\n  İçerik : ") + t + Dil.T("\r\n  Uzantı : ") + (u == "" ? Dil.T("(yok)") : "." + u) + (uy ? "" : Dil.T("   DİKKAT: uzantı içerikle uyuşmuyor (beklenen: ") + uz.Replace(" ", ", ") + ")") + "\r\n"; }))));
        E("guvenlik.yazilar", c =>
        {
            var p = c.P[0]; byte[] b; using (var f = File.OpenRead(p)) { b = new byte[Math.Min(f.Length, 20 << 20)]; int o = 0, n; while (o < b.Length && (n = f.Read(b, o, b.Length - o)) > 0) o += n; }
            var l = Regex.Matches(Encoding.GetEncoding(28591).GetString(b), "[\x20-\x7E]{6,}|(?:[\x20-\x7E]\0){6,}").Cast<Match>().Select(m => m.Value.Replace("\0", "")).Distinct().Take(20000).ToList(); U.Rapor(Dil.T("İçindeki yazılar: ") + D.Ad(p) + " (" + l.Count + ")", l.Count == 0 ? Dil.T("Okunabilir yazı yok.") : Satirla(l));
        });
        E("guvenlik.sha-dogrula", c =>
        {
            var o = new StringBuilder(); int iyi = 0, kotu = 0; foreach (var p in c.Dosyalar) foreach (var s in Satirlar(p)) { var m = Regex.Match(s, @"^([0-9a-fA-F]{128}|[0-9a-fA-F]{64}|[0-9a-fA-F]{40}|[0-9a-fA-F]{32})\s+\*?(.+?)\s*$"); if (!m.Success) continue; int n = m.Groups[1].Length; var y = Path.Combine(c.Klasor, m.Groups[2].Value.Replace('/', '\\')); var d = !File.Exists(y) ? Dil.T("BULUNAMADI") : Ozet(y, n == 32 ? "MD5" : n == 40 ? "SHA1" : n == 64 ? "SHA256" : "SHA512") == m.Groups[1].Value.ToLowerInvariant() ? Dil.T("sağlam") : Dil.T("BOZUK"); if (d == Dil.T("sağlam")) iyi++; else kotu++; o.AppendLine(d.PadRight(12) + m.Groups[2].Value); }
            if (iyi + kotu == 0) throw new Hata(Dil.T("Dosyada özet satırı yok.")); U.Rapor(kotu == 0 ? Dil.T("Hepsi sağlam") : Dil.T("SORUN VAR"), iyi + Dil.T(" sağlam, ") + kotu + Dil.T(" sorunlu\r\n\r\n") + o);
        });
        E("guvenlik.duvar-engelle", c => { var p = c.P[0]; U.Onay(Dil.T("Bu programın internete çıkışı Windows Güvenlik Duvarı'nda engellensin mi?\n\n") + p + Dil.T("\n\nAynı menüden geri alabilirsin.")); U.Ac("netsh.exe", "advfirewall firewall add rule name=" + Sr.T("RightMaxx - " + p) + " dir=out action=block program=" + Sr.T(p), null, true, true); U.Bitti(Dil.T("İnternet erişimi engellendi: ") + D.Ad(p)); });
        E("guvenlik.duvar-ac", c => { var p = c.P[0]; U.Ac("netsh.exe", "advfirewall firewall delete rule name=" + Sr.T("RightMaxx - " + p), null, true, true); U.Bitti(Dil.T("RightMaxx'in koyduğu engel kaldırıldı: ") + D.Ad(p)); });

        Incele("benzer-resim", Dil.T("Benzer resimler"), (c, k) =>
        {
            // dHash: 9x8 griye indirip komsu piksel farkini 64 bitlik ize cevirir; boyut ve sikistirma izi degistirmez.
            var uz = new HashSet<string>(".jpg .jpeg .png .bmp .gif .webp .tif .tiff .jfif".Split(' ')); var l = D.DosyaGez(k).Where(f => uz.Contains(f.Extension.ToLowerInvariant())).Take(5000).ToList(); P.Basla(l.Count, Dil.T("Resimler inceleniyor")); var iz = new List<Tuple<FileInfo, ulong>>();
            foreach (var f in l) { P.Adim(f.Name); try { using (var b = ResimAc(f.FullName)) using (var s = Olcekle(b, 9, 8)) { var a = Pikseller(s); ulong h = 0; for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++) h = h << 1 | (Gri(a[y * 9 + x]) > Gri(a[y * 9 + x + 1]) ? 1UL : 0); iz.Add(Tuple.Create(f, h)); } } catch (IptalEx) { throw; } catch (Exception) { P.Denetle(); } }
            var o = new StringBuilder(); int n = 0; while (iz.Count > 1) { var a = iz[0]; var g = iz.Where(x => { ulong d = x.Item2 ^ a.Item2; int s = 0; while (d != 0) { d &= d - 1; s++; } return s <= 6; }).ToList(); foreach (var x in g) iz.Remove(x); if (g.Count > 1) { n++; o.AppendLine(Dil.T("Grup ") + n); foreach (var x in g.OrderByDescending(x => x.Item1.Length)) o.AppendLine("    " + D.Boyut(x.Item1.Length).PadLeft(10) + "  " + Goreli(x.Item1.FullName, k)); o.AppendLine(); } }
            return n == 0 ? "" : n + Dil.T(" benzer grup\r\n\r\n") + o;
        });
        Incele("eskiler", Dil.T("Bir yıldır değişmeyenler"), (c, k) => { var z = DateTime.Now.AddYears(-1); var l = D.DosyaGez(k).Where(f => f.LastWriteTime < z).OrderByDescending(f => f.Length).ToList(); return l.Count == 0 ? "" : l.Count + Dil.T(" dosya, ") + D.Boyut(l.Sum(f => f.Length)) + "\r\n\r\n" + string.Join("\r\n", l.Take(500).Select(f => f.LastWriteTime.ToString("dd.MM.yyyy") + D.Boyut(f.Length).PadLeft(12) + "  " + Goreli(f.FullName, k))); });
        Incele("aylar", Dil.T("Aylara göre dağılım"), (c, k) => string.Join("\r\n", D.DosyaGez(k).GroupBy(f => f.LastWriteTime.ToString("yyyy-MM")).OrderByDescending(g => g.Key).Select(g => g.Key + g.Count().ToString("N0", TR).PadLeft(9) + Dil.T(" dosya") + D.Boyut(g.Sum(f => f.Length)).PadLeft(12))));
        Incele("kisayollar", Dil.T("Bozuk kısayollar"), (c, k) => { dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); var o = new StringBuilder(); foreach (var f in D.DosyaGez(k).Where(x => x.Extension.ToLowerInvariant() == ".lnk")) { string h = s.CreateShortcut(f.FullName).TargetPath; if (h != "" && h.Length > 2 && h[1] == ':' && !D.Var(h)) o.AppendLine(Goreli(f.FullName, k) + "  →  " + h); } return o.ToString(); });
        Incele("todo", Dil.T("Yapılacak notları"), (c, k) => { var o = new StringBuilder(); int n = 0; foreach (var f in D.DosyaGez(k).Where(x => (KodUz.Contains(x.Extension.ToLowerInvariant()) || x.Extension.ToLowerInvariant() == ".md") && x.Length < 5 << 20 && !AtlaKlasor.IsMatch(x.FullName.Substring(k.TrimEnd('\\').Length)))) { string[] l; try { l = Satirlar(f.FullName); } catch (Hata) { continue; } catch (IOException) { continue; } catch (UnauthorizedAccessException) { continue; } for (int i = 0; i < l.Length; i++) if (Regex.IsMatch(l[i], @"\b(TODO|FIXME|HACK|XXX|YAPILACAK)\b") && ++n <= 2000) o.AppendLine(Goreli(f.FullName, k) + ":" + (i + 1) + ": " + (l[i].Trim().Length > 160 ? l[i].Trim().Substring(0, 160) + "..." : l[i].Trim())); } return n == 0 ? "" : n + Dil.T(" not\r\n\r\n") + o; });
        E("analiz.anlik-al", c => { P.Basla(1, Dil.T("Klasörün durumu kaydediliyor")); P.Adim(c.Yer); var a = Anlik(c.Yer); var y = AnlikYol(c.Yer); Directory.CreateDirectory(Path.GetDirectoryName(y)); File.WriteAllLines(y, new[] { DateTime.Now.ToString("dd.MM.yyyy HH:mm") }.Concat(a.Select(x => x.Value + "\t" + x.Key)), Utf8); U.Bitti(a.Count + Dil.T(" dosyanın durumu kaydedildi; sonra \"Kayıttan beri ne değişti?\" ile karşılaştır")); });
        E("analiz.anlik-fark", c =>
        {
            var y = AnlikYol(c.Yer); if (!File.Exists(y)) throw new Hata(Dil.T("Bu klasör için kayıt yok. Önce \"Klasörün durumunu kaydet\" seç.")); P.Basla(1, Dil.T("Karşılaştırılıyor")); P.Adim(c.Yer); var s = File.ReadAllLines(y, Encoding.UTF8); var e = s.Skip(1).Select(x => x.Split(new[] { '\t' }, 2)).ToDictionary(x => x[1], x => x[0], StringComparer.OrdinalIgnoreCase); var n = Anlik(c.Yer);
            Func<string, IEnumerable<string>, string> b = (t, l) => { var x = l.OrderBy(q => q).ToList(); return t + " (" + x.Count + ")\r\n" + string.Concat(x.Select(q => "    " + q + "\r\n")) + "\r\n"; }; U.Rapor(Dil.T("Kayıttan beri: ") + s[0], b(Dil.T("Eklenen"), n.Keys.Where(x => !e.ContainsKey(x))) + b(Dil.T("Silinen"), e.Keys.Where(x => !n.ContainsKey(x))) + b(Dil.T("Değişen"), n.Where(x => e.ContainsKey(x.Key) && e[x.Key] != x.Value).Select(x => x.Key)));
        });
        E("ac.code-fark", c => U.Ac(Arac.Yol("code"), "--diff " + string.Join(" ", Dogal(c.Dosyalar).Select(Sr.T))));
    }

    // ---------------------------------------------------------------- Git, gelistirici, sistem
    [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint f);
    static string SurecAdi(int pid) { try { using (var p = Process.GetProcessById(pid)) return p.ProcessName; } catch (ArgumentException) { return "?"; } }
    static List<string[]> Baglantilar() { return Sr.KosZorunlu("netstat.exe", new[] { "-ano" }, null, Oem).Split('\n').Select(x => Regex.Split(x.Trim(), @"\s+")).Where(x => x.Length >= 4 && (x[0] == "TCP" || x[0] == "UDP")).ToList(); }
    static void EkSistem()
    {
        GitRapor("getir", "git fetch", Dil.T("Tamam."), "fetch", "--all", "--prune"); GitRapor("katki", Dil.T("Katkı yapanlar"), Dil.T("Commit yok."), "shortlog", "-sne", "HEAD"); GitRapor("birlesmis", Dil.T("Birleştirilmiş dallar"), Dil.T("Yok."), "branch", "--merged"); GitRapor("bugun", Dil.T("Bugünkü commitler"), Dil.T("Bugün commit yok."), "log", "--since=midnight", "--date=format:%H:%M", "--pretty=format:%h  %ad  %an  %s"); GitRapor("boyut", Dil.T("Depo boyutu"), "", "count-objects", "-vH"); GitRapor("grafik", Dil.T("Dal grafiği"), Dil.T("Commit yok."), "log", "--graph", "--all", "-80", "--date=short", "--pretty=format:%h %ad %an  %s%d");
        E("git.dal-degistir", c => { var l = G(c, "branch", "--format=%(refname:short)").Split('\n').Select(x => x.Trim()).Where(x => x != "").ToList(); var d = U.Sor(Dil.T("Geçilecek dal (") + string.Join(", ", l.Take(8)) + (l.Count > 8 ? "..." : "") + "):").Trim(); if (!l.Contains(d)) throw new Hata(Dil.T("Böyle bir yerel dal yok: ") + d); G(c, "checkout", d); U.Bitti(Dil.T("Geçilen dal: ") + d); });
        E("git.etiket", c => { var e = U.Sor(Dil.T("Yeni etiket (ör. v1.2.0):")).Trim(); if (e == "" || e.StartsWith("-")) throw new Hata(Dil.T("Geçersiz etiket.")); G(c, "tag", "-a", e, "-m", e); U.Bitti(Dil.T("Etiket oluşturuldu: ") + e); });
        E("git.ara", c => { var a = U.Sor(Dil.T("Geçmişte aranacak kod parçası:")); if (a == "") throw new Hata(Dil.T("Aranan metin boş.")); var s = G(c, "log", "--all", "-S" + a, "--date=format:%d.%m.%Y", "--pretty=format:%h  %ad  %an  %s"); U.Rapor(Dil.T("Bu metni ekleyen ya da silen commitler"), s == "" ? Dil.T("Bulunamadı.") : s); });
        E("git.yama", c => { var s = G(c, "diff", "HEAD", "--binary"); if (s == "") throw new Hata(Dil.T("Kaydedilmemiş değişiklik yok.")); var y = D.Tekil(Path.Combine(c.Yer, Dil.T("degisiklik ") + DateTime.Now.ToString("yyyy-MM-dd HH.mm") + ".patch")); File.WriteAllText(y, s + "\n", Utf8); U.Bitti(Dil.T("Oluşturuldu: ") + D.Ad(y)); });
        E("git.zip", c => { var k = G(c, "rev-parse", "--show-toplevel").Replace('/', '\\'); var y = D.Tekil(Path.Combine(Path.GetDirectoryName(k), D.Ad(k) + " " + G(c, "rev-parse", "--short", "HEAD") + ".zip")); G(c, "-C", k, "archive", "--format=zip", "-o", y, "HEAD"); U.Bitti(Dil.T("Oluşturuldu: ") + y); });
        E("git.desktop", c => U.Ac("x-github-client://openLocalRepo/" + Uri.EscapeDataString(G(c, "rev-parse", "--show-toplevel"))));
        E("gelistir.betikler", c => { var p = Path.Combine(c.Yer, "package.json"); if (!File.Exists(p)) throw new Hata(Dil.T("Bu klasörde package.json yok.")); var d = JsonCoz(Oku(p).Metin) as Dictionary<string, object>; object o; var s = d != null && d.TryGetValue("scripts", out o) ? o as Dictionary<string, object> : null; U.Rapor(Dil.T("npm betikleri"), s == null || s.Count == 0 ? Dil.T("Betik yok.") : string.Join("\r\n", s.Select(x => ("npm run " + x.Key).PadRight(28) + x.Value))); });
        E("gelistir.env-ornek", c => { var p = Path.Combine(c.Yer, ".env"); if (!File.Exists(p)) throw new Hata(Dil.T("Bu klasörde .env yok.")); var y = D.Tekil(Path.Combine(c.Yer, ".env.example")); File.WriteAllText(y, string.Join("\n", Satirlar(p).Select(x => Regex.Replace(x, @"^(\s*(?:export\s+)?[A-Za-z_][\w.]*\s*=).*$", "$1"))), Utf8); U.Bitti(Dil.T("Değerler boşaltılarak oluşturuldu: ") + D.Ad(y)); });
        E("gelistir.port", c => { int n = U.SorSayi(Dil.T("Hangi port?"), 3000, 1, 65535); var l = Baglantilar().Where(x => x[1].EndsWith(":" + n) && (x[0] == "UDP" || x.Length > 4 && x[2].EndsWith(":0"))).Select(x => int.Parse(x.Last())).Distinct().ToList(); U.Rapor(Dil.T("Port ") + n, l.Count == 0 ? Dil.T("Bu portu kimse kullanmıyor.") : string.Join("\r\n", l.Select(i => SurecAdi(i) + " (PID " + i + ")"))); });
        E("sistem.baglantilar", c => { var l = Baglantilar(); U.Rapor(Dil.T("Ağ bağlantıları"), Dil.T("DİNLEYEN PORTLAR\r\n") + string.Join("\r\n", l.Where(x => x[0] == "TCP" && x.Length > 4 && x[2].EndsWith(":0")).Select(x => new { P = int.Parse(x[1].Substring(x[1].LastIndexOf(':') + 1)), A = x[1], S = SurecAdi(int.Parse(x.Last())) }).OrderBy(x => x.P).Select(x => "  " + x.A.PadRight(28) + x.S).Distinct()) + Dil.T("\r\n\r\nAÇIK BAĞLANTILAR\r\n") + string.Join("\r\n", l.Where(x => x[0] == "TCP" && x.Length > 4 && !x[2].EndsWith(":0")).Select(x => "  " + x[2].PadRight(46) + SurecAdi(int.Parse(x.Last()))).Distinct().OrderBy(x => x))); });
        E("sistem.dis-ip", c => U.Sistem("dis-ip", () => { ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; string i; using (var w = new WebClient()) try { i = w.DownloadString("https://api.ipify.org").Trim(); } catch (WebException) { throw new Hata(Dil.T("İnternete ulaşılamadı.")); } U.PanoYaz(i); U.Bitti(Dil.T("Dış IP kopyalandı: ") + i); }));
        E("sistem.ping", c => { var a = U.Sor(Dil.T("Adres:"), "8.8.8.8").Trim(); if (!Regex.IsMatch(a, @"^[A-Za-z0-9][A-Za-z0-9.:-]*$")) throw new Hata(Dil.T("Geçersiz adres.")); U.Ac("cmd.exe", "/k " + (c.Arg == "iz" ? "tracert " : "ping -n 20 ") + a); });
        E("sistem.klasor", c => U.Ac("explorer.exe", "shell:" + c.Arg)); E("sistem.hosts", c => U.Ac("notepad.exe", Path.Combine(Environment.SystemDirectory, "drivers\\etc\\hosts"), null, true));
        E("sistem.konsol", c => U.Ac("cmd.exe", "/k " + c.Arg)); E("sistem.konsol-yonetici", c => { U.Onay(Dil.T("Yönetici olarak çalıştırılsın mı?\n\n") + c.Arg); U.Ac("cmd.exe", "/k " + c.Arg, null, true); });
        E("sistem.islemler", c => { var l = Process.GetProcesses().GroupBy(p => p.ProcessName).Select(g => new { g.Key, N = g.Count(), B = g.Sum(p => { try { return p.WorkingSet64; } catch (InvalidOperationException) { return 0; } }) }).OrderByDescending(x => x.B).ToList(); U.Rapor(Dil.T("Bellek kullanımı"), Dil.T("Toplam: ") + D.Boyut(l.Sum(x => x.B)) + "\r\n\r\n" + string.Join("\r\n", l.Take(40).Select(x => D.Boyut(x.B).PadLeft(12) + "  " + x.Key + (x.N > 1 ? " (" + x.N + ")" : "")))); });
        E("sistem.programlar", c =>
        {
            var l = new SortedDictionary<string, string>(StringComparer.Create(TR, true)); foreach (var kok in new[] { Registry.LocalMachine, Registry.CurrentUser }) foreach (var y in new[] { @"Software\Microsoft\Windows\CurrentVersion\Uninstall", @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall" }) using (var k = kok.OpenSubKey(y)) if (k != null) foreach (var a in k.GetSubKeyNames()) using (var s = k.OpenSubKey(a)) { var ad = s == null ? null : s.GetValue("DisplayName") as string; if (!string.IsNullOrWhiteSpace(ad) && Convert.ToString(s.GetValue("SystemComponent")) != "1") l[ad.Trim()] = Convert.ToString(s.GetValue("DisplayVersion")); }
            U.Rapor(Dil.T("Yüklü programlar (") + l.Count + ")", string.Join("\r\n", l.Select(x => x.Key.PadRight(60) + "  " + x.Value)));
        });
        E("sistem.baslangic", c =>
        {
            var o = new StringBuilder(); foreach (var kok in new[] { Registry.CurrentUser, Registry.LocalMachine }) foreach (var y in new[] { @"Software\Microsoft\Windows\CurrentVersion\Run", @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run" }) using (var k = kok.OpenSubKey(y)) if (k != null) foreach (var a in k.GetValueNames()) o.AppendLine(a.PadRight(32) + "  " + k.GetValue(a));
            foreach (var s in new[] { Environment.SpecialFolder.Startup, Environment.SpecialFolder.CommonStartup }) { var y = Environment.GetFolderPath(s); if (Directory.Exists(y)) foreach (var f in Directory.GetFiles(y).Where(x => !x.EndsWith("desktop.ini"))) o.AppendLine(D.Ad(f).PadRight(32) + "  " + y); } U.Rapor(Dil.T("Açılışta çalışanlar"), o.Length == 0 ? Dil.T("Yok.") : o.ToString());
        });
        E("sistem.pil", c => { Directory.CreateDirectory(App.Veri); var y = Path.Combine(App.Veri, "pil-raporu.html"); if (File.Exists(y)) File.Delete(y); Sr.KosZorunlu("powercfg.exe", new[] { "/batteryreport", "/output", y }, null, Oem); U.Ac(y); });
        E("sistem.winget", c => { U.Onay(Dil.T("winget'in bulduğu bütün güncellemeler kurulsun mu? Bir terminal penceresinde çalışır.")); U.Ac("cmd.exe", "/k winget upgrade --all"); });
        E("sistem.uyanik", c => { int dk = c.Arg != "" ? int.Parse(c.Arg) : U.SorSayi(Dil.T("Kaç dakika uyanık kalsın?"), 120, 1, 1440); var s = DateTime.Now.AddMinutes(dk); U.Sistem("uyanik " + dk, () => { P.Basla(1, Dil.T("Bilgisayar uyanık tutuluyor")); P.Adim(s.ToString("HH:mm") + Dil.T("'e kadar. Bitirmek için İptal'e bas.")); SetThreadExecutionState(0x80000003); try { while (DateTime.Now < s) { P.Denetle(); System.Threading.Thread.Sleep(500); } } finally { SetThreadExecutionState(0x80000000); } U.Bitti(Dil.T("Uyanık tutma bitti")); }); });
    }
}
