// Metin, arsiv ve guvenlik eylemleri.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

static partial class Eylemler
{
    static readonly Encoding Oem = Encoding.GetEncoding(System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage);

    class MetinDosya { public string Metin; public Encoding Kod; }
    /// Kodlamayi algilar: BOM > gecerli UTF-8 > sistem kod sayfasi (Turkce Windows'ta 1254).
    static MetinDosya Oku(string p)
    {
        if (new FileInfo(p).Length > 200L << 20) throw new Hata(Dil.T("Dosya metin işlemi için çok büyük (en çok 200 MB)."));
        var b = File.ReadAllBytes(p); Encoding k; int bas = 0;
        if (b.Length >= 3 && b[0] == 0xEF && b[1] == 0xBB && b[2] == 0xBF) { k = new UTF8Encoding(true); bas = 3; }
        else if (b.Length >= 2 && b[0] == 0xFF && b[1] == 0xFE) { k = Encoding.Unicode; bas = 2; }
        else if (b.Length >= 2 && b[0] == 0xFE && b[1] == 0xFF) { k = Encoding.BigEndianUnicode; bas = 2; }
        else
        {
            if (b.Take(8000).Contains((byte)0)) throw new Hata(Dil.T("Bu bir metin dosyası değil."));
            try { return new MetinDosya { Metin = new UTF8Encoding(false, true).GetString(b), Kod = Utf8 }; } catch (DecoderFallbackException) { k = Encoding.Default; }
        }
        return new MetinDosya { Metin = k.GetString(b, bas, b.Length - bas), Kod = k };
    }
    /// Yerinde degistirir; ozgun dosya once yedeklenir.
    static void Degistir(string p, Func<string, string> f, Encoding yeni = null)
    {
        var o = Oku(p); var s = f(o.Metin); var k = yeni ?? o.Kod;
        if (k.GetString(k.GetBytes(s)) != s) throw new Hata(Dil.T("Bazı karakterler bu kodlamada yok; dosya değiştirilmedi."));
        if (s == o.Metin && k.GetPreamble().Length == o.Kod.GetPreamble().Length && k.CodePage == o.Kod.CodePage) return;
        D.Yedekle(p); File.WriteAllText(p, s, k);
    }
    static void Yerinde(string ad, string yapilan, Func<Ctx, Func<string, string>> hazirla) { E("metin." + ad, c => { var f = hazirla(c); Her(c.Dosyalar, yapilan, p => Degistir(p, f)); }); }
    static Func<string, string> Satirlarla(Func<List<string>, IEnumerable<string>> f)
    {
        return s => { var n = s.Contains("\r\n") ? "\r\n" : "\n"; bool son = s.EndsWith("\n"); var l = s.Replace("\r\n", "\n").Split('\n').ToList(); if (son) l.RemoveAt(l.Count - 1); return string.Join(n, f(l)) + (son ? n : ""); };
    }

