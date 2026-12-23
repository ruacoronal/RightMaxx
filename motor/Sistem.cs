// Analiz, git, gelistirici ve sistem eylemleri.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

static partial class Eylemler
{
    // ---------------------------------------------------------------- Analiz
    static string Goreli(string p, string kok) { kok = kok.TrimEnd('\\') + "\\"; return p.StartsWith(kok, StringComparison.OrdinalIgnoreCase) ? p.Substring(kok.Length) : p; }
    static void Incele(string ad, string baslik, Func<Ctx, string, string> f) { E("analiz." + ad, c => { P.Basla(1, Dil.T("İnceleniyor")); P.Adim(c.Yer); var s = f(c, c.Yer); U.Rapor(baslik + ": " + D.Ad(c.Yer), s == "" ? Dil.T("Hiçbir şey bulunamadı.") : s); }); }

    [StructLayout(LayoutKind.Sequential)] struct RM_UNIQUE { public int Pid; public System.Runtime.InteropServices.ComTypes.FILETIME T; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct RM_INFO { public RM_UNIQUE P; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Ad; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string Hizmet; public int Tur; public uint Durum, Oturum; [MarshalAs(UnmanagedType.Bool)] public bool Yeniden; }
    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)] static extern int RmStartSession(out uint h, int f, StringBuilder k);
    [DllImport("rstrtmgr.dll")] static extern int RmEndSession(uint h);
    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)] static extern int RmRegisterResources(uint h, uint n, string[] f, uint a, IntPtr p, uint s, string[] sn);
    [DllImport("rstrtmgr.dll")] static extern int RmGetList(uint h, out uint gerek, ref uint n, [In, Out] RM_INFO[] l, ref uint neden);
    static List<string> Kilitleyen(string p)
    {
        uint h; if (RmStartSession(out h, 0, new StringBuilder(64)) != 0) throw new Hata(Dil.T("Denetim başlatılamadı."));
        try
        {
            if (RmRegisterResources(h, 1, new[] { p }, 0, IntPtr.Zero, 0, null) != 0) throw new Hata(Dil.T("Dosya denetlenemedi.")); uint g, n = 0, r = 0; int s = RmGetList(h, out g, ref n, null, ref r); if (s == 0) return new List<string>(); if (s != 234) throw new Hata(Dil.T("Liste alınamadı (") + s + ").");
            n = g + 4; var l = new RM_INFO[n]; if (RmGetList(h, out g, ref n, l, ref r) != 0) throw new Hata(Dil.T("Liste alınamadı.")); return l.Take((int)n).Select(x => x.Ad + " (PID " + x.P.Pid + ")").ToList();
        }
        finally { RmEndSession(h); }
    }
    static readonly HashSet<string> KodUz = new HashSet<string>(".js .mjs .jsx .ts .tsx .py .cs .java .kt .go .rs .c .h .cpp .hpp .php .rb .lua .swift .html .css .scss .sql .ps1 .bat .sh .vue .svelte .liquid".Split(' '));
    static readonly Regex AtlaKlasor = new Regex(@"\\(node_modules|\.git|\.venv|venv|dist|build|bin|obj|target|__pycache__)\\", RegexOptions.IgnoreCase);

    static void Analiz()
    {
        E("analiz.boyut", c =>
        {
            P.Basla(1, Dil.T("Boyut hesaplanıyor")); P.Adim(c.Yer); long t = 0, n = 0; var o = new StringBuilder();
            foreach (var h in c.Hedefler) { long b = 0, k = 0; foreach (var f in D.DosyaGez(h)) { b += f.Length; k++; } t += b; n += k; o.AppendLine(D.Boyut(b).PadLeft(12) + "  " + k.ToString("N0", TR).PadLeft(9) + Dil.T(" dosya  ") + D.Ad(h)); }
            U.Rapor(Dil.T("Toplam boyut"), Dil.T("Toplam: ") + D.Boyut(t) + " (" + t.ToString("N0", TR) + Dil.T(" bayt), ") + n.ToString("N0", TR) + Dil.T(" dosya\r\n\r\n") + o);
        });
        Incele("klasorler", Dil.T("Alt klasör boyutları"), (c, k) =>
        {
            var l = new DirectoryInfo(k).GetDirectories().Select(d => { P.Simdiki = d.Name; return new { d.Name, B = (d.Attributes & FileAttributes.ReparsePoint) != 0 ? 0 : D.DosyaGez(d.FullName).Sum(f => f.Length) }; }).ToList(); l.Add(new { Name = Dil.T("(doğrudan bu klasördeki dosyalar)"), B = new DirectoryInfo(k).GetFiles().Sum(f => f.Length) });
            double t = Math.Max(1, l.Sum(x => x.B)); return string.Join("\r\n", l.OrderByDescending(x => x.B).Select(x => D.Boyut(x.B).PadLeft(12) + "  %" + (x.B / t * 100).ToString("0").PadLeft(3) + "  " + new string('█', (int)(x.B / t * 25)).PadRight(25) + "  " + x.Name));
        });
        Incele("buyukler", Dil.T("En büyük dosyalar"), (c, k) => string.Join("\r\n", D.DosyaGez(k).OrderByDescending(f => f.Length).Take(50).Select(f => D.Boyut(f.Length).PadLeft(12) + "  " + Goreli(f.FullName, k))));
        Incele("uzantilar", Dil.T("Uzantı dağılımı"), (c, k) => string.Join("\r\n", D.DosyaGez(k).GroupBy(f => f.Extension.ToLowerInvariant()).Select(g => new { g.Key, N = g.Count(), B = g.Sum(f => f.Length) }).OrderByDescending(x => x.B).Select(x => (x.Key == "" ? Dil.T("(yok)") : x.Key).PadRight(16) + x.N.ToString("N0", TR).PadLeft(9) + Dil.T(" dosya  ") + D.Boyut(x.B).PadLeft(12))));
        Incele("son", Dil.T("Son değişen dosyalar"), (c, k) => string.Join("\r\n", D.DosyaGez(k).OrderByDescending(f => f.LastWriteTime).Take(50).Select(f => f.LastWriteTime.ToString("dd.MM.yyyy HH:mm") + "  " + D.Boyut(f.Length).PadLeft(12) + "  " + Goreli(f.FullName, k))));
        Incele("yinelenen", Dil.T("Yinelenen dosyalar"), (c, k) =>
        {
            var o = new StringBuilder(); long bos = 0; int n = 0; var ad = D.DosyaGez(k).Where(f => f.Length > 0).GroupBy(f => f.Length).Where(g => g.Count() > 1).ToList(); P.Basla(ad.Count, Dil.T("Karşılaştırılıyor"));
            foreach (var g in ad.OrderByDescending(g => g.Key))
            {
                P.Adim(D.Boyut(g.Key)); var oz = new Dictionary<string, List<string>>(); foreach (var f in g) try { var h = Ozet(f.FullName, "SHA256"); if (!oz.ContainsKey(h)) oz[h] = new List<string>(); oz[h].Add(f.FullName); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                foreach (var x in oz.Values.Where(v => v.Count > 1)) { n++; bos += g.Key * (x.Count - 1); o.AppendLine(D.Boyut(g.Key) + " x " + x.Count).AppendLine(string.Join("\r\n", x.Select(p => "    " + Goreli(p, k)))).AppendLine(); }
            }
            return n == 0 ? "" : n + Dil.T(" grup, fazladan kaplanan alan: ") + D.Boyut(bos) + "\r\n\r\n" + o;
        });
        Incele("bos", Dil.T("Boş öğeler"), (c, k) => string.Join("\r\n", D.Gez(k, true).Where(f => { var d = f as DirectoryInfo; try { return d != null ? !d.EnumerateFileSystemInfos().Any() : ((FileInfo)f).Length == 0; } catch (UnauthorizedAccessException) { return false; } }).Select(f => (f is DirectoryInfo ? Dil.T("klasör  ") : Dil.T("dosya   ")) + Goreli(f.FullName, k))));
        Incele("uzun-yol", Dil.T("Uzun yollar"), (c, k) => string.Join("\r\n", D.Gez(k, true).Where(f => f.FullName.Length >= 240).Select(f => f.FullName.Length + "  " + f.FullName)));
        E("analiz.klasor-fark", c =>
        {
            P.Basla(1, Dil.T("Karşılaştırılıyor")); P.Adim(""); var k = c.Klasorler; Func<string, Dictionary<string, FileInfo>> al = r => D.DosyaGez(r).ToDictionary(f => Goreli(f.FullName, r), StringComparer.OrdinalIgnoreCase); var a = al(k[0]); var b = al(k[1]); Func<string, IEnumerable<string>, string> bol = (t, l) => { var x = l.OrderBy(y => y).ToList(); return t + " (" + x.Count + ")\r\n" + string.Concat(x.Select(y => "    " + y + "\r\n")) + "\r\n"; };
            U.Rapor(Dil.T("Klasör farkı"), bol(Dil.T("Yalnız ") + k[0], a.Keys.Where(x => !b.ContainsKey(x))) + bol(Dil.T("Yalnız ") + k[1], b.Keys.Where(x => !a.ContainsKey(x))) + bol(Dil.T("İçeriği farklı"), a.Keys.Where(x => b.ContainsKey(x) && (a[x].Length != b[x].Length || Ozet(a[x].FullName, "MD5") != Ozet(b[x].FullName, "MD5")))));
        });
        E("analiz.kilit", c => U.Rapor(Dil.T("Dosyayı kullananlar"), string.Join("\r\n", c.Dosyalar.Select(p => { var l = Kilitleyen(p); return D.Ad(p) + "\r\n" + (l.Count == 0 ? Dil.T("    Kullanan yok") : string.Join("\r\n", l.Select(x => "    " + x))) + "\r\n"; }))));
        Incele("kod", Dil.T("Kod satırları"), (c, k) =>
        {
            var g = D.DosyaGez(k).Where(f => KodUz.Contains(f.Extension.ToLowerInvariant()) && f.Length < 5 << 20 && !AtlaKlasor.IsMatch(f.FullName.Substring(k.TrimEnd('\\').Length))).GroupBy(f => f.Extension.ToLowerInvariant()).Select(x => new { x.Key, N = x.Count(), S = x.Sum(f => { try { return File.ReadLines(f.FullName).Count(l => l.Trim() != ""); } catch (IOException) { return 0; } }) }).OrderByDescending(x => x.S).ToList();
            return g.Count == 0 ? "" : string.Join("\r\n", g.Select(x => x.Key.PadRight(10) + x.N.ToString("N0", TR).PadLeft(7) + Dil.T(" dosya") + x.S.ToString("N0", TR).PadLeft(11) + Dil.T(" satır"))) + "\r\n\r\n" + Dil.T("Toplam: ") + g.Sum(x => x.S).ToString("N0", TR) + Dil.T(" dolu satır (node_modules, .git, bin gibi klasörler hariç)");
        });
        Incele("ara", Dil.T("Arama"), (c, k) =>
        {
            var a = U.Sor(Dil.T("Dosyaların içinde aranacak metin:")); if (a == "") throw new Hata(Dil.T("Aranan metin boş.")); var o = new StringBuilder(); int n = 0;
            foreach (var f in D.DosyaGez(k).Where(x => x.Length < 10 << 20 && !AtlaKlasor.IsMatch(x.FullName.Substring(k.TrimEnd('\\').Length)))) { if (n >= 2000) break; P.Simdiki = f.Name; string[] l; try { l = Satirlar(f.FullName); } catch (Hata) { continue; } catch (IOException) { continue; } catch (UnauthorizedAccessException) { continue; } for (int i = 0; i < l.Length; i++) if (l[i].IndexOf(a, StringComparison.CurrentCultureIgnoreCase) >= 0 && ++n <= 2000) { var s = l[i].Trim(); o.AppendLine(Goreli(f.FullName, k) + ":" + (i + 1) + ": " + (s.Length > 200 ? s.Substring(0, 200) + "..." : s)); } }
            return n == 0 ? "" : n + Dil.T(" eşleşme\r\n\r\n") + o;
        });
        E("analiz.liste", c =>
        {
            var k = c.Yer; P.Basla(1, Dil.T("Liste hazırlanıyor")); P.Adim(k); if (c.Arg == "agac") { var t = Agac(k, int.MaxValue); var z = D.Tekil(Path.Combine(k, Dil.T("Klasör ağacı.txt"))); File.WriteAllText(z, t, new UTF8Encoding(true)); U.Bitti(Dil.T("Oluşturuldu: ") + D.Ad(z)); return; }
            var l = D.DosyaGez(k).OrderBy(f => f.FullName).ToList(); var y = D.Tekil(Path.Combine(k, Dil.T("Dosya listesi.") + c.Arg)); string s;
            if (c.Arg == "csv") s = Dil.T("Yol;Ad;Uzantı;Bayt;Değiştirilme\r\n") + string.Concat(l.Select(f => string.Join(";", CsvHucre(Goreli(f.FullName, k)), CsvHucre(f.Name), CsvHucre(f.Extension), f.Length.ToString(), f.LastWriteTime.ToString("yyyy-MM-dd HH:mm")) + "\r\n"));
            else s = Dil.T("<!DOCTYPE html>\n<html lang=\"tr\"><head><meta charset=\"UTF-8\"><title>") + HtmlKac(D.Ad(k)) + "</title><style>body{font:14px system-ui;margin:24px}table{border-collapse:collapse}td,th{padding:4px 12px;border-bottom:1px solid #ddd;text-align:left}td:nth-child(2){text-align:right}</style></head><body><h1>" + HtmlKac(D.Ad(k)) + "</h1><p>" + l.Count + Dil.T(" dosya, ") + D.Boyut(l.Sum(f => f.Length)) + Dil.T("</p><table><tr><th>Dosya</th><th>Boyut</th><th>Değiştirilme</th></tr>\n") + string.Concat(l.Select(f => "<tr><td><a href=\"" + HtmlKac(string.Join("/", Goreli(f.FullName, k).Split('\\').Select(Uri.EscapeDataString))) + "\">" + HtmlKac(Goreli(f.FullName, k)) + "</a></td><td>" + D.Boyut(f.Length) + "</td><td>" + f.LastWriteTime.ToString("dd.MM.yyyy HH:mm") + "</td></tr>\n")) + "</table></body></html>\n";
            File.WriteAllText(y, s, new UTF8Encoding(true)); U.Bitti(Dil.T("Oluşturuldu: ") + D.Ad(y));
        });
    }

    // ---------------------------------------------------------------- Git
    static string G(Ctx c, params string[] a) { var s = Sr.Kos(Arac.Yol("git"), new[] { "-c", "core.quotepath=false", "--no-pager" }.Concat(a), c.Yer); if (s.Kod != 0) throw new Hata("git: " + Sr.Son(s.Hata.Trim() != "" ? s.Hata : s.Cikti, 6)); return (s.Cikti + (a[0] == "push" || a[0] == "pull" || a[0] == "stash" || a[0] == "checkout" ? s.Hata : "")).Trim(); }
    static void GitRapor(string ad, string baslik, string bos, params string[] a) { E("git." + ad, c => { P.Basla(1, "git " + a[0]); P.Adim(c.Yer); var s = G(c, a); U.Rapor(baslik, s == "" ? bos : s); }); }
    static void Git()
    {
        GitRapor("durum", Dil.T("Git durumu"), Dil.T("Temiz."), "status"); GitRapor("fark", Dil.T("Git farkı"), Dil.T("Kaydedilmemiş değişiklik yok."), "diff", "HEAD"); GitRapor("gecmis", Dil.T("Git geçmişi"), Dil.T("Commit yok."), "log", "-50", "--date=format:%d.%m.%Y %H:%M", "--pretty=format:%h  %ad  %an  %s%d"); GitRapor("dallar", Dil.T("Dallar"), Dil.T("Dal yok."), "branch", "-avv");
        GitRapor("cek", "git pull", Dil.T("Tamam."), "pull", "--ff-only"); GitRapor("stash", "git stash", Dil.T("Tamam."), "stash", "push", "-u"); GitRapor("stash-pop", "git stash pop", Dil.T("Tamam."), "stash", "pop");
        E("git.dosya-gecmis", c => U.Rapor(Dil.T("Geçmiş: ") + D.Ad(c.P[0]), G(c, "log", "--follow", "-100", "--date=format:%d.%m.%Y %H:%M", "--pretty=format:%h  %ad  %an  %s", "--", c.P[0]))); E("git.blame", c => U.Rapor("Blame: " + D.Ad(c.P[0]), G(c, "blame", "--date=short", "--", c.P[0])));
        E("git.gonder", c => { var d = G(c, "rev-parse", "--abbrev-ref", "HEAD"); var u = G(c, "remote").Split('\n')[0].Trim(); if (u == "") throw new Hata(Dil.T("Uzak depo tanımlı değil.")); U.Onay("'" + d + Dil.T("' dalı ") + u + Dil.T(" adresine gönderilsin mi?\n") + G(c, "remote", "get-url", u)); P.Basla(1, "git push"); P.Adim(d); var s = G(c, "push", "-u", u, d); U.Rapor("git push", s == "" ? Dil.T("Tamam.") : s); });
        E("git.kaydet", c => { var s = G(c, "status", "--short"); if (s == "") throw new Hata(Dil.T("Kaydedilecek değişiklik yok.")); var l = s.Split('\n'); var m = U.Sor(l.Length + Dil.T(" değişiklik kaydedilecek. Commit mesajı:")); if (m.Trim() == "") throw new Hata(Dil.T("Mesaj boş olamaz.")); var kok = G(c, "rev-parse", "--show-toplevel"); G(c, "-C", kok, "add", "-A"); G(c, "commit", "-m", m); U.Bitti(Dil.T("Commit yapıldı: ") + m); });
        E("git.dal", c => { var d = U.Sor(Dil.T("Yeni dalın adı:")).Trim(); if (d == "" || d.StartsWith("-")) throw new Hata(Dil.T("Geçersiz dal adı.")); G(c, "checkout", "-b", d); U.Bitti(Dil.T("Yeni dal: ") + d); });
        E("git.geri", c => { U.Onay(Dil.T("Son commit geri alınacak (dosyaların değişmez, değişiklikler hazır bekler):\n\n") + G(c, "log", "-1", "--pretty=format:%h %s")); G(c, "reset", "--soft", "HEAD~1"); U.Bitti(Dil.T("Son commit geri alındı")); });
        E("git.yoksay", c => { var kok = G(c, "rev-parse", "--show-toplevel").Replace('/', '\\'); var g = Path.Combine(kok, ".gitignore"); var s = File.Exists(g) ? Oku(g).Metin : ""; var l = c.P.Select(p => "/" + Goreli(p, kok).Replace('\\', '/') + (Directory.Exists(p) ? "/" : "")).Where(x => !s.Split('\n').Select(y => y.Trim()).Contains(x)).ToList(); File.WriteAllText(g, s + (s == "" || s.EndsWith("\n") ? "" : "\n") + string.Concat(l.Select(x => x + "\n")), Utf8); U.Bitti(Dil.T(".gitignore'a eklendi: ") + l.Count + Dil.T(" satır")); });
        E("git.uzak", c => { var u = G(c, "remote", "get-url", G(c, "remote").Split('\n')[0].Trim()); u = Regex.Replace(u, @"^(?:ssh://)?git@([^:/]+)[:/]", "https://$1/"); u = Regex.Replace(Regex.Replace(u, @"\.git$", ""), "^(https?://)[^/@]*@", "$1"); if (!Regex.IsMatch(u, "^https?://")) throw new Hata(Dil.T("Uzak depo bir web adresi değil: ") + u); U.Ac(u); });
        E("git.baslat", c => U.Bitti(G(c, "init")));
        E("git.klonla", c => { var u = U.PanoMetin().Trim().Split('\n')[0].Trim(); if (!Regex.IsMatch(u, @"^(https://|ssh://|git@)[^\s]+$")) throw new Hata(Dil.T("Panoda bir git adresi yok.")); U.Onay(Dil.T("Klonlansın mı?\n") + u); P.Basla(1, "git clone"); P.Adim(u); if (U.Test) { U.Not("AC", "git clone " + u); return; } G(c, "clone", "--", u); U.Bitti(Dil.T("Klonlandı: ") + u); });
        // ---- Gelistirici
        E("gelistir", c => U.Ac("cmd.exe", "/k " + c.Arg, c.Yer));
        E("gelistir.sunucu", c =>
        {
            int port; var t = new TcpListener(System.Net.IPAddress.Loopback, 0); t.Start(); port = ((System.Net.IPEndPoint)t.LocalEndpoint).Port; t.Stop(); bool ag = c.Arg == "ag"; if (ag) U.Onay(Dil.T("Bu klasördeki TÜM dosyalar aynı ağdaki herkes tarafından görülebilecek:\n") + c.Yer + Dil.T("\n\nAçılacak pencereyi kapatınca paylaşım biter.")); var adres = "http://" + (ag ? YerelIp() : "localhost") + ":" + port;
            U.Ac("cmd.exe", "/k title " + adres + " & python -m http.server " + port + (ag ? "" : " --bind 127.0.0.1"), c.Yer); if (!ag) { if (!U.Test) System.Threading.Thread.Sleep(1200); U.Ac(adres); } else U.PanoYaz(adres); U.Bitti(Dil.T("Yayında: ") + adres + (ag ? Dil.T(" (kopyalandı)") : ""));
        });
        Action<string, string, Func<DirectoryInfo, bool>> sup = (ad, y, sart) => E("gelistir." + ad, c =>
        {
            P.Basla(1, Dil.T("Aranıyor")); P.Adim(c.Yer); var l = new List<string>(); Action<DirectoryInfo> ara = null; ara = d => { P.Denetle(); DirectoryInfo[] a; try { a = d.GetDirectories(); } catch (UnauthorizedAccessException) { return; } catch (IOException) { return; } foreach (var x in a) if ((x.Attributes & FileAttributes.ReparsePoint) != 0 || x.Name == ".git") continue; else if (sart(x)) l.Add(x.FullName); else ara(x); }; ara(new DirectoryInfo(c.Yer));
            if (l.Count == 0) throw new Hata(Dil.T("Silinecek klasör bulunamadı.")); U.Onay(l.Count + Dil.T(" klasör (") + D.Boyut(l.Sum(x => D.DosyaGez(x).Sum(f => f.Length))) + Dil.T(") Geri Dönüşüm Kutusu'na atılacak:\n\n") + string.Join("\n", l.Take(12).Select(x => Goreli(x, c.Yer))) + (l.Count > 12 ? "\n..." : "")); Her(l, y, D.Cop);
        });
        sup("node-modules", Dil.T("Çöpe atıldı"), d => d.Name == "node_modules");
        // Yalnizca yaninda proje dosyasi olan klasorler: rastgele bir "bin" klasorunu silme.
        sup("artik", Dil.T("Çöpe atıldı"), d => { var u = d.Parent; switch (d.Name.ToLowerInvariant()) { case "bin": case "obj": return u.GetFiles("*.*proj").Any(); case "dist": case "build": case ".next": return File.Exists(Path.Combine(u.FullName, "package.json")); case "target": return File.Exists(Path.Combine(u.FullName, "Cargo.toml")); case "__pycache__": case ".pytest_cache": return true; default: return false; } });
    }

    // ---------------------------------------------------------------- Sistem
    [DllImport("shell32.dll")] static extern void SHChangeNotify(int e, uint f, IntPtr a, IntPtr b);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHEmptyRecycleBin(IntPtr h, string k, int f);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, string l, uint f, uint t, out IntPtr r);
    [DllImport("user32.dll")] static extern bool LockWorkStation();
    [DllImport("powrprof.dll")] static extern bool SetSuspendState(bool h, bool f, bool w);
    const string GELISMIS = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
    static string YerelIp() { foreach (var n in NetworkInterface.GetAllNetworkInterfaces().Where(x => x.OperationalStatus == OperationalStatus.Up && x.NetworkInterfaceType != NetworkInterfaceType.Loopback && x.GetIPProperties().GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork))) foreach (var a in n.GetIPProperties().UnicastAddresses) if (a.Address.AddressFamily == AddressFamily.InterNetwork) return a.Address.ToString(); throw new Hata(Dil.T("Ağ bağlantısı yok.")); }
    static void Yenile() { SHChangeNotify(0x8000000, 0, IntPtr.Zero, IntPtr.Zero); IntPtr r; SendMessageTimeout((IntPtr)0xffff, 0x1A, IntPtr.Zero, "ShellState", 2, 2000, out r); dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")); foreach (dynamic w in s.Windows()) try { w.Refresh(); } catch { } }
    static void Anahtarla(string ad, string deger, int a, int b, string ma, string mb) { E("sistem." + ad, c => U.Sistem(ad, () => { using (var k = Registry.CurrentUser.CreateSubKey(GELISMIS)) { int y = Convert.ToInt32(k.GetValue(deger, b)) == a ? b : a; k.SetValue(deger, y, RegistryValueKind.DWord); Yenile(); U.Bitti(y == a ? ma : mb); } })); }

    static void Sistem()
    {
        Anahtarla("gizli", "Hidden", 1, 2, Dil.T("Gizli dosyalar görünüyor"), Dil.T("Gizli dosyalar gizlendi")); Anahtarla("uzanti", "HideFileExt", 0, 1, Dil.T("Uzantılar görünüyor"), Dil.T("Uzantılar gizlendi"));
        E("sistem.simgeler", c => U.Sistem("simgeler", () => { using (var k = Registry.CurrentUser.CreateSubKey(GELISMIS)) { int y = Convert.ToInt32(k.GetValue("HideIcons", 0)) == 1 ? 0 : 1; k.SetValue("HideIcons", y, RegistryValueKind.DWord); } MasaustuSimgeleri(); }));
        E("sistem.tema", c => U.Sistem("tema", () => { using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")) { int y = Convert.ToInt32(k.GetValue("AppsUseLightTheme", 1)) == 1 ? 0 : 1; k.SetValue("AppsUseLightTheme", y, RegistryValueKind.DWord); k.SetValue("SystemUsesLightTheme", y, RegistryValueKind.DWord); IntPtr r; SendMessageTimeout((IntPtr)0xffff, 0x1A, IntPtr.Zero, "ImmersiveColorSet", 2, 2000, out r); U.Bitti(y == 1 ? Dil.T("Açık tema") : Dil.T("Koyu tema")); } }));
        E("sistem.ac", c => U.Ac(c.Arg)); E("sistem.ortam", c => U.Ac("rundll32.exe", "sysdm.cpl,EditEnvironmentVariables")); E("sistem.tanri", c => U.Ac("explorer.exe", "shell:::{ED7BA470-8E54-465E-825C-99712043E01C}"));
        E("sistem.ip", c => { var i = YerelIp(); U.PanoYaz(i); U.Bitti(Dil.T("Kopyalandı: ") + i); });
        E("sistem.ag", c => U.Rapor(Dil.T("Ağ özeti"), string.Join("\r\n", NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback).Select(n => { var o = n.GetIPProperties(); return n.Name + " (" + n.Description + ")\r\n  IP        : " + string.Join(", ", o.UnicastAddresses.Select(a => a.Address)) + Dil.T("\r\n  Ağ geçidi : ") + string.Join(", ", o.GatewayAddresses.Select(a => a.Address)) + "\r\n  DNS       : " + string.Join(", ", o.DnsAddresses) + "\r\n  MAC       : " + BitConverter.ToString(n.GetPhysicalAddress().GetAddressBytes()) + Dil.T("\r\n  Hız       : ") + n.Speed / 1000000 + " Mbps\r\n"; }))));
        E("sistem.dns", c => U.Sistem("dns", () => { Sr.KosZorunlu("ipconfig.exe", new[] { "/flushdns" }, null, Oem); U.Bitti(Dil.T("DNS önbelleği temizlendi")); }));
        E("sistem.wifi", c => U.Rapor(Dil.T("Kayıtlı Wi-Fi ağları"), Sr.KosZorunlu("netsh.exe", new[] { "wlan", "show", "profiles" }, null, Oem)));
        E("sistem.cop", c => { U.Onay(Dil.T("Geri Dönüşüm Kutusu kalıcı olarak boşaltılsın mı? Bu geri alınamaz.")); U.Sistem("cop", () => { int r = SHEmptyRecycleBin(IntPtr.Zero, null, 7); if (r != 0 && r != unchecked((int)0x8000FFFF)) throw new Hata(Dil.T("Boşaltılamadı.")); U.Bitti(Dil.T("Geri Dönüşüm Kutusu boşaltıldı")); }); });
        E("sistem.temp", c =>
        {
            P.Basla(1, Dil.T("Geçici dosyalar taranıyor")); P.Adim(Path.GetTempPath()); var s = DateTime.Now.AddDays(-7); var l = D.DosyaGez(Path.GetTempPath()).Where(f => f.LastWriteTime < s && f.CreationTime < s).ToList(); if (l.Count == 0) throw new Hata(Dil.T("7 günden eski geçici dosya yok.")); U.Onay(l.Count + Dil.T(" eski geçici dosya (") + D.Boyut(l.Sum(f => f.Length)) + Dil.T(") kalıcı olarak silinsin mi?\n") + Path.GetTempPath());
            U.Sistem("temp", () => { long b = 0; int n = 0; foreach (var f in l) try { long u = f.Length; f.Delete(); b += u; n++; } catch (IOException) { } catch (UnauthorizedAccessException) { } U.Bitti(n + Dil.T(" dosya silindi, ") + D.Boyut(b) + Dil.T(" boşaldı")); });
        });
        E("sistem.disk", c => U.Rapor(Dil.T("Disk doluluğu"), string.Join("\r\n", DriveInfo.GetDrives().Where(d => d.IsReady).Select(d => { double o = 1 - (double)d.TotalFreeSpace / d.TotalSize; return d.Name + "  " + new string('█', (int)(o * 30)).PadRight(30, '░') + "  %" + (o * 100).ToString("0") + Dil.T("  boş ") + D.Boyut(d.TotalFreeSpace) + " / " + D.Boyut(d.TotalSize) + "  " + d.VolumeLabel; }))));
        E("sistem.ozet", c =>
        {
            Func<string, string, string> w = (sinif, alan) => { using (var a = new System.Management.ManagementObjectSearcher("SELECT " + alan + " FROM " + sinif)) return string.Join(", ", a.Get().Cast<System.Management.ManagementObject>().Select(x => Convert.ToString(x[alan]).Trim())); };
            U.Rapor(Dil.T("Bilgisayar özeti"), Dil.T("Bilgisayar : ") + Environment.MachineName + "\r\nWindows    : " + w("Win32_OperatingSystem", "Caption") + " " + w("Win32_OperatingSystem", "Version") + Dil.T("\r\nİşlemci    : ") + w("Win32_Processor", "Name") + Dil.T("\r\nBellek     : ") + D.Boyut(long.Parse(w("Win32_ComputerSystem", "TotalPhysicalMemory"))) + Dil.T("\r\nEkran kartı: ") + w("Win32_VideoController", "Name") + Dil.T("\r\nAnakart    : ") + w("Win32_BaseBoard", "Product") + Dil.T("\r\nAçık süre  : ") + TimeSpan.FromMilliseconds(System.Diagnostics.Stopwatch.GetTimestamp() * 1000.0 / System.Diagnostics.Stopwatch.Frequency).ToString(Dil.Ingilizce ? @"d\ \d\a\y\s\ hh\:mm" : @"d\ \g\ü\n\ hh\:mm"));
        });
        E("sistem.explorer", c => { U.Onay(Dil.T("Explorer yeniden başlatılsın mı? Açık klasör pencereleri kapanır.")); U.Sistem("explorer", () => { foreach (var p in System.Diagnostics.Process.GetProcessesByName("explorer")) try { p.Kill(); } catch { } System.Threading.Thread.Sleep(1500); if (System.Diagnostics.Process.GetProcessesByName("explorer").Length == 0) U.Ac("explorer.exe"); }); });
        E("sistem.guc", c =>
        {
            switch (c.Arg)
            {
                case "kilit": U.Sistem("kilit", () => LockWorkStation()); break;
                case "ekran": U.Sistem("ekran", () => { System.Threading.Thread.Sleep(600); IntPtr r; SendMessageTimeout((IntPtr)0xffff, 0x112, (IntPtr)0xF170, null, 2, 1000, out r); }); break;
                case "uyku": U.Sistem("uyku", () => SetSuspendState(false, false, false)); break;
                case "sureli": { int dk = U.SorSayi(Dil.T("Kaç dakika sonra kapansın?"), 60, 1, 1440); U.Ac("shutdown.exe", "/s /t " + dk * 60, null, false, true); U.Bitti(Dil.T("Bilgisayar ") + dk + Dil.T(" dakika sonra kapanacak")); break; }
                case "iptal": U.Ac("shutdown.exe", "/a", null, false, true); U.Bitti(Dil.T("Kapatma iptal edildi")); break;
                case "bios": U.Onay(Dil.T("Bilgisayar yeniden başlayıp BIOS/UEFI ayarları açılsın mı? Kaydedilmemiş işlerini kaydet.")); U.Ac("shutdown.exe", "/r /fw /t 0", null, true, true); break;
                case "gelismis": U.Onay(Dil.T("Bilgisayar yeniden başlayıp gelişmiş başlangıç seçenekleri açılsın mı? Kaydedilmemiş işlerini kaydet.")); U.Ac("shutdown.exe", "/r /o /t 0", null, false, true); break;
                case "yeniden": U.Onay(Dil.T("Bilgisayar yeniden başlatılsın mı? Kaydedilmemiş işlerini kaydet.")); U.Ac("shutdown.exe", "/r /t 0", null, false, true); break;
                case "kapat": U.Onay(Dil.T("Bilgisayar kapatılsın mı? Kaydedilmemiş işlerini kaydet.")); U.Ac("shutdown.exe", "/s /t 0", null, false, true); break;
                default: throw new Hata(Dil.T("Bilinmeyen güç eylemi."));
            }
        });
        E("sistem.dil", c =>
        {
            Directory.CreateDirectory(App.Veri);
            if (c.Arg == "tr" || c.Arg == "en") File.WriteAllText(Dil.Dosya, c.Arg); else if (File.Exists(Dil.Dosya)) File.Delete(Dil.Dosya);
            Dil.Yukle(); U.Bitti(Dil.T("Dil: Türkçe"));
        });
        E("sistem.menu", c => U.Ac("notepad.exe", Sr.T(Path.Combine(App.Taban, "menu.txt"))));
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr u, IntPtr a, string s, string b);
    /// 0x7402: Explorer'in "Masaustu simgelerini goster" komutu; yeniden baslatmadan uygular.
    static void MasaustuSimgeleri()
    {
        var h = FindWindowEx(FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Progman", null), IntPtr.Zero, "SHELLDLL_DefView", null); IntPtr w = IntPtr.Zero;
        while (h == IntPtr.Zero && (w = FindWindowEx(IntPtr.Zero, w, "WorkerW", null)) != IntPtr.Zero) h = FindWindowEx(w, IntPtr.Zero, "SHELLDLL_DefView", null);
        IntPtr r; if (h == IntPtr.Zero) throw new Hata(Dil.T("Masaüstü bulunamadı.")); SendMessageTimeout(h, 0x111, (IntPtr)0x7402, null, 2, 2000, out r); U.Bitti(Dil.T("Masaüstü simgeleri değişti"));
    }
}
