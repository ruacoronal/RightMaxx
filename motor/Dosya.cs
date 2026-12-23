// Kopyala, Yeni olustur, Tasi/duzenle, Yeniden adlandir, Ac, Oznitelik eylemleri.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

static partial class Eylemler
{
    static readonly CultureInfo TR = Dil.Ingilizce ? CultureInfo.CurrentCulture : new CultureInfo("tr-TR");
    static string Satirla(IEnumerable<string> l) { return string.Join("\r\n", l); }
    static string JsonMetin(string s)
    {
        var b = new StringBuilder("\"");
        foreach (var c in s)
            if (c == '"' || c == '\\') b.Append('\\').Append(c);
            else if (c == '\n') b.Append("\\n"); else if (c == '\r') b.Append("\\r"); else if (c == '\t') b.Append("\\t");
            else if (c < ' ') b.Append("\\u" + ((int)c).ToString("x4")); else b.Append(c);
        return b.Append('"').ToString();
    }
    static string HtmlKac(string s) { return System.Net.WebUtility.HtmlEncode(s); }
    static string Url(string p) { return new Uri(p).AbsoluteUri; }
    static string Mime(string p)
    {
        switch (Path.GetExtension(p).ToLowerInvariant())
        {
            case ".png": return "image/png"; case ".jpg": case ".jpeg": return "image/jpeg"; case ".gif": return "image/gif";
            case ".webp": return "image/webp"; case ".svg": return "image/svg+xml"; case ".ico": return "image/x-icon"; case ".bmp": return "image/bmp";
            case ".pdf": return "application/pdf"; case ".json": return "application/json"; case ".css": return "text/css"; case ".js": return "text/javascript";
            case ".html": case ".htm": return "text/html"; case ".txt": case ".md": return "text/plain"; case ".woff2": return "font/woff2";
            case ".mp3": return "audio/mpeg"; case ".mp4": return "video/mp4"; default: return "application/octet-stream";
        }
    }
    static string Base64(string p)
    {
        if (new FileInfo(p).Length > 50L << 20) throw new Hata(Dil.T("Dosya panoya kopyalamak için çok büyük (en çok 50 MB)."));
        return Convert.ToBase64String(File.ReadAllBytes(p));
    }
    static string Agac(string kok, int sinir = 20000)
    {
        var b = new StringBuilder(D.Ad(kok) + "\r\n"); int n = 0;
        Action<string, string> yuru = null;
        yuru = (k, on) =>
        {
            P.Denetle();
            string[] kl, ds;
            try { kl = Dogal(Directory.GetDirectories(k)).ToArray(); ds = Dogal(Directory.GetFiles(k)).ToArray(); } catch (UnauthorizedAccessException) { return; } catch (IOException) { return; }
            var h = kl.Concat(ds).ToArray();
            for (int i = 0; i < h.Length; i++)
            {
                if (++n > sinir) { if (n == sinir + 1) b.Append(on + Dil.T("... (liste kesildi)\r\n")); return; }
                bool son = i == h.Length - 1;
                b.Append(on + (son ? "└── " : "├── ") + Path.GetFileName(h[i]) + (i < kl.Length ? "\\" : "") + "\r\n");
                if (i < kl.Length && (File.GetAttributes(h[i]) & FileAttributes.ReparsePoint) == 0) yuru(h[i], on + (son ? "    " : "│   "));
            }
        };
        yuru(kok, ""); return b.ToString();
    }

    static void Kopya()
    {
        Action<string, Func<string, string>> k = (ad, f) => E("kopya." + ad, c => { U.PanoYaz(Satirla(c.Hedefler.Select(f))); U.Bitti(Dil.T("Kopyalandı")); });
        k("yol", p => p);
        k("yol-tirnak", p => "\"" + p + "\"");
        k("ad", D.Ad);
        k("ad-uzantisiz", D.Govde);
        k("yol-unix", p => p.Replace('\\', '/'));
        k("yol-wsl", p => p.Length > 1 && p[1] == ':' ? "/mnt/" + char.ToLowerInvariant(p[0]) + p.Substring(2).Replace('\\', '/') : p.Replace('\\', '/'));
        k("yol-kacis", p => p.Replace("\\", "\\\\"));
        k("yol-url", Url);
        k("markdown", p => "[" + D.Ad(p) + "](" + Url(p) + ")");
        k("html", p => "<a href=\"" + HtmlKac(Url(p)) + "\">" + HtmlKac(D.Ad(p)) + "</a>");
        k("liste", p => D.Ad(p) + "\t" + (File.Exists(p) ? D.Boyut(new FileInfo(p).Length) : Dil.T("klasör")) + "\t" + File.GetLastWriteTime(p).ToString("yyyy-MM-dd HH:mm"));
        E("kopya.klasor", c => { U.PanoYaz(c.Klasor); U.Bitti(Dil.T("Kopyalandı")); });
        E("kopya.json", c => { U.PanoYaz("[\r\n" + string.Join(",\r\n", c.P.Select(p => "  " + JsonMetin(p))) + "\r\n]"); U.Bitti(Dil.T("Kopyalandı")); });
        E("kopya.icerik", c => { U.PanoYaz(Satirla(c.Dosyalar.Select(p => Oku(p).Metin))); U.Bitti(Dil.T("İçerik kopyalandı")); });
        E("kopya.gorsel", c => { using (var b = ResimAc(c.P[0])) U.PanoYaz(b); U.Bitti(Dil.T("Görsel kopyalandı")); });
        E("kopya.base64", c => { U.PanoYaz(Base64(c.P[0])); U.Bitti(Dil.T("Base64 kopyalandı")); });
        E("kopya.datauri", c => { U.PanoYaz("data:" + Mime(c.P[0]) + ";base64," + Base64(c.P[0])); U.Bitti(Dil.T("Data URI kopyalandı")); });
        E("kopya.agac", c => { U.PanoYaz(Agac(c.Yer)); U.Bitti(Dil.T("Ağaç kopyalandı")); });
        E("kopya.klasor-adlari", c => { U.PanoYaz(Satirla(Dogal(Directory.GetFileSystemEntries(c.Yer).Select(Path.GetFileName)))); U.Bitti(Dil.T("Ad listesi kopyalandı")); });
    }