    // JSON: deger ve anahtar sirasini korumak icin nesneye cevirmeden bicimlendir.
    static object JsonCoz(string s) { try { return new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 500 }.DeserializeObject(s); } catch (ArgumentException e) { throw new Hata(Dil.T("Geçersiz JSON: ") + e.Message); } }
    static string JsonBicim(string s, bool guzel)
    {
        JsonCoz(s); var b = new StringBuilder(); int d = 0; bool m = false; Action nl = () => { if (guzel) b.Append('\n').Append(' ', d * 2); };
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (m) { b.Append(c); if (c == '\\') b.Append(s[++i]); else if (c == '"') m = false; continue; }
            if (char.IsWhiteSpace(c)) continue;
            if (c == '"') { m = true; b.Append(c); }
            else if (c == '{' || c == '[') { int j = i + 1; while (j < s.Length && char.IsWhiteSpace(s[j])) j++; if (j < s.Length && (s[j] == '}' || s[j] == ']')) { b.Append(c).Append(s[j]); i = j; } else { b.Append(c); d++; nl(); } }
            else if (c == '}' || c == ']') { d--; nl(); b.Append(c); }
            else if (c == ',') { b.Append(c); nl(); }
            else if (c == ':') b.Append(guzel ? ": " : ":");
            else b.Append(c);
        }
        return b + (guzel ? "\n" : "");
    }
    static List<List<string>> CsvOku(string s)
    {
        var ilk = s.Split('\n')[0]; char a = new[] { ';', '\t', ',' }.OrderByDescending(x => ilk.Count(y => y == x)).First();
        var r = new List<List<string>>(); var sat = new List<string>(); var h = new StringBuilder(); bool t = false;
        Action hucre = () => { sat.Add(h.ToString()); h.Clear(); }; Action satir = () => { hucre(); if (sat.Count > 1 || sat[0] != "") r.Add(sat); sat = new List<string>(); };
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (t) { if (c == '"') { if (i + 1 < s.Length && s[i + 1] == '"') { h.Append('"'); i++; } else t = false; } else h.Append(c); }
            else if (c == '"' && h.Length == 0) t = true; else if (c == a) hucre(); else if (c == '\n') satir(); else if (c != '\r') h.Append(c);
        }
        if (h.Length > 0 || sat.Count > 0) satir(); return r;
    }
    static string CsvHucre(string s, char a = ';')
    {
        s = s ?? ""; return s.IndexOfAny(new[] { a, '"', '\n', '\r' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
    }
    static string JsonDeger(object o) { if (o == null) return ""; var f = o as IFormattable; if (o is string) return (string)o; if (o is bool) return (bool)o ? "true" : "false"; return f != null ? f.ToString(null, Inv) : new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Serialize(o); }

    static string MdSatir(string s)
    {
        var kod = new List<string>(); s = Regex.Replace(s, "`([^`]+)`", m => { kod.Add(HtmlKac(m.Groups[1].Value)); return "\u0001" + (kod.Count - 1) + "\u0001"; });
        s = HtmlKac(s); s = Regex.Replace(s, @"!\[([^\]]*)\]\(([^)\s]+)\)", "<img src=\"$2\" alt=\"$1\">"); s = Regex.Replace(s, @"\[([^\]]+)\]\(([^)\s]+)\)", "<a href=\"$2\">$1</a>");
        s = Regex.Replace(s, @"\*\*(.+?)\*\*", "<strong>$1</strong>"); s = Regex.Replace(s, @"(?<!\*)\*([^*\s][^*]*)\*", "<em>$1</em>"); s = Regex.Replace(s, "~~(.+?)~~", "<del>$1</del>");
        return Regex.Replace(s, "\u0001(\\d+)\u0001", m => "<code>" + kod[int.Parse(m.Groups[1].Value)] + "</code>");
    }
    static string MdHtml(string s, string baslik)
    {
        var b = new StringBuilder(); string liste = null; bool kod = false, tablo = false; var par = new List<string>();
        Action parBit = () => { if (par.Count > 0) { b.Append("<p>" + string.Join("<br>\n", par.Select(MdSatir)) + "</p>\n"); par.Clear(); } };
        Action bit = () => { parBit(); if (liste != null) { b.Append("</" + liste + ">\n"); liste = null; } if (tablo) { b.Append("</table>\n"); tablo = false; } };
        foreach (var ham in s.Replace("\r\n", "\n").Split('\n'))
        {
            var t = ham.Trim(); if (t.StartsWith("```")) { bit(); b.Append(kod ? "</code></pre>\n" : "<pre><code>"); kod = !kod; continue; }
            if (kod) { b.Append(HtmlKac(ham) + "\n"); continue; }
            Match m;
            if (t == "") bit();
            else if ((m = Regex.Match(t, "^(#{1,6})\\s+(.*)$")).Success) { bit(); int n = m.Groups[1].Length; b.Append("<h" + n + ">" + MdSatir(m.Groups[2].Value) + "</h" + n + ">\n"); }
            else if (Regex.IsMatch(t, @"^([-*_])(\s*\1){2,}$")) { bit(); b.Append("<hr>\n"); }
            else if ((m = Regex.Match(t, @"^(?:([-*+])|\d+[.)])\s+(.*)$")).Success) { parBit(); var y = m.Groups[1].Success ? "ul" : "ol"; if (liste != y) { bit(); b.Append("<" + y + ">\n"); liste = y; } b.Append("<li>" + MdSatir(m.Groups[2].Value) + "</li>\n"); }
            else if (t.StartsWith("> ")) { bit(); b.Append("<blockquote>" + MdSatir(t.Substring(2)) + "</blockquote>\n"); }
            else if (t.StartsWith("|") && t.EndsWith("|") && t.Length > 1) { if (Regex.IsMatch(t, @"^[|\s:-]+$")) continue; string h = "td"; if (!tablo) { bit(); b.Append("<table>\n"); tablo = true; h = "th"; } b.Append("<tr>" + string.Concat(t.Trim('|').Split('|').Select(x => "<" + h + ">" + MdSatir(x.Trim()) + "</" + h + ">")) + "</tr>\n"); }
            else { if (liste != null || tablo) bit(); par.Add(t); }
        }
        bit(); if (kod) b.Append("</code></pre>\n");
        return Dil.T("<!DOCTYPE html>\n<html lang=\"tr\">\n<head>\n<meta charset=\"UTF-8\">\n<title>") + HtmlKac(baslik) + "</title>\n<style>body{max-width:760px;margin:40px auto;padding:0 16px;font:16px/1.6 system-ui,sans-serif}pre{background:#f4f4f4;padding:12px;overflow:auto}table{border-collapse:collapse}td,th{border:1px solid #ccc;padding:4px 10px}img{max-width:100%}</style>\n</head>\n<body>\n" + b + "</body>\n</html>\n";
    }
    /// En uzun ortak alt diziyle satir farki.
    static string Fark(string[] a, string[] b)
    {
        int on = 0; while (on < a.Length && on < b.Length && a[on] == b[on]) on++; int s = 0; while (s < a.Length - on && s < b.Length - on && a[a.Length - 1 - s] == b[b.Length - 1 - s]) s++;
        int n = a.Length - on - s, m = b.Length - on - s; if ((long)n * m > 25000000) throw new Hata(Dil.T("Dosyalar satır satır karşılaştırmak için çok farklı/büyük."));
        var t = new int[n + 1, m + 1]; for (int i = n - 1; i >= 0; i--) { P.Denetle(); for (int j = m - 1; j >= 0; j--) t[i, j] = a[on + i] == b[on + j] ? t[i + 1, j + 1] + 1 : Math.Max(t[i + 1, j], t[i, j + 1]); }
        var o = new StringBuilder(); int x = 0, y = 0, eksi = 0, arti = 0;
        while (x < n || y < m)
        {
            if (x < n && y < m && a[on + x] == b[on + y]) { x++; y++; }
            else if (y >= m || (x < n && t[x + 1, y] >= t[x, y + 1])) { o.AppendLine((on + x + 1).ToString().PadLeft(6) + " - " + a[on + x]); x++; eksi++; }
            else { o.AppendLine((on + y + 1).ToString().PadLeft(6) + " + " + b[on + y]); y++; arti++; }
        }
        return eksi + arti == 0 ? Dil.T("Satırlar aynı.") : eksi + Dil.T(" satır silinmiş, ") + arti + Dil.T(" satır eklenmiş\r\n\r\n") + o;
    }
    static string[] Satirlar(string p) { return Oku(p).Metin.Replace("\r\n", "\n").Split('\n'); }

    static void Metin()
    {
        E("metin.kod", c => { var k = c.Arg == "utf8" ? new UTF8Encoding(false) : c.Arg == "utf8bom" ? new UTF8Encoding(true) : Encoding.GetEncoding(int.Parse(c.Arg)); Her(c.Dosyalar, Dil.T("Kodlama değişti"), p => Degistir(p, s => s, k)); });
        Yerinde("satir", Dil.T("Satır sonları değişti"), c => s => { s = s.Replace("\r\n", "\n").Replace('\r', '\n'); return c.Arg == "crlf" ? s.Replace("\n", "\r\n") : s; });
        Yerinde("sekme", Dil.T("Sekmeler değişti"), c => s => s.Replace("\t", "    "));
        Yerinde("sirala", Dil.T("Sıralandı"), c => Satirlarla(l => l.OrderBy(x => x, StringComparer.Create(TR, true)))); Yerinde("sirala-ters", Dil.T("Sıralandı"), c => Satirlarla(l => l.OrderByDescending(x => x, StringComparer.Create(TR, true))));
        Yerinde("tekil", Dil.T("Yinelenenler silindi"), c => Satirlarla(l => l.Distinct())); Yerinde("bos-sil", Dil.T("Boş satırlar silindi"), c => Satirlarla(l => l.Where(x => x.Trim() != "")));
        Yerinde("kirp", Dil.T("Boşluklar silindi"), c => Satirlarla(l => l.Select(x => x.TrimEnd()))); Yerinde("ters", Dil.T("Ters çevrildi"), c => Satirlarla(l => { l.Reverse(); return l; }));
        Yerinde("numara", Dil.T("Numaralandı"), c => Satirlarla(l => l.Select((x, i) => (i + 1).ToString().PadLeft(l.Count.ToString().Length) + "  " + x)));
        Yerinde("degistir", Dil.T("Değiştirildi"), c => { var a = U.Sor(Dil.T("Aranan:")); if (a == "") throw new Hata(Dil.T("Aranan metin boş.")); var b = U.Sor(Dil.T("Yerine:")); return s => s.Replace(a, b); });
        E("metin.ara", c =>
        {
            var a = U.Sor(Dil.T("Aranan:")); if (a == "") throw new Hata(Dil.T("Aranan metin boş.")); var o = new StringBuilder(); int n = 0;
            foreach (var p in c.Dosyalar) { var l = Satirlar(p); for (int i = 0; i < l.Length; i++) if (l[i].IndexOf(a, StringComparison.CurrentCultureIgnoreCase) >= 0 && ++n <= 5000) o.AppendLine(D.Ad(p) + ":" + (i + 1) + ": " + l[i].Trim()); }
            U.Rapor(Dil.T("Arama: ") + a + " (" + n + Dil.T(" satır)"), n == 0 ? Dil.T("Bulunamadı.") : o.ToString());
        });
        E("metin.istatistik", c =>
        {
            var o = new StringBuilder(); foreach (var p in c.Dosyalar) { var d = Oku(p); var s = d.Metin; o.AppendLine(D.Ad(p)).AppendLine(Dil.T("  Satır            : ") + (s == "" ? 0 : s.TrimEnd('\r', '\n').Split('\n').Length)).AppendLine(Dil.T("  Kelime           : ") + Regex.Matches(s, @"\S+").Count).AppendLine(Dil.T("  Karakter         : ") + s.Length).AppendLine(Dil.T("  Boşluksuz        : ") + s.Count(x => !char.IsWhiteSpace(x))).AppendLine(Dil.T("  Kodlama          : ") + d.Kod.WebName + (d.Kod.GetPreamble().Length > 0 ? " (BOM)" : "")).AppendLine(Dil.T("  Satır sonu       : ") + (s.Contains("\r\n") ? "CRLF" : "LF")).AppendLine(); }
            U.Rapor(Dil.T("Metin istatistiği"), o.ToString());
        });
        E("metin.birlestir", c => { var l = Dogal(c.Dosyalar); var y = D.Tekil(Path.Combine(c.Klasor, Dil.T("Birleşik") + Path.GetExtension(l[0]))); File.WriteAllText(y, string.Join("\r\n", l.Select(p => Oku(p).Metin.TrimEnd('\r', '\n'))) + "\r\n", Utf8); U.Bitti(Dil.T("Oluşturuldu: ") + D.Ad(y)); });
        E("metin.bol", c =>
        {
            int n = U.SorSayi(Dil.T("Her parçada kaç satır olsun?"), 1000); var d = Oku(c.P[0]); var l = d.Metin.Split('\n').ToList(); if (l.Last() == "") l.RemoveAt(l.Count - 1); int k = (l.Count + n - 1) / n; if (k > 5000) throw new Hata(k + Dil.T(" parça çıkardı; satır sayısını artır."));
            for (int i = 0; i < k; i++) File.WriteAllText(D.Yan(c.P[0], Dil.T(" parça ") + (i + 1).ToString().PadLeft(k.ToString().Length, '0')), string.Join("\n", l.Skip(i * n).Take(n)) + "\n", d.Kod); U.Bitti(k + Dil.T(" parçaya bölündü"));
        });
        E("metin.fark", c => { var d = c.Dosyalar; U.Rapor(Dil.T("Fark: ") + D.Ad(d[0]) + " → " + D.Ad(d[1]), Fark(Satirlar(d[0]), Satirlar(d[1]))); });
        Yerinde("json-guzel", Dil.T("JSON güzelleştirildi"), c => s => JsonBicim(s, true)); Yerinde("json-kucult", Dil.T("JSON küçültüldü"), c => s => JsonBicim(s, false));
        E("metin.json-dogrula", c => Her(c.Dosyalar, Dil.T("Geçerli JSON"), p => JsonCoz(Oku(p).Metin)));
        E("metin.json-csv", c => Her(c.Dosyalar, Dil.T("CSV yapıldı"), p =>
        {
            var dizi = JsonCoz(Oku(p).Metin) as object[]; if (dizi == null || dizi.Length == 0 || !dizi.All(x => x is Dictionary<string, object>)) throw new Hata(Dil.T("JSON, nesnelerden oluşan bir dizi olmalı: [{...}, {...}]"));
            var l = dizi.Cast<Dictionary<string, object>>().ToList(); var b = l.SelectMany(x => x.Keys).Distinct().ToList();
            File.WriteAllText(D.Yan(p, "", ".csv"), string.Join("\r\n", new[] { string.Join(";", b.Select(x => CsvHucre(x))) }.Concat(l.Select(x => string.Join(";", b.Select(k => x.ContainsKey(k) ? CsvHucre(JsonDeger(x[k])) : ""))))) + "\r\n", new UTF8Encoding(true)); // Excel, UTF-8'i BOM ile tanir
        }));
        E("metin.csv-json", c => Her(c.Dosyalar, Dil.T("JSON yapıldı"), p =>
        {
            var l = CsvOku(Oku(p).Metin); if (l.Count < 2) throw new Hata(Dil.T("CSV'de başlık ve en az bir satır olmalı.")); var b = l[0];
            File.WriteAllText(D.Yan(p, "", ".json"), "[\n" + string.Join(",\n", l.Skip(1).Select(x => "  {" + string.Join(", ", b.Select((k, i) => JsonMetin(k) + ": " + JsonMetin(i < x.Count ? x[i] : ""))) + "}")) + "\n]\n", Utf8);
        }));
        E("metin.md-html", c => Her(c.Dosyalar, Dil.T("HTML yapıldı"), p => File.WriteAllText(D.Yan(p, "", ".html"), MdHtml(Oku(p).Metin, D.Govde(p)), Utf8)));
        E("metin.base64-coz", c =>
        {
            var s = Regex.Replace(Oku(c.P[0]).Metin, @"^\s*data:[^,]*,|\s", ""); byte[] b; try { b = Convert.FromBase64String(s); } catch (FormatException) { throw new Hata(Dil.T("Dosya geçerli Base64 içermiyor.")); }
            var uz = b.Length > 4 && b[0] == 0x89 && b[1] == 'P' ? ".png" : b.Length > 3 && b[0] == 0xFF && b[1] == 0xD8 ? ".jpg" : b.Length > 4 && b[0] == '%' && b[1] == 'P' ? ".pdf" : b.Length > 4 && b[0] == 'P' && b[1] == 'K' ? ".zip" : b.Take(4000).Contains((byte)0) ? ".bin" : ".txt"; var y = D.Yan(c.P[0], Dil.T(" çözülmüş"), uz); File.WriteAllBytes(y, b); U.Bitti(Dil.T("Oluşturuldu: ") + D.Ad(y));
        });
    }

    // ---------------------------------------------------------------- Arsiv (7-Zip)
    static string Yedi(params string[] a) { return Yedi((IEnumerable<string>)a, null); }
    static string Yedi(IEnumerable<string> a, string yer)
    {
        var s = Sr.Kos(Arac.Yol("7z"), a.Concat(new[] { "-y", "-bd", "-sccUTF-8" }), yer);
        if (s.Kod != 0) { var h = (s.Hata + s.Cikti); throw new Hata(h.Contains("Wrong password") || h.Contains("encrypted") ? Dil.T("Parola yanlış ya da gerekli.") : Sr.Son(s.Hata.Trim() != "" ? s.Hata : s.Cikti)); } return s.Cikti;
    }
    static string ArsivGovde(string p) { var g = Path.GetFileNameWithoutExtension(p); return g.EndsWith(".tar", StringComparison.OrdinalIgnoreCase) ? g.Substring(0, g.Length - 4) : g; }
    /// Cakisan dosyalarin ustune yazmaz (-aou yeni ad verir). tar.gz gibi cift katmanlari tek adimda acar.
    static void Cikar(string p, string hedef, string parola = null)
    {
        Directory.CreateDirectory(hedef); var u = Path.GetExtension(p).ToLowerInvariant(); bool cift = u == ".tgz" || ((u == ".gz" || u == ".xz" || u == ".bz2" || u == ".zst") && Path.GetFileNameWithoutExtension(p).EndsWith(".tar", StringComparison.OrdinalIgnoreCase));
        // -p bos olsa da verilir; yoksa 7z parola sorup bekler.
        if (!cift) { Yedi("x", p, "-o" + hedef, "-aou", "-p" + (parola ?? "")); return; }
        var t = Gecici(""); try { Yedi("x", p, "-o" + t, "-p"); Yedi("x", Directory.GetFiles(t)[0], "-o" + hedef, "-aou"); } finally { if (Directory.Exists(t)) Directory.Delete(t, true); }
    }
    static string ArsivAdi(Ctx c, string ek, string uz) { return D.Tekil(Path.Combine(c.Klasor, (c.P.Count == 1 ? D.Govde(c.P[0]) : D.Ad(c.Klasor)) + ek + uz)); }
    static void Paketle(Ctx c, string y, params string[] ek)
    {
        P.Basla(1, Dil.T("Sıkıştırılıyor")); P.Adim(D.Ad(y)); var liste = Gecici(".txt"); File.WriteAllLines(liste, c.P.Select(D.Ad), new UTF8Encoding(true));
        try { Yedi(new[] { "a" }.Concat(ek).Concat(new[] { "-scsUTF-8", y, "@" + liste }), c.Klasor); }
        catch { if (File.Exists(y)) File.Delete(y); throw; }
        finally { File.Delete(liste); }
        U.Bitti(Dil.T("Oluşturuldu: ") + D.Ad(y) + (File.Exists(y) ? " (" + D.Boyut(new FileInfo(y).Length) + ")" : ""));
    }
    static void Arsiv()
    {
        E("arsiv.cikar-buraya", c => Her(c.Dosyalar, Dil.T("Çıkarıldı"), p => Cikar(p, c.Klasor)));
        E("arsiv.cikar", c => Her(c.Dosyalar, Dil.T("Çıkarıldı"), p => Cikar(p, D.Tekil(Path.Combine(c.Klasor, ArsivGovde(p))))));
        E("arsiv.cikar-sec", c => { var k = U.KlasorSec(Dil.T("Nereye çıkarılsın?"), c.Klasor); Her(c.Dosyalar, Dil.T("Çıkarıldı"), p => Cikar(p, c.P.Count > 1 ? D.Tekil(Path.Combine(k, ArsivGovde(p))) : k)); });
        E("arsiv.cikar-parola", c => { var s = U.Parola(false); Her(c.Dosyalar, Dil.T("Çıkarıldı"), p => { var h = D.Tekil(Path.Combine(c.Klasor, ArsivGovde(p))); try { Cikar(p, h, s); } catch (Hata) { if (Directory.Exists(h)) Directory.Delete(h, true); throw; } }); });
        E("arsiv.cikar-sil", c => Her(c.Dosyalar, Dil.T("Çıkarıldı, arşiv çöpe atıldı"), p => { Cikar(p, D.Tekil(Path.Combine(c.Klasor, ArsivGovde(p)))); D.Cop(p); }));
        E("arsiv.liste", c => U.Rapor(Dil.T("Arşiv içeriği"), string.Join("\r\n", c.Dosyalar.Select(p => Yedi(new[] { "l", p, "-p" })))));
        E("arsiv.sina", c => Her(c.Dosyalar, Dil.T("Sağlam"), p => Yedi("t", p, "-p")));
        E("sikistir", c =>
        {
            if (c.Arg == "zip") Paketle(c, ArsivAdi(c, "", ".zip"), "-tzip", "-mcu=on"); else if (c.Arg == "7z") Paketle(c, ArsivAdi(c, "", ".7z"), "-t7z", "-mx=9");
            else { var t = Gecici(".tar"); var y = ArsivAdi(c, "", ".tar.gz"); try { Paketle(c, t, "-ttar"); Yedi("a", "-tgzip", y, t); } finally { File.Delete(t); } }
        });
        E("sikistir.ayri", c => Her(c.P, Dil.T("ZIP yapıldı"), p => Yedi(new[] { "a", "-tzip", "-mcu=on", D.Tekil(Path.Combine(c.Klasor, D.Govde(p) + ".zip")), "./" + D.Ad(p) }, c.Klasor)));
        E("sikistir.parola", c => { var s = U.Parola(true); Paketle(c, ArsivAdi(c, "", ".7z"), "-t7z", "-mhe=on", "-p" + s); });
        E("sikistir.parcali", c => { int n = U.SorSayi(Dil.T("Her parça kaç MB olsun?"), 100); Paketle(c, ArsivAdi(c, "", ".7z"), "-t7z", "-v" + n + "m"); });
        E("sikistir.tarihli", c => Paketle(c, ArsivAdi(c, " " + DateTime.Now.ToString("yyyy-MM-dd HH.mm"), ".zip"), "-tzip", "-mcu=on"));
    }

    // ---------------------------------------------------------------- Guvenlik
    static string Ozet(string p, string tur)
    {
        using (var h = HashAlgorithm.Create(tur)) using (var f = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1 << 20))
        {
            var b = new byte[1 << 20]; int n; while ((n = f.Read(b, 0, b.Length)) > 0) { P.Denetle(); h.TransformBlock(b, 0, n, null, 0); } h.TransformFinalBlock(b, 0, 0); return BitConverter.ToString(h.Hash).Replace("-", "").ToLowerInvariant();
        }
    }
    // Bicim: "STP1" | tuz(16) | iv(16) | AES-256-CBC | HMAC-SHA256(32)   (once sifrele, sonra imzala)
    static readonly byte[] Imza = Encoding.ASCII.GetBytes("STP1"); const int TUR = 300000;
    static void Anahtar(string parola, byte[] tuz, out byte[] aes, out byte[] mac) { using (var k = new Rfc2898DeriveBytes(parola, tuz, TUR, HashAlgorithmName.SHA256)) { aes = k.GetBytes(32); mac = k.GetBytes(32); } }
    static void Sifrele(string p, string y, string parola)
    {
        byte[] tuz = new byte[16], iv = new byte[16], ak, mk; using (var r = RandomNumberGenerator.Create()) { r.GetBytes(tuz); r.GetBytes(iv); } Anahtar(parola, tuz, out ak, out mk);
        using (var aes = new AesCryptoServiceProvider { KeySize = 256, Key = ak, IV = iv }) using (var h = new HMACSHA256(mk)) using (var o = File.Create(y))
        {
            using (var hs = new CryptoStream(new Kapanmaz(o), h, CryptoStreamMode.Write))
            {
                hs.Write(Imza, 0, 4); hs.Write(tuz, 0, 16); hs.Write(iv, 0, 16);
                using (var g = File.OpenRead(p)) using (var s = new CryptoStream(new Kapanmaz(hs), aes.CreateEncryptor(), CryptoStreamMode.Write)) Aktar(g, s, long.MaxValue);
            }
            o.Write(h.Hash, 0, 32);
        }
    }
    static void Coz(string p, string y, string parola)
    {
        using (var g = File.OpenRead(p))
        {
            var bas = new byte[36]; if (g.Length < 84 || g.Read(bas, 0, 36) != 36 || !bas.Take(4).SequenceEqual(Imza)) throw new Hata(Dil.T("Bu dosya RightMaxx ile şifrelenmemiş.")); byte[] ak, mk; Anahtar(parola, bas.Skip(4).Take(16).ToArray(), out ak, out mk); long ic = g.Length - 68;
            using (var h = new HMACSHA256(mk))
            {
                h.TransformBlock(bas, 0, 36, null, 0); var b = new byte[1 << 20]; long k = ic; while (k > 0) { P.Denetle(); int n = g.Read(b, 0, (int)Math.Min(b.Length, k)); if (n == 0) break; h.TransformBlock(b, 0, n, null, 0); k -= n; } h.TransformFinalBlock(b, 0, 0);
                var son = new byte[32]; g.Read(son, 0, 32); int fark = 0; for (int i = 0; i < 32; i++) fark |= son[i] ^ h.Hash[i]; if (fark != 0) throw new Hata(Dil.T("Parola yanlış ya da dosya bozulmuş."));
            }
            g.Position = 36; using (var aes = new AesCryptoServiceProvider { KeySize = 256, Key = ak, IV = bas.Skip(20).Take(16).ToArray() }) using (var o = File.Create(y)) using (var s = new CryptoStream(o, aes.CreateDecryptor(), CryptoStreamMode.Write)) Aktar(g, s, ic);
        }
    }
    static void Aktar(Stream g, Stream s, long n) { var b = new byte[1 << 20]; int k; while (n > 0 && (k = g.Read(b, 0, (int)Math.Min(b.Length, n))) > 0) { P.Denetle(); s.Write(b, 0, k); n -= k; } }
    /// CryptoStream'in alttaki akisi kapatmasini onler.
    class Kapanmaz : Stream
    {
        readonly Stream s; public Kapanmaz(Stream s) { this.s = s; }
        public override bool CanRead { get { return false; } } public override bool CanSeek { get { return false; } } public override bool CanWrite { get { return true; } } public override long Length { get { throw new NotSupportedException(); } } public override long Position { get { throw new NotSupportedException(); } set { throw new NotSupportedException(); } }
        public override void Flush() { s.Flush(); } public override int Read(byte[] b, int o, int n) { throw new NotSupportedException(); } public override long Seek(long o, SeekOrigin w) { throw new NotSupportedException(); } public override void SetLength(long v) { throw new NotSupportedException(); } public override void Write(byte[] b, int o, int n) { s.Write(b, o, n); }
    }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool DeleteFile(string p);

    static void Guvenlik()
    {
        E("guvenlik.ozet", c => { P.Basla(c.P.Count, c.Arg + Dil.T(" hesaplanıyor")); var l = c.Dosyalar.Select(p => { P.Adim(D.Ad(p)); return Ozet(p, c.Arg) + (c.P.Count > 1 ? "  " + D.Ad(p) : ""); }).ToList(); U.PanoYaz(Satirla(l)); U.Bitti(c.Arg + Dil.T(" kopyalandı")); });
        E("guvenlik.ozetler", c => { P.Basla(c.P.Count, Dil.T("Özetler hesaplanıyor")); U.Rapor(Dil.T("Dosya özetleri"), string.Join("\r\n", c.Dosyalar.Select(p => { P.Adim(D.Ad(p)); return D.Ad(p) + "\r\n" + string.Concat(new[] { "MD5", "SHA1", "SHA256", "SHA512" }.Select(t => "  " + t.PadRight(7) + Ozet(p, t) + "\r\n")); }))); });
        E("guvenlik.dogrula", c =>
        {
            var m = Regex.Match(U.PanoMetin(), @"\b([0-9a-fA-F]{128}|[0-9a-fA-F]{64}|[0-9a-fA-F]{40}|[0-9a-fA-F]{32})\b"); if (!m.Success) throw new Hata(Dil.T("Panoda MD5/SHA özeti yok.")); int n = m.Value.Length; var t = n == 32 ? "MD5" : n == 40 ? "SHA1" : n == 64 ? "SHA256" : "SHA512"; P.Basla(1, Dil.T("Doğrulanıyor")); P.Adim(D.Ad(c.P[0])); var o = Ozet(c.P[0], t);
            bool ayni = o == m.Value.ToLowerInvariant(); U.Rapor(ayni ? Dil.T("Eşleşiyor") : Dil.T("EŞLEŞMİYOR"), (ayni ? Dil.T("Dosya özgün: özetler aynı.") : Dil.T("DİKKAT: Dosya beklenenden farklı!")) + Dil.T("\r\n\r\nTür    : ") + t + Dil.T("\r\nDosya  : ") + o + Dil.T("\r\nPano   : ") + m.Value.ToLowerInvariant());
        });
        E("guvenlik.ozet-dosya", c => Her(c.Dosyalar, Dil.T(".sha256 oluşturuldu"), p => File.WriteAllText(D.Tekil(p + ".sha256"), Ozet(p, "SHA256") + "  " + D.Ad(p) + "\n", Utf8)));
        E("guvenlik.karsilastir", c => { var d = c.Dosyalar; bool a = new FileInfo(d[0]).Length == new FileInfo(d[1]).Length && Ozet(d[0], "SHA256") == Ozet(d[1], "SHA256"); U.Rapor(Dil.T("Karşılaştırma"), (a ? Dil.T("İki dosya birebir AYNI.") : Dil.T("Dosyalar FARKLI.")) + "\r\n\r\n" + string.Join("\r\n", d.Select(p => D.Boyut(new FileInfo(p).Length).PadRight(12) + D.Ad(p)))); });
        E("guvenlik.sifrele", c => { var s = U.Parola(true); Her(c.Dosyalar, Dil.T("Şifrelendi (özgün dosya duruyor)"), p => { var y = D.Tekil(p + ".sifreli"); try { Sifrele(p, y, s); } catch { File.Delete(y); throw; } }); });
        E("guvenlik.coz", c => { var s = U.Parola(false); Her(c.Dosyalar, Dil.T("Çözüldü"), p => { var y = D.Tekil(p.EndsWith(".sifreli") ? p.Substring(0, p.Length - 8) : p + ".cozulmus"); try { Coz(p, y, s); } catch { if (File.Exists(y)) File.Delete(y); throw; } }); });
        E("guvenlik.guvenli-sil", c =>
        {
            U.Onay(Dil.T("Bu dosyalar GERİ GETİRİLEMEZ biçimde silinecek:\n\n") + string.Join("\n", c.Dosyalar.Take(10).Select(D.Ad)) + (c.Dosyalar.Count > 10 ? Dil.T("\n... toplam ") + c.Dosyalar.Count : "") + Dil.T("\n\nNot: SSD'lerde üzerine yazma eski kopyaların silindiğini kesin garanti etmez."));
            Her(c.Dosyalar, Dil.T("Kalıcı silindi"), p =>
            {
                File.SetAttributes(p, FileAttributes.Normal); using (var r = RandomNumberGenerator.Create()) using (var f = new FileStream(p, FileMode.Open, FileAccess.Write, FileShare.None, 1 << 20, FileOptions.WriteThrough)) { long n = f.Length; var b = new byte[1 << 20]; while (n > 0) { P.Denetle(); r.GetBytes(b); int k = (int)Math.Min(b.Length, n); f.Write(b, 0, k); n -= k; } f.Flush(true); f.SetLength(0); }
                var g = Path.Combine(Path.GetDirectoryName(p), Guid.NewGuid().ToString("N")); File.Move(p, g); File.Delete(g);
            });
        });
        E("guvenlik.tara", c =>
        {
            var exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Windows Defender\\MpCmdRun.exe"); if (!File.Exists(exe)) throw new Hata(Dil.T("Windows Defender bulunamadı.")); if (U.Test) { U.Not("AC", exe); return; }
            Her(c.P, Dil.T("Tarandı, tehdit bulunmadı"), p => { var s = Sr.Kos(exe, new[] { "-Scan", "-ScanType", "3", "-File", p }, null, Oem); if (s.Kod == 2) throw new Hata(Dil.T("TEHDİT BULUNDU. Ayrıntı: Windows Güvenliği > Koruma geçmişi")); if (s.Kod != 0) throw new Hata(Dil.T("Tarama yapılamadı: ") + Sr.Son(s.Cikti + s.Hata, 2)); });
        });
        E("guvenlik.engel-kaldir", c => Her(c.Dosyalar, Dil.T("Engel kaldırıldı"), p => { if (!DeleteFile(p + ":Zone.Identifier") && Marshal.GetLastWin32Error() != 2) throw new Hata(Dil.T("Engel kaldırılamadı.")); }));
        E("guvenlik.imza", c =>
        {
            // Zincir dogrulamasi icin Windows'un kendi denetimi (Authenticode) kullanilir.
            var s = Sr.KosZorunlu("powershell.exe", new[] { "-NoProfile", "-Command", "[Console]::OutputEncoding=[Text.Encoding]::UTF8; $s=Get-AuthenticodeSignature -LiteralPath '" + c.P[0].Replace("'", "''").Replace("’", "’’").Replace("‘", "‘‘") + Dil.T("'; \"Durum   : $($s.Status)`nAçıklama: $($s.StatusMessage)`nİmzalayan: $($s.SignerCertificate.Subject)`nVeren   : $($s.SignerCertificate.Issuer)`nGeçerli : $($s.SignerCertificate.NotAfter)\"") }); U.Rapor(Dil.T("Dijital imza: ") + D.Ad(c.P[0]), s);
        });
        E("guvenlik.virustotal", c => U.Ac("https://www.virustotal.com/gui/file/" + Ozet(c.P[0], "SHA256")));
    }
}