    // ---------------------------------------------------------------- Yeni
    static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);
    static string Gecerli(string ad)
    {
        ad = string.Concat(ad.Trim().Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '-' : c)).TrimEnd('.', ' ');
        if (ad.Length == 0) throw new Hata(Dil.T("Geçerli bir ad girilmedi."));
        return ad.Length > 150 ? ad.Substring(0, 150).TrimEnd() : ad;
    }
    static string Sablon(string tur)
    {
        switch (tur)
        {
            case "html": return Dil.T("<!DOCTYPE html>\n<html lang=\"tr\">\n<head>\n  <meta charset=\"UTF-8\">\n  <meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">\n  <title>Başlık</title>\n</head>\n<body>\n\n</body>\n</html>\n");
            case "json": return "{\n\n}\n";
            case "py": return "def main():\n    pass\n\n\nif __name__ == \"__main__\":\n    main()\n";
            case "bat": return "@echo off\r\nchcp 65001 >nul\r\ncd /d \"%~dp0\"\r\n\r\npause\r\n";
            case "ps1": return "$ErrorActionPreference = 'Stop'\r\n\r\n";
            case "gitignore": return "node_modules/\ndist/\nbuild/\n.venv/\n__pycache__/\n*.log\n.env\n.DS_Store\nThumbs.db\n";
            case "readme": return Dil.T("# Proje adı\n\nKısa açıklama.\n\n## Kurulum\n\n## Kullanım\n");
            case "xml": return Dil.T("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<kok>\n\n</kok>\n");
            case "svg": return "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 100 100\">\n\n</svg>\n";
            case "sh": return "#!/usr/bin/env bash\nset -euo pipefail\n\n";
            case "css": return ":root {\n\n}\n";
            case "sql": return "SELECT\n  *\nFROM tablo\nWHERE 1 = 1;\n";
            case "dockerfile": return "FROM node:lts-alpine\nWORKDIR /app\nCOPY package*.json ./\nRUN npm ci --omit=dev\nCOPY . .\nCMD [\"npm\", \"start\"]\n";
            case "compose": return "services:\n  app:\n    build: .\n    ports:\n      - \"3000:3000\"\n    env_file: .env\n";
            case "editorconfig": return "root = true\n\n[*]\ncharset = utf-8\nend_of_line = lf\ninsert_final_newline = true\nindent_style = space\nindent_size = 2\n";
            case "lisans": return "MIT License\n\nCopyright (c) " + DateTime.Now.Year + Dil.T(" <ad>\n\nPermission is hereby granted, free of charge, to any person obtaining a copy\nof this software and associated documentation files (the \"Software\"), to deal\nin the Software without restriction, including without limitation the rights\nto use, copy, modify, merge, publish, distribute, sublicense, and/or sell\ncopies of the Software, and to permit persons to whom the Software is\nfurnished to do so, subject to the following conditions:\n\nThe above copyright notice and this permission notice shall be included in all\ncopies or substantial portions of the Software.\n\nTHE SOFTWARE IS PROVIDED \"AS IS\", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR\nIMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,\nFITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE\nAUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER\nLIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,\nOUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE\nSOFTWARE.\n");
            default: return "";
        }
    }
    static void Yaz(string k, string ad, string metin) { var p = Path.Combine(k, ad); Directory.CreateDirectory(Path.GetDirectoryName(p)); File.WriteAllText(p, metin, ad.EndsWith(".ps1") ? new UTF8Encoding(true) : Utf8); }

    static void Yeni()
    {
        E("yeni.tarih-klasor", c => { var p = D.Tekil(Path.Combine(c.Yer, DateTime.Now.ToString("yyyy-MM-dd"))); Directory.CreateDirectory(p); U.Bitti(Dil.T("Oluşturuldu: ") + D.Ad(p)); });
        E("yeni.seri-klasor", c =>
        {
            var ad = U.Sor(Dil.T("Ad kalıbı (# yerine numara gelir):"), Dil.T("Klasör #")); int n = U.SorSayi(Dil.T("Kaç klasör?"), 10, 1, 1000);
            if (!ad.Contains("#")) ad += " #";
            for (int i = 1; i <= n; i++) Directory.CreateDirectory(Path.Combine(c.Yer, Gecerli(ad.Replace("#", i.ToString().PadLeft(n.ToString().Length, '0')))));
            U.Bitti(n + Dil.T(" klasör oluşturuldu"));
        });
        E("yeni.pano-klasorler", c =>
        {
            var l = U.PanoMetin().Split('\n').Select(x => x.Trim()).Where(x => x.Length > 0).Distinct().ToList();
            if (l.Count > 1000) throw new Hata(Dil.T("Panoda çok fazla satır var (") + l.Count + ").");
            U.Onay(l.Count + Dil.T(" klasör oluşturulsun mu?\n\n") + string.Join("\n", l.Take(10)) + (l.Count > 10 ? "\n..." : ""));
            foreach (var a in l) Directory.CreateDirectory(Path.Combine(c.Yer, Gecerli(a)));
            U.Bitti(l.Count + Dil.T(" klasör oluşturuldu"));
        });
        E("yeni.aylar", c =>
        {
            var y = U.SorSayi(Dil.T("Yıl:"), DateTime.Now.Year, 1900, 2200);
            for (int i = 1; i <= 12; i++) Directory.CreateDirectory(Path.Combine(c.Yer, y.ToString(), i.ToString("00") + " " + TR.DateTimeFormat.GetMonthName(i)));
            U.Bitti(y + Dil.T(" için 12 ay klasörü oluşturuldu"));
        });
        E("yeni.yol", c =>
        {
            var y = U.Sor(Dil.T("Klasör yolu (ör. proje\\src\\img):")).Split('\\', '/').Where(x => x.Trim().Length > 0 && x.Trim() != "." && x.Trim() != "..").Select(Gecerli).ToArray();
            if (y.Length == 0) throw new Hata(Dil.T("Yol girilmedi."));
            Directory.CreateDirectory(Path.Combine(c.Yer, Path.Combine(y))); U.Bitti(Dil.T("Oluşturuldu: ") + string.Join("\\", y));
        });
        E("yeni.pano-metin", c =>
        {
            var s = U.PanoMetin(); var t = s.TrimStart();
            var uz = t.StartsWith("{") || t.StartsWith("[") ? ".json" : t.StartsWith("<!DOCTYPE", StringComparison.OrdinalIgnoreCase) || t.StartsWith("<html") ? ".html" : t.StartsWith("# ") ? ".md" : ".txt";
            var p = D.Tekil(Path.Combine(c.Yer, Dil.T("Pano ") + DateTime.Now.ToString("yyyy-MM-dd HH.mm") + uz)); File.WriteAllText(p, s, Utf8); U.Bitti(Dil.T("Kaydedildi: ") + D.Ad(p));
        });
        E("yeni.pano-gorsel", c =>
        {
            var p = D.Tekil(Path.Combine(c.Yer, Dil.T("Pano ") + DateTime.Now.ToString("yyyy-MM-dd HH.mm") + ".png"));
            using (var i = U.PanoGorsel()) i.Save(p, ImageFormat.Png); U.Bitti(Dil.T("Kaydedildi: ") + D.Ad(p));
        });
        E("yeni.bos", c => { var p = D.Tekil(Path.Combine(c.Yer, Gecerli(U.Sor(Dil.T("Dosya adı (uzantısıyla):"), "yeni.txt")))); File.WriteAllText(p, ""); U.Bitti(Dil.T("Oluşturuldu: ") + D.Ad(p)); });
        E("yeni.dosya", c =>
        {
            var ozel = new Dictionary<string, string> { { "gitignore", ".gitignore" }, { "readme", "README.md" }, { "env", ".env" }, { "editorconfig", ".editorconfig" }, { "dockerfile", "Dockerfile" }, { "compose", "compose.yml" }, { "lisans", "LICENSE" } };
            var ad = ozel.ContainsKey(c.Arg) ? ozel[c.Arg] : Dil.T("yeni.") + c.Arg;
            var p = Path.Combine(c.Yer, ad);
            if (File.Exists(p) && ad[0] == '.') throw new Hata(ad + Dil.T(" zaten var."));
            p = D.Tekil(p); Yaz(c.Yer, D.Ad(p), Sablon(c.Arg)); U.Bitti(Dil.T("Oluşturuldu: ") + D.Ad(p));
        });
        Func<Ctx, string> proje = c => { var p = D.Tekil(Path.Combine(c.Yer, Gecerli(U.Sor(Dil.T("Proje adı:"), Dil.T("yeni-proje"))))); Directory.CreateDirectory(p); return p; };
        E("yeni.proje-web", c =>
        {
            var k = proje(c);
            Yaz(k, "index.html", Sablon("html").Replace("</head>", Dil.T("  <link rel=\"stylesheet\" href=\"css/stil.css\">\n</head>")).Replace("</body>", Dil.T("  <script src=\"js/uygulama.js\"></script>\n</body>")));
            Yaz(k, Dil.T("css\\stil.css"), "* { box-sizing: border-box; }\nbody { margin: 0; font-family: system-ui, sans-serif; }\n"); Yaz(k, Dil.T("js\\uygulama.js"), ""); Directory.CreateDirectory(Path.Combine(k, "img")); Yaz(k, "README.md", Sablon("readme"));
            U.Bitti(Dil.T("Web projesi hazır: ") + D.Ad(k));
        });
        E("yeni.proje-python", c =>
        {
            var k = proje(c); Yaz(k, "main.py", Sablon("py")); Yaz(k, "requirements.txt", ""); Yaz(k, "tests\\test_main.py", Dil.T("def test_ornek():\n    assert True\n")); Yaz(k, ".gitignore", Sablon("gitignore")); Yaz(k, "README.md", Sablon("readme"));
            U.Bitti(Dil.T("Python projesi hazır: ") + D.Ad(k));
        });
        E("yeni.proje-node", c =>
        {
            var k = proje(c); var ad = Slug(D.Ad(k));
            Yaz(k, "package.json", "{\n  \"name\": " + JsonMetin(ad) + ",\n  \"version\": \"1.0.0\",\n  \"private\": true,\n  \"type\": \"module\",\n  \"main\": \"src/index.js\",\n  \"scripts\": {\n    \"start\": \"node src/index.js\",\n    \"dev\": \"node --watch src/index.js\"\n  }\n}\n");
            Yaz(k, "src\\index.js", "console.log(\"Merhaba\");\n"); Yaz(k, ".gitignore", Sablon("gitignore")); Yaz(k, "README.md", Sablon("readme"));
            U.Bitti(Dil.T("Node projesi hazır: ") + D.Ad(k));
        });
    }

    // ---------------------------------------------------------------- Tasi ve duzenle
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool CreateHardLink(string yeni, string var_, IntPtr z);
    static string OzelKlasor(string ad)
    {
        var s = ad == "masaustu" ? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory) : ad == "belgeler" ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) : null;
        if (ad == "indirilenler")
            using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Shell Folders"))
                s = (k == null ? null : k.GetValue("{374DE290-123F-4565-9164-39C4925E467B}") as string) ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        return Environment.GetEnvironmentVariable("RIGHTMAXX_OZEL") ?? s;
    }
    static string TurKlasoru(string uz)
    {
        switch (uz.TrimStart('.').ToLowerInvariant())
        {
            case "jpg": case "jpeg": case "png": case "gif": case "bmp": case "webp": case "avif": case "heic": case "svg": case "tif": case "tiff": case "ico": case "psd": case "jfif": case "raw": return Dil.T("Resimler");
            case "mp4": case "mkv": case "avi": case "mov": case "wmv": case "webm": case "flv": case "m4v": return Dil.T("Videolar");
            case "mp3": case "wav": case "flac": case "m4a": case "ogg": case "opus": case "aac": case "wma": return Dil.T("Müzik");
            case "pdf": case "doc": case "docx": case "odt": case "rtf": case "txt": case "md": case "epub": return Dil.T("Belgeler");
            case "xls": case "xlsx": case "csv": case "ods": return Dil.T("Tablolar");
            case "ppt": case "pptx": case "odp": return Dil.T("Sunumlar");
            case "zip": case "rar": case "7z": case "tar": case "gz": case "iso": return Dil.T("Arşivler");
            case "exe": case "msi": case "msix": case "apk": case "appx": return Dil.T("Programlar");
            case "js": case "py": case "cs": case "html": case "css": case "json": case "xml": case "java": case "cpp": case "rs": case "go": case "php": case "sql": case "ps1": case "bat": return Dil.T("Kod");
            default: return Dil.T("Diğer");
        }
    }
    static void Ayir(Ctx c, Func<FileInfo, string> kural)
    {
        var l = new DirectoryInfo(c.Yer).GetFiles().Where(f => (f.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0).ToList();
        if (l.Count == 0) throw new Hata(Dil.T("Klasörde ayrılacak dosya yok."));
        U.Onay(l.Count + Dil.T(" dosya alt klasörlere ayrılacak:\n") + c.Yer + Dil.T("\n\nGeri alınabilir. Devam edilsin mi?"));
        Her(l.Select(f => f.FullName).ToList(), Dil.T("Ayrıldı"), p => { var k = Path.Combine(c.Yer, kural(new FileInfo(p))); D.KlasorAc(k); D.Tasi(p, Path.Combine(k, Path.GetFileName(p))); });
    }
    static void Kisayol(string hedef, string lnk)
    {
        dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic k = s.CreateShortcut(lnk); k.TargetPath = hedef; k.WorkingDirectory = Path.GetDirectoryName(hedef) ?? hedef; k.Save();
    }

    static void Duzen()
    {
        E("duzen.yeni-klasore", c =>
        {
            var k = Path.Combine(c.Klasor, Gecerli(U.Sor(Dil.T("Yeni klasörün adı:"), c.P.Count == 1 ? D.Govde(c.P[0]) : Dil.T("Yeni klasör"))));
            if (File.Exists(k) || c.P.Contains(k)) k = D.Tekil(k);
            D.KlasorAc(k); Her(c.P, Dil.T("Taşındı"), p => D.Tasi(p, Path.Combine(k, D.Ad(p))));
        });
        E("duzen.kendi-klasorune", c => Her(c.Dosyalar, Dil.T("Klasöre alındı"), p =>
        {
            var k = Path.Combine(c.Klasor, Path.GetFileNameWithoutExtension(p)); if (File.Exists(k)) k = D.Tekil(k + Dil.T(" klasörü"));
            D.KlasorAc(k); D.Tasi(p, Path.Combine(k, Path.GetFileName(p)));
        }));
        E("duzen.uste", c => { var u = Path.GetDirectoryName(c.Klasor); if (u == null) throw new Hata(Dil.T("Üst klasör yok.")); Her(c.P, Dil.T("Üst klasöre taşındı"), p => D.Tasi(p, Path.Combine(u, D.Ad(p)))); });
        E("duzen.tasi", c => { var k = c.Arg == "" ? U.KlasorSec(Dil.T("Nereye taşınsın?"), c.Klasor) : OzelKlasor(c.Arg); if (string.Equals(k.TrimEnd('\\'), c.Klasor.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) throw new Hata(Dil.T("Öğeler zaten bu klasörde.")); Her(c.P, Dil.T("Taşındı"), p => D.Tasi(p, Path.Combine(k, D.Ad(p)))); });
        E("duzen.kopyala", c => { var k = c.Arg == "" ? U.KlasorSec(Dil.T("Nereye kopyalansın?"), c.Klasor) : OzelKlasor(c.Arg); Her(c.P, Dil.T("Kopyalandı"), p => D.Kopya(p, D.Tekil(Path.Combine(k, D.Ad(p))))); });
        E("duzen.cogalt", c => Her(c.P, Dil.T("Çoğaltıldı"), p => D.Kopya(p, D.Yan(p, Dil.T(" - kopya")))));
        E("duzen.yedek", c => { var z = " " + DateTime.Now.ToString("yyyy-MM-dd HH.mm"); Her(c.P, Dil.T("Yedeklendi"), p => D.Kopya(p, D.Yan(p, z))); });
        E("duzen.kisayol", c => Her(c.P, Dil.T("Kısayol oluşturuldu"), p => Kisayol(p, D.Tekil(Path.Combine(OzelKlasor("masaustu"), D.Govde(p) + ".lnk")))));
        E("duzen.symlink", c =>
        {
            var y = D.Tekil(Path.Combine(U.KlasorSec(Dil.T("Bağ nereye konsun?"), c.Klasor), D.Ad(c.P[0])));
            // Gelistirici modu kapaliysa sembolik bag yonetici yetkisi ister.
            U.Ac("cmd.exe", "/c mklink " + (Directory.Exists(c.P[0]) ? "/D " : "") + "\"" + y + "\" \"" + c.P[0] + "\"", null, true, true); U.Bitti(Dil.T("Sembolik bağ istendi: ") + y);
        });
        E("duzen.hardlink", c =>
        {
            var y = D.Tekil(Path.Combine(U.KlasorSec(Dil.T("Bağ nereye konsun? (aynı sürücü)"), c.Klasor), D.Ad(c.P[0])));
            if (!CreateHardLink(y, c.P[0], IntPtr.Zero)) throw new Hata(Dil.T("Sabit bağ oluşturulamadı: ") + new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error()).Message); U.Bitti(Dil.T("Sabit bağ: ") + y);
        });
        E("duzen.junction", c =>
        {
            var y = D.Tekil(Path.Combine(U.KlasorSec(Dil.T("Bağ nereye konsun?"), c.Klasor), D.Ad(c.P[0])));
            Sr.KosZorunlu("cmd.exe", new[] { "/c", "mklink", "/J", y, c.P[0] }, null, Oem); U.Bitti(Dil.T("Klasör bağı: ") + y);
        });
        E("duzen.ture-gore", c => Ayir(c, f => TurKlasoru(f.Extension)));
        E("duzen.uzantiya-gore", c => Ayir(c, f => f.Extension.Length > 1 ? f.Extension.Substring(1).ToLowerInvariant() : Dil.T("uzantısız")));
        E("duzen.aya-gore", c => Ayir(c, f => f.LastWriteTime.ToString("yyyy-MM")));
        E("duzen.duzlestir", c =>
        {
            var l = D.DosyaGez(c.Yer).Where(f => !string.Equals(f.DirectoryName, c.Yer.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)).Select(f => f.FullName).ToList();
            if (l.Count == 0) throw new Hata(Dil.T("Alt klasörlerde dosya yok."));
            U.Onay(l.Count + Dil.T(" dosya alt klasörlerden buraya taşınacak:\n") + c.Yer + Dil.T("\n\nGeri alınabilir. Devam edilsin mi?"));
            Her(l, Dil.T("Toplandı"), p => D.Tasi(p, Path.Combine(c.Yer, Path.GetFileName(p))));
        });
        E("duzen.bos-klasor-sil", c =>
        {
            int n = 0;
            foreach (var k in D.Gez(c.Yer, true).OfType<DirectoryInfo>().Where(x => (x.Attributes & FileAttributes.ReparsePoint) == 0).OrderByDescending(x => x.FullName.Length).ToList())
                try { if (!k.EnumerateFileSystemInfos().Any()) { k.Delete(); n++; } } catch (IOException) { } catch (UnauthorizedAccessException) { }
            U.Bitti(n + Dil.T(" boş klasör silindi"));
        });
        E("duzen.geri-al", c => D.GeriAl());
    }

    // ---------------------------------------------------------------- Yeniden adlandir
    static string Ascii(string s)
    {
        s = s.Replace('ı', 'i').Replace('İ', 'I').Replace("ß", "ss").Replace("æ", "ae").Replace("ø", "o").Replace("Ø", "O").Replace("ł", "l").Replace("Ł", "L");
        return string.Concat(s.Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)).Normalize(NormalizationForm.FormC);
    }
    static string Slug(string s) { return Regex.Replace(Ascii(s).ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-'); }
    static void Adla(string ad, Func<Ctx, Func<string, int, string>> hazirla)
    {
        E("ad." + ad, c =>
        {
            var f = hazirla(c); var l = Dogal(c.P); int i = 0;
            Her(l, Dil.T("Yeniden adlandırıldı"), p => { var y = f(D.Govde(p), i++); if (string.IsNullOrWhiteSpace(y)) throw new Hata(Dil.T("Ad boş kalacağı için atlandı.")); D.Tasi(p, Path.Combine(Path.GetDirectoryName(p), Gecerli(y + D.Uz(p)))); });
        });
    }
    static void Adlandir()
    {
        Adla("degistir", c => { var a = U.Sor(Dil.T("Aranan:")); if (a == "") throw new Hata(Dil.T("Aranan metin boş.")); var b = U.Sor(Dil.T("Yerine:")); return (g, i) => Regex.Replace(g, Regex.Escape(a), b.Replace("$", "$$"), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant); });
        Adla("regex", c => { var r = new Regex(U.Sor(Dil.T("Regex kalıbı:"))); if (r.ToString() == "") throw new Hata(Dil.T("Kalıp boş.")); var b = U.Sor(Dil.T("Yerine ($1, $2 kullanılabilir):")); return (g, i) => r.Replace(g, b); });
        Adla("basa", c => { var a = U.Sor(Dil.T("Başa eklenecek:")); return (g, i) => a + g; });
        Adla("sona", c => { var a = U.Sor(Dil.T("Sona eklenecek:")); return (g, i) => g + a; });
        Adla("sirala", c =>
        {
            var k = U.Sor(Dil.T("Ad kalıbı (# numara, * eski ad):"), Dil.T("Dosya #")); int b = U.SorSayi(Dil.T("Başlangıç numarası:"), 1, 0); int h = (b + c.P.Count - 1).ToString().Length;
            if (!k.Contains("#")) k += " #"; return (g, i) => k.Replace("*", g).Replace("#", (b + i).ToString().PadLeft(h, '0'));
        });
        E("ad.uzanti", c => { var u = Gecerli(U.Sor(Dil.T("Yeni uzantı (yalnızca ad değişir, içerik dönüşmez):"), "txt")).TrimStart('.'); Her(c.Dosyalar, Dil.T("Uzantı değişti"), p => D.Tasi(p, Path.ChangeExtension(p, u))); });
        Adla("kucuk", c => (g, i) => g.ToLower(TR)); Adla("buyuk", c => (g, i) => g.ToUpper(TR));
        Adla("baslik", c => (g, i) => TR.TextInfo.ToTitleCase(g.ToLower(TR)));
        Adla("altcizgi", c => (g, i) => Regex.Replace(g, @"\s+", "_")); Adla("tire", c => (g, i) => Regex.Replace(g, @"\s+", "-"));
        Adla("bosluk", c => (g, i) => Regex.Replace(g, "[_-]+", " ").Trim());
        Adla("ascii", c => (g, i) => Ascii(g)); Adla("slug", c => (g, i) => Slug(g));
        Adla("temizle", c => (g, i) => Regex.Replace(g, @"(\s*\(\d+\)|\s+-\s+(kopya|copy)|\s+kopyası)+$", "", RegexOptions.IgnoreCase));
        E("ad.tarih", c => Her(c.P, Dil.T("Tarih eklendi"), p => D.Tasi(p, Path.Combine(Path.GetDirectoryName(p), File.GetLastWriteTime(p).ToString("yyyy-MM-dd") + " " + D.Ad(p)))));
        E("ad.exif", c => Her(c.Dosyalar, Dil.T("Çekim tarihine göre adlandırıldı"), p =>
        {
            DateTime z;
            using (var s = File.OpenRead(p)) using (var i = Image.FromStream(s, false, false))
            {
                var o = i.PropertyItems.FirstOrDefault(x => x.Id == 0x9003);
                if (o == null || !DateTime.TryParseExact(Encoding.ASCII.GetString(o.Value).TrimEnd('\0'), "yyyy:MM:dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out z)) throw new Hata(Dil.T("Çekim tarihi bilgisi yok."));
            }
            D.Tasi(p, Path.Combine(Path.GetDirectoryName(p), z.ToString("yyyy-MM-dd HH.mm.ss") + Path.GetExtension(p)));
        }));
        Adla("klasor-adi", c => (g, i) => D.Ad(c.Klasor) + " - " + g);
        Adla("rastgele", c => (g, i) => Guid.NewGuid().ToString("N").Substring(0, 12));
    }

    // ---------------------------------------------------------------- Ac
    static void KabukAc(Ctx c, string kabuk, bool yonetici)
    {
        try { Arac.Yol("wt"); }
        catch (Hata) { U.Ac(kabuk == "" ? "powershell.exe" : kabuk, "", c.Yer, yonetici); return; }
        U.Ac("wt.exe", "-d " + Sr.T(c.Yer.EndsWith("\\") ? c.Yer + "." : c.Yer) + (kabuk == "" ? "" : " " + kabuk), null, yonetici);
    }
    static void Ac()
    {
        E("ac.terminal", c => KabukAc(c, "", false)); E("ac.terminal-yonetici", c => KabukAc(c, "", true));
        E("ac.powershell", c => KabukAc(c, "powershell.exe", false)); E("ac.cmd", c => KabukAc(c, "cmd.exe", false));
        E("ac.gitbash", c => U.Ac(Arac.Yol("gitbash"), "", c.Yer)); E("ac.wsl", c => U.Ac("wsl.exe", "", c.Yer));
        E("ac.code", c => U.Ac(Arac.Yol("code"), string.Join(" ", c.Hedefler.Select(Sr.T))));
        E("ac.npp", c => U.Ac(Arac.Yol("npp"), string.Join(" ", c.Dosyalar.Select(Sr.T))));
        E("ac.notepad", c => { foreach (var p in c.Dosyalar.Take(10)) U.Ac("notepad.exe", Sr.T(p)); });
        E("ac.tarayici", c =>
        {
            string kom = null;
            using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\https\UserChoice"))
            {
                var id = k == null ? null : k.GetValue("ProgId") as string;
                if (id != null) using (var o = Microsoft.Win32.Registry.ClassesRoot.OpenSubKey(id + @"\shell\open\command")) if (o != null) kom = o.GetValue(null) as string;
            }
            var m = kom == null ? null : Regex.Match(kom, "^\"([^\"]+)\"|^(\\S+)");
            var exe = m != null && m.Success ? (m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value) : "msedge.exe";
            foreach (var p in c.Dosyalar.Take(20)) U.Ac(exe, Sr.T(Url(p)));
        });
        E("ac.hex", c =>
        {
            var b = new byte[65536]; int n; using (var s = File.OpenRead(c.P[0])) n = s.Read(b, 0, b.Length);
            var o = new StringBuilder();
            for (int i = 0; i < n; i += 16)
            {
                o.Append(i.ToString("X8") + "  ");
                for (int j = 0; j < 16; j++) o.Append(i + j < n ? b[i + j].ToString("X2") + (j == 7 ? "  " : " ") : (j == 7 ? "    " : "   "));
                o.Append(" "); for (int j = i; j < Math.Min(n, i + 16); j++) o.Append(b[j] >= 32 && b[j] < 127 ? (char)b[j] : '.'); o.Append("\r\n");
            }
            U.Rapor(Dil.T("Onaltılık: ") + D.Ad(c.P[0]) + (new FileInfo(c.P[0]).Length > n ? Dil.T(" (ilk 64 KB)") : ""), o.ToString());
        });
        E("ac.yeni-pencere", c => { foreach (var k in c.Hedefler.Where(Directory.Exists).Take(10)) U.Ac("explorer.exe", "/n," + Sr.T(k)); });
        E("ac.konum", c => U.Ac("explorer.exe", "/select,\"" + c.P[0] + "\""));
        E("ac.hedef", c =>
        {
            dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); string h = s.CreateShortcut(c.P[0]).TargetPath;
            if (string.IsNullOrEmpty(h) || !D.Var(h)) throw new Hata(Dil.T("Kısayolun hedefi bulunamadı: ") + h); U.Ac("explorer.exe", "/select,\"" + h + "\"");
        });
        E("ac.everything", c => U.Ac(Arac.Yol("everything"), "-path " + Sr.T(c.Yer)));
        E("ac.yonetici", c =>
        {
            var u = Path.GetExtension(c.P[0]).ToLowerInvariant();
            if (u == ".ps1") U.Ac("powershell.exe", "-NoExit -File " + Sr.T(c.P[0]), null, true);
            else if (u == ".msi") U.Ac("msiexec.exe", "/i " + Sr.T(c.P[0]), null, true);
            else if (u == ".msc") U.Ac("mmc.exe", Sr.T(c.P[0]), null, true);
            else U.Ac(c.P[0], "", c.Klasor, true);
        });
        E("ac.baska-kullanici", c => U.Sistem("runasuser " + c.P[0], () => { using (System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(c.P[0]) { UseShellExecute = true, Verb = "runasuser" })) { } }));
        E("ac.argumanla", c => U.Ac(c.P[0], U.Sor(Dil.T("Argümanlar:")), c.Klasor));
        E("calistir.betik", c =>
        {
            var p = Sr.T(c.P[0]); string k;
            switch (Path.GetExtension(c.P[0]).ToLowerInvariant())
            {
                case ".py": k = Sr.T(Arac.Yol("python")) + " " + p; break;
                case ".js": case ".mjs": k = Sr.T(Arac.Yol("node")) + " " + p; break;
                case ".sh": k = Sr.T(Path.Combine(Path.GetDirectoryName(Arac.Yol("gitbash")), "bin\\bash.exe")) + " " + p; break;
                case ".ps1": U.Ac("powershell.exe", "-NoExit -ExecutionPolicy RemoteSigned -File " + p, c.Klasor); return;
                default: k = p; break;
            }
            U.Ac("cmd.exe", "/s /k \"" + k + "\"", c.Klasor);
        });
        // menu.txt'deki kullanici komutlari
        E("calistir", c =>
        {
            var m = Regex.Match(c.Arg, "^\\s*(\"([^\"]+)\"|\\S+)\\s*(.*)$"); if (!m.Success) throw new Hata(Dil.T("Komut boş."));
            var exe = Environment.ExpandEnvironmentVariables(m.Groups[2].Success ? m.Groups[2].Value : m.Groups[1].Value);
            // Kalipta zaten tirnak varsa ikinci kez tirnaklama.
            Func<string, string, string, string> koy = (s, ad, d) => s.Replace("\"{" + ad + "}\"", d).Replace("{" + ad + "}", d);
            var arg = koy(koy(m.Groups[3].Value, "klasor", Sr.T(c.Yer)), "dosyalar", string.Join(" ", c.Hedefler.Select(Sr.T)));
            if (arg.Contains("{dosya}")) foreach (var p in c.Hedefler) U.Ac(exe, koy(arg, "dosya", Sr.T(p)), c.Yer); else U.Ac(exe, arg, c.Yer);
        });
    }

    // ---------------------------------------------------------------- Oznitelik ve izin
    static void Tarih(string p, DateTime? olusturma, DateTime? degisme)
    {
        if (Directory.Exists(p)) { if (olusturma != null) Directory.SetCreationTime(p, olusturma.Value); if (degisme != null) Directory.SetLastWriteTime(p, degisme.Value); }
        else { if (olusturma != null) File.SetCreationTime(p, olusturma.Value); if (degisme != null) File.SetLastWriteTime(p, degisme.Value); }
    }
    static void Oznitelik()
    {
        E("oznitelik.gizli", c => Her(c.P, Dil.T("Gizlilik değişti"), p => File.SetAttributes(p, File.GetAttributes(p) ^ FileAttributes.Hidden)));
        E("oznitelik.salt", c => Her(c.P, Dil.T("Salt okunur değişti"), p => File.SetAttributes(p, File.GetAttributes(p) ^ FileAttributes.ReadOnly)));
        E("oznitelik.salt-kaldir", c => Her(c.Klasorler, Dil.T("Salt okunur kaldırıldı"), p => { foreach (var f in D.Gez(p, true)) if ((f.Attributes & FileAttributes.ReadOnly) != 0) f.Attributes &= ~FileAttributes.ReadOnly; }));
        E("oznitelik.simdi", c => { var z = DateTime.Now; Her(c.P, Dil.T("Tarih güncellendi"), p => Tarih(p, null, z)); });
        E("oznitelik.tarih", c =>
        {
            DateTime z; if (!DateTime.TryParse(U.Sor(Dil.T("Yeni tarih (gg.aa.yyyy ss:dd):"), File.GetLastWriteTime(c.P[0]).ToString("dd.MM.yyyy HH:mm")), TR, DateTimeStyles.None, out z)) throw new Hata(Dil.T("Tarih anlaşılamadı."));
            Her(c.P, Dil.T("Tarih ayarlandı"), p => Tarih(p, z, z));
        });
        E("oznitelik.esitle", c => Her(c.P, Dil.T("Tarihler eşitlendi"), p => Tarih(p, File.GetLastWriteTime(p), null)));
        E("oznitelik.izin", c => U.Rapor(Dil.T("İzinler: ") + D.Ad(c.P[0]), Sr.KosZorunlu("icacls.exe", new[] { c.P[0] }, null, Oem)));
        Action<Ctx, string, Func<string, string>> yonet = (c, soru, f) =>
        {
            var win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            foreach (var p in c.P) if (Path.GetPathRoot(p) == p || D.Icinde(p, win) || p.Contains("%")) throw new Hata(Dil.T("Güvenlik için bu konumda çalışmaz: ") + p);
            U.Onay(soru + "\n\n" + string.Join("\n", c.P.Take(10)));
            U.Ac("cmd.exe", "/s /c \"" + string.Join(" & ", c.P.Select(f)) + " & pause\"", null, true);
        };
        E("oznitelik.sahiplik", c => yonet(c, Dil.T("Bu öğelerin (ve içindekilerin) sahipliği sana geçecek ve tam denetim verilecek. Devam edilsin mi?"), p =>
        {
            var t = "\"" + p + "\""; var kl = Directory.Exists(p); var ben = System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
            return "icacls " + t + " /setowner *" + ben + (kl ? " /T" : "") + " /C /Q & takeown /F " + t + (kl ? " /R /SKIPSL" : "") + " & icacls " + t + " /grant *" + ben + ":F" + (kl ? " /T" : "") + " /C /Q";
        }));
        E("oznitelik.izin-sifirla", c => yonet(c, Dil.T("Özel izinler silinip üst klasörden devralınan izinlere dönülecek. Devam edilsin mi?"), p => "icacls \"" + p + "\" /reset" + (Directory.Exists(p) ? " /T" : "") + " /C /Q"));
    }
}
