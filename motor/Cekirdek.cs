// RightMaxx motoru - cekirdek: giris noktasi, arayuz, surec calistirma, dosya yardimcilari.
// Windows ile gelen csc.exe (C# 5) ile derlenir.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.VisualBasic.FileIO;

[assembly: AssemblyTitle("RightMaxx")]
[assembly: AssemblyVersion("1.0.0.0")]

class IptalEx : Exception { }
class Hata : Exception { public Hata(string m) : base(m) { } }

class Ctx
{
    public string Eylem, Arg, Klasor;
    public bool Arka;
    public List<string> P = new List<string>();
    public List<string> Dosyalar { get { return P.Where(File.Exists).ToList(); } }
    public List<string> Klasorler { get { return P.Where(Directory.Exists).ToList(); } }
    /// "Burada" anlami: arka planda bulunulan klasor, tek klasor seciliyse o klasor, yoksa ust klasor.
    public string Yer { get { return !Arka && P.Count == 1 && Directory.Exists(P[0]) ? P[0] : Klasor; } }
    /// Arka plan tiklamasinda klasorun kendisi secim sayilir.
    public List<string> Hedefler { get { return Arka || P.Count == 0 ? new List<string> { Klasor } : P; } }
}

static class App
{
    public static readonly string Taban = AppDomain.CurrentDomain.BaseDirectory;
    public static string Veri { get { return Environment.GetEnvironmentVariable("RIGHTMAXX_VERI") ?? Path.Combine(Taban, "veri"); } }

    [STAThread]
    static int Main(string[] a)
    {
        if (a.Length == 1 && a[0] == "--araclar") { Arac.Yaz(); return 0; }
        if (a.Length == 1 && a[0] == "--eylemler") { foreach (var k in Eylemler.Hepsi.Keys) Console.Out.WriteLine(k); Console.Out.Flush(); return 0; }
        if (a.Length != 1 || !a[0].StartsWith("@")) return 2;
        Ctx c;
        try
        {
            var liste = a[0].Substring(1);
            var s = File.ReadAllLines(liste, Encoding.UTF8);
            if (Path.GetFileName(liste).StartsWith("rightmaxx-")) File.Delete(liste);
            c = new Ctx { Eylem = s[0], Arka = s[1] == "arka", Klasor = s[2] };
            c.P.AddRange(s.Skip(3).Where(x => x.Length > 0));
        }
        catch (Exception e) { U.Hatalar.Add(e.Message); U.Bitir("RightMaxx"); return 1; }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var t = new Thread(() =>
        {
            try { Eylemler.Calistir(c); }
            catch (IptalEx) { U.Bitti(Dil.T("İptal edildi")); }
            catch (Exception e) { U.Hatalar.Add(e is Hata ? e.Message : e.GetType().Name + ": " + e.Message); }
        });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        if (U.Test) t.Join();
        else if (!t.Join(400)) Application.Run(new Bekleyen(t));
        U.Bitir("RightMaxx");
        return U.Hatalar.Count > 0 ? 1 : 0;
    }
}

/// Uzun islerde ilerleme penceresini gerektiginde gosteren uygulama baglami.
class Bekleyen : ApplicationContext
{
    readonly Thread is_;
    readonly System.Windows.Forms.Timer z = new System.Windows.Forms.Timer { Interval = 120 };
    Form f; Label l; ProgressBar b; int gecen;
    public Bekleyen(Thread t) { is_ = t; z.Tick += Tik; z.Start(); }
    void Tik(object s, EventArgs e)
    {
        if (!is_.IsAlive) { z.Stop(); if (f != null) f.Dispose(); ExitThread(); return; }
        bool goster = P.Toplam > 0 && !U.PencereAcik;
        gecen = goster ? gecen + 1 : gecen;
        if (f == null && goster && gecen > 4) Kur();
        if (f == null) return;
        f.Visible = goster;
        l.Text = P.Baslik + (P.Toplam > 1 ? "  (" + Math.Min(P.Sira, P.Toplam) + "/" + P.Toplam + ")" : "") + "\n" + P.Simdiki;
        if (P.Toplam > 1) { b.Style = ProgressBarStyle.Continuous; b.Value = Math.Max(0, Math.Min(100, (P.Sira - 1) * 100 / P.Toplam)); }
        else b.Style = ProgressBarStyle.Marquee;
    }
    void Kur()
    {
        f = Pencere.Yeni("RightMaxx", 440, 135);
        l = new Label { Left = 16, Top = 12, Width = 408, Height = 40, AutoEllipsis = true };
        b = new ProgressBar { Left = 16, Top = 58, Width = 408, Height = 14 };
        var i = new Button { Text = Dil.T("İptal"), Left = 334, Top = 88, Width = 90, Height = 30 };
        i.Click += delegate { P.Iptal(); i.Enabled = false; };
        f.Controls.AddRange(new Control[] { l, b, i }); Pencere.Olcekle(f);
        f.FormClosing += delegate(object s, FormClosingEventArgs e) { if (is_.IsAlive) { e.Cancel = true; P.Iptal(); } };
    }
}

/// Ilerleme durumu ve iptal.
static class P
{
    public static volatile int Toplam, Sira;
    public static volatile string Baslik = "", Simdiki = "";
    static volatile bool iptal;
    static readonly object kilit = new object();
    static Process cocuk;
    public static void Basla(int n, string b) { Baslik = b; Toplam = Math.Max(1, n); Sira = 0; }
    public static void Adim(string s) { Denetle(); Sira++; Simdiki = s; }
    public static void Denetle() { if (iptal) throw new IptalEx(); }
    public static void Iptal() { iptal = true; lock (kilit) { try { if (cocuk != null) cocuk.Kill(); } catch { } } }
    public static void Cocuk(Process p) { lock (kilit) cocuk = p; }
}

static class Pencere
{
    static Font yazi = new Font("Segoe UI", 9f);
    /// Olculer %100'e gore yazildi; denetimler eklendikten sonra pencereyi ve icindekileri ekran olcegine uyarlar.
    public static void Olcekle(Form f) { using (var g = Graphics.FromHwnd(IntPtr.Zero)) f.Scale(new SizeF(g.DpiX / 96f, g.DpiY / 96f)); }
    public static Form Yeni(string baslik, int g, int y)
    {
        return new Form
        {
            Text = baslik, Font = yazi, ClientSize = new Size(g, y), StartPosition = FormStartPosition.CenterScreen,
            FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, TopMost = true, BackColor = Color.White,
            AutoScaleMode = AutoScaleMode.None
        };
    }
}

/// Kullaniciyla temas eden her sey buradan gecer. RIGHTMAXX_TEST ayarliyken hicbir pencere acilmaz,
/// pano/kayit defteri/program baslatma gercekten yapilmaz; yalnizca gunluge yazilir.
static class U
{
    static readonly string gunluk = Environment.GetEnvironmentVariable("RIGHTMAXX_TEST");
    static readonly Queue<string> girdi = new Queue<string>((Environment.GetEnvironmentVariable("RIGHTMAXX_GIRDI") ?? "").Split('|'));
    public static bool Test { get { return !string.IsNullOrEmpty(gunluk); } }
    public static volatile bool PencereAcik;
    public static readonly List<string> Hatalar = new List<string>();
    static readonly List<string> mesajlar = new List<string>();

    public static void Not(string tur, string s) { if (Test) File.AppendAllText(gunluk, tur + "\t" + s.Replace("\r\n", "\n") + "\n", new UTF8Encoding(false)); }
    public static void Bitti(string s) { mesajlar.Add(s); }

    public static void Bitir(string baslik)
    {
        if (Hatalar.Count > 0)
        {
            var h = (mesajlar.Count > 0 ? string.Join("\r\n", mesajlar) + "\r\n\r\n" : "") + string.Join("\r\n", Hatalar);
            if (Test) { Not("HATA", h); return; }
            Kutu(h.Length > 1500 ? h.Substring(0, 1500) + "..." : h, baslik, MessageBoxButtons.OK, MessageBoxDefaultButton.Button1);
            return;
        }
        if (mesajlar.Count == 0) return;
        var m = string.Join("\n", mesajlar);
        if (Test) { Not("BITTI", m); return; }
        using (var n = new NotifyIcon { Icon = SystemIcons.Information, Visible = true, Text = baslik })
        {
            n.ShowBalloonTip(4000, baslik, m.Length > 240 ? m.Substring(0, 240) + "..." : m, ToolTipIcon.None);
            var son = DateTime.UtcNow.AddSeconds(5);
            while (DateTime.UtcNow < son) { Application.DoEvents(); Thread.Sleep(50); }
        }
    }

    /// Explorer'in arkasinda kalmasin diye en ustte duran gorunmez bir sahip pencereyle acar.
    static DialogResult Kutu(string m, string baslik, MessageBoxButtons d, MessageBoxDefaultButton v)
    {
        using (var sahip = new Form { TopMost = true, ShowInTaskbar = false, StartPosition = FormStartPosition.CenterScreen, Size = Size.Empty })
        { var h = sahip.Handle; return MessageBox.Show(sahip, m, baslik, d, MessageBoxIcon.Warning, v); }
    }

    static T Pencereli<T>(Func<T> f) { PencereAcik = true; try { return f(); } finally { PencereAcik = false; } }

    /// Kullanicidan metin ister; iptal edilirse islem durur.
    public static string Sor(string etiket, string varsayilan = "", bool gizli = false)
    {
        if (Test)
        {
            var g = girdi.Count > 0 ? girdi.Dequeue() : "";
            Not("SOR", etiket); return g.Length > 0 ? g : varsayilan;
        }
        return Pencereli(() =>
        {
            using (var f = Pencere.Yeni("RightMaxx", 420, 130))
            {
                var l = new Label { Text = etiket, Left = 16, Top = 14, Width = 388, Height = 34 };
                var t = new TextBox { Text = varsayilan, Left = 16, Top = 50, Width = 388, UseSystemPasswordChar = gizli };
                var o = new Button { Text = Dil.T("Tamam"), Left = 218, Top = 86, Width = 90, Height = 30, DialogResult = DialogResult.OK };
                var i = new Button { Text = Dil.T("İptal"), Left = 314, Top = 86, Width = 90, Height = 30, DialogResult = DialogResult.Cancel };
                f.Controls.AddRange(new Control[] { t, l, o, i }); Pencere.Olcekle(f);
                f.AcceptButton = o; f.CancelButton = i;
                f.Shown += delegate { f.Activate(); t.SelectAll(); t.Focus(); };
                if (f.ShowDialog() != DialogResult.OK) throw new IptalEx();
                return t.Text;
            }
        });
    }
    public static int SorSayi(string etiket, int varsayilan, int en_az = 1, int en_cok = 1000000)
    {
        int n;
        if (!int.TryParse(Sor(etiket, varsayilan.ToString()).Trim(), out n) || n < en_az || n > en_cok) throw new Hata(Dil.T("Geçerli bir sayı girilmedi (") + en_az + " - " + en_cok + ").");
        return n;
    }
    public static string Parola(bool yeni)
    {
        var a = Sor(Dil.T("Parola:"), "", true);
        if (a.Length == 0) throw new Hata(Dil.T("Parola boş olamaz."));
        if (yeni && Sor(Dil.T("Parola (tekrar). Unutursan dosya kurtarılamaz:"), a == "" ? "" : (Test ? a : ""), true) != a) throw new Hata(Dil.T("Parolalar aynı değil."));
        return a;
    }
    public static void Onay(string soru)
    {
        if (Test) { Not("ONAY", soru); return; }
        var r = Pencereli(() => Kutu(soru, "RightMaxx", MessageBoxButtons.YesNo, MessageBoxDefaultButton.Button2));
        if (r != DialogResult.Yes) throw new IptalEx();
    }
    public static string KlasorSec(string aciklama, string bas)
    {
        if (Test) { Not("SOR", aciklama); return girdi.Dequeue(); }
        return Pencereli(() =>
        {
            using (var sahip = new Form { TopMost = true, ShowInTaskbar = false })
            using (var d = new FolderBrowserDialog { Description = aciklama, SelectedPath = bas })
            {
                if (d.ShowDialog(sahip) != DialogResult.OK) throw new IptalEx();
                return d.SelectedPath;
            }
        });
    }
    public static string DosyaSec(string aciklama, string filtre, string bas)
    {
        if (Test) { Not("SOR", aciklama); return girdi.Dequeue(); }
        return Pencereli(() =>
        {
            using (var sahip = new Form { TopMost = true, ShowInTaskbar = false })
            using (var d = new OpenFileDialog { Title = aciklama, Filter = filtre + Dil.T("|Tüm dosyalar|*.*"), InitialDirectory = bas })
            {
                if (d.ShowDialog(sahip) != DialogResult.OK) throw new IptalEx();
                return d.FileName;
            }
        });
    }
    public static void Rapor(string baslik, string metin)
    {
        if (Test) { Not("RAPOR", baslik + "\n" + metin); return; }
        metin = metin.Replace("\r\n", "\n").Replace("\n", "\r\n");
        Pencereli(() =>
        {
            using (var f = Pencere.Yeni(baslik, 820, 560))
            {
                f.FormBorderStyle = FormBorderStyle.Sizable; f.MaximizeBox = true; f.TopMost = false;
                var t = new TextBox { Multiline = true, ReadOnly = true, WordWrap = false, ScrollBars = ScrollBars.Both, Dock = DockStyle.Fill, MaxLength = 0, Font = new Font("Consolas", 10f), BackColor = Color.White, BorderStyle = BorderStyle.None, Text = metin };
                var alt = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(6) };
                var k = new Button { Text = Dil.T("Kapat"), Width = 90, Height = 30, DialogResult = DialogResult.Cancel };
                var kop = new Button { Text = Dil.T("Kopyala"), Width = 90, Height = 30 };
                var kay = new Button { Text = Dil.T("Kaydet..."), Width = 90, Height = 30 };
                kop.Click += delegate { if (metin.Length > 0) Clipboard.SetText(metin); kop.Text = Dil.T("Kopyalandı"); };
                kay.Click += delegate
                {
                    using (var s = new SaveFileDialog { Filter = Dil.T("Metin|*.txt"), FileName = "rapor.txt" })
                        if (s.ShowDialog(f) == DialogResult.OK) File.WriteAllText(s.FileName, metin, new UTF8Encoding(true));
                };
                alt.Controls.AddRange(new Control[] { k, kop, kay });
                f.Controls.Add(t); f.Controls.Add(alt); f.CancelButton = k; Pencere.Olcekle(f);
                f.Shown += delegate { t.Select(0, 0); f.Activate(); k.Focus(); };
                f.ShowDialog();
            }
            return 0;
        });
    }

    public static void PanoYaz(string s)
    {
        if (string.IsNullOrEmpty(s)) throw new Hata(Dil.T("Kopyalanacak bir şey yok."));
        if (Test) { Not("PANO", s); return; }
        Clipboard.SetDataObject(s, true, 10, 100);
    }
    /// Parola gibi gizli metin: pano gecmisine ve bulut panosuna girmez.
    public static void PanoGizli(string s)
    {
        if (Test) { Not("PANO", s); return; }
        var d = new DataObject(); d.SetText(s);
        foreach (var ad in new[] { "ExcludeClipboardContentFromMonitorProcessing", "CanIncludeInClipboardHistory", "CanUploadToCloudClipboard" }) d.SetData(ad, new MemoryStream(new byte[4]));
        Clipboard.SetDataObject(d, true, 10, 100);
    }
    public static void PanoYaz(Image i)
    {
        if (Test) { Not("PANO", "[gorsel " + i.Width + "x" + i.Height + "]"); return; }
        Clipboard.SetDataObject(new DataObject(DataFormats.Bitmap, i), true, 10, 100);
    }
    public static string PanoMetin()
    {
        var s = Test ? (Environment.GetEnvironmentVariable("RIGHTMAXX_PANO") ?? "") : Clipboard.GetText();
        if (s.Trim().Length == 0) throw new Hata(Dil.T("Panoda metin yok."));
        return s;
    }
    public static Image PanoGorsel()
    {
        if (Test) return new Bitmap(8, 8);
        var i = Clipboard.GetImage();
        if (i == null) throw new Hata(Dil.T("Panoda görsel yok."));
        return i;
    }

    /// Program/adres acar.
    public static void Ac(string dosya, string arg = "", string yer = null, bool yonetici = false, bool gizli = false)
    {
        if (Test) { Not("AC", dosya + " " + arg + (yer == null ? "" : " @" + yer) + (yonetici ? " [yonetici]" : "")); return; }
        var b = new ProcessStartInfo(dosya, arg) { UseShellExecute = true };
        if (yer != null) b.WorkingDirectory = yer;
        if (yonetici) b.Verb = "runas";
        if (gizli) b.WindowStyle = ProcessWindowStyle.Hidden;
        try { using (Process.Start(b)) { } }
        catch (System.ComponentModel.Win32Exception e) { if (e.NativeErrorCode == 1223) throw new IptalEx(); throw; }
    }
    /// Sistem durumunu degistiren isler testte calismaz, yalnizca kaydedilir.
    public static void Sistem(string ad, Action f) { if (Test) Not("SISTEM", ad); else f(); }
}

/// Kurulu yardimci programlar (araclar.txt: ad=yol).
static class Arac
{
    static readonly string dosya = Path.Combine(App.Taban, "araclar.txt");
    static Dictionary<string, string> harita;
    static string Ara(params string[] adaylar)
    {
        var pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        var yerel = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var yollar = ((Environment.GetEnvironmentVariable("PATH") ?? "") + ";" + (Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.User) ?? "") + ";" + (Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.Machine) ?? "")).Split(';');
        foreach (var a in adaylar)
        {
            if (a.Contains("\\"))
                foreach (var k in new[] { pf, pf86, Path.Combine(yerel, "Programs"), yerel })
                {
                    var y = Path.Combine(k, a);
                    if (File.Exists(y)) return y;
                }
            else
                foreach (var k in yollar)
                    try { var y = Path.Combine(Environment.ExpandEnvironmentVariables(k.Trim().Trim('"')), a); if (k.Trim().Length > 0 && File.Exists(y)) return y; } catch (ArgumentException) { }
        }
        return null;
    }
    static Dictionary<string, string> Bul()
    {
        var d = new Dictionary<string, string>();
        Action<string, string> ekle = (ad, y) => { if (y != null) d[ad] = y; };
        ekle("ffmpeg", Ara("ffmpeg.exe")); ekle("ffprobe", Ara("ffprobe.exe"));
        ekle("7z", Ara("7-Zip\\7z.exe", "7z.exe"));
        ekle("git", Ara("Git\\cmd\\git.exe", "git.exe")); ekle("gitbash", Ara("Git\\git-bash.exe"));
        ekle("code", Ara("Microsoft VS Code\\Code.exe")); ekle("npp", Ara("Notepad++\\notepad++.exe"));
        ekle("everything", Ara("Everything\\Everything.exe")); ekle("python", Ara("python.exe"));
        ekle("node", Ara("node.exe")); ekle("docker", Ara("docker.exe", "Docker\\Docker\\resources\\bin\\docker.exe"));
        ekle("wt", Ara("wt.exe", "Microsoft\\WindowsApps\\wt.exe"));
        ekle("gs", Ara("gswin64c.exe", "gswin32c.exe"));
        ekle("word", Ara("Microsoft Office\\root\\Office16\\WINWORD.EXE")); ekle("excel", Ara("Microsoft Office\\root\\Office16\\EXCEL.EXE")); ekle("powerpoint", Ara("Microsoft Office\\root\\Office16\\POWERPNT.EXE"));
        ekle("githubdesktop", Ara("GitHubDesktop\\GitHubDesktop.exe")); ekle("cargo", Ara("cargo.exe")); ekle("dotnet", Ara("dotnet.exe")); ekle("winget", Ara("winget.exe", "Microsoft\\WindowsApps\\winget.exe"));
        var nv = Path.Combine(Environment.SystemDirectory, "nvEncodeAPI64.dll"); if (File.Exists(nv)) d["nvenc"] = nv;
        // wsl.exe her Windows'ta bulunur; dagitim yoksa menude gostermenin anlami yok.
        using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Lxss"))
            if (k != null && k.GetSubKeyNames().Length > 0) d["wsl"] = "wsl.exe";
        return d;
    }
    public static void Yaz() { File.WriteAllLines(dosya, Bul().Select(x => x.Key + "=" + x.Value), new UTF8Encoding(false)); }
    public static string Yol(string ad)
    {
        if (harita == null)
            harita = File.Exists(dosya) ? File.ReadAllLines(dosya).Where(s => s.Contains("=")).ToDictionary(s => s.Split('=')[0].Trim(), s => s.Substring(s.IndexOf('=') + 1).Trim()) : Bul();
        string y;
        if (!harita.TryGetValue(ad, out y) || (y.Contains("\\") && !File.Exists(y))) { harita = Bul(); if (!harita.TryGetValue(ad, out y)) throw new Hata(Dil.T("Bu işlem için gereken araç bulunamadı: ") + ad); }
        return y;
    }
}

static class Sr
{
    /// CommandLineToArgvW kurallarina uygun tirnaklama.
    public static string T(string s)
    {
        if (s.Length > 0 && s.IndexOfAny(new[] { ' ', '\t', '"', '&', '(', ')', ';', '^' }) < 0) return s;
        var b = new StringBuilder("\""); int ters = 0;
        foreach (var c in s)
        {
            if (c == '\\') { ters++; continue; }
            if (c == '"') b.Append('\\', ters * 2 + 1); else b.Append('\\', ters);
            ters = 0; b.Append(c);
        }
        return b.Append('\\', ters * 2).Append('"').ToString();
    }
    public class Sonuc { public int Kod; public string Cikti, Hata; }

    /// Gizli surec calistirir, ciktisini toplar, iptal edilebilir.
    public static Sonuc Kos(string exe, IEnumerable<string> arg, string yer = null, Encoding kod = null, string stdin = null)
    {
        P.Denetle();
        var b = new ProcessStartInfo(exe, string.Join(" ", arg.Select(T)))
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true,
            StandardOutputEncoding = kod ?? Encoding.UTF8, StandardErrorEncoding = kod ?? Encoding.UTF8
        };
        if (yer != null) b.WorkingDirectory = yer;
        b.EnvironmentVariables["GIT_TERMINAL_PROMPT"] = "0";
        using (var p = Process.Start(b))
        {
            P.Cocuk(p);
            var h = new StringBuilder();
            p.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (h) h.AppendLine(e.Data); };
            p.BeginErrorReadLine();
            if (stdin != null) p.StandardInput.Write(stdin);
            p.StandardInput.Close();
            var o = p.StandardOutput.ReadToEnd();
            p.WaitForExit(); P.Cocuk(null); P.Denetle();
            return new Sonuc { Kod = p.ExitCode, Cikti = o, Hata = h.ToString() };
        }
    }
    public static string KosZorunlu(string exe, IEnumerable<string> arg, string yer = null, Encoding kod = null)
    {
        var s = Kos(exe, arg, yer, kod);
        if (s.Kod != 0) throw new Hata(Son(s.Hata.Trim().Length > 0 ? s.Hata : s.Cikti));
        return s.Cikti;
    }
    public static string Son(string s, int n = 4) { var l = s.Trim().Split('\n'); return string.Join("\n", l.Skip(Math.Max(0, l.Length - n))).Trim(); }
}

/// Dosya islemleri: hicbir cikti var olan dosyanin uzerine yazmaz, silmeler cope gider.
static class D
{
    public static bool Var(string p) { return File.Exists(p) || Directory.Exists(p); }
    public static string Ad(string p) { var a = Path.GetFileName(p.TrimEnd('\\')); return a.Length > 0 ? a : p.TrimEnd('\\', ':'); }
    /// Uzantisiz ad. Klasor adindaki nokta uzanti sayilmaz.
    public static string Govde(string p) { return Directory.Exists(p) ? Ad(p) : Path.GetFileNameWithoutExtension(p); }
    public static string Uz(string p) { return Directory.Exists(p) ? "" : Path.GetExtension(p); }
    public static string Tekil(string p)
    {
        if (!Var(p)) return p;
        var k = Path.GetDirectoryName(p); var u = Path.GetExtension(p); var g = Path.GetFileNameWithoutExtension(p);
        for (int i = 2; ; i++) { var y = Path.Combine(k, g + " (" + i + ")" + u); if (!Var(y)) return y; }
    }
    /// Kaynagin yaninda "ad+ek.uzanti" bicimli, cakismayan yol.
    public static string Yan(string p, string ek, string uz = null) { return Tekil(Path.Combine(Path.GetDirectoryName(p), Govde(p) + Dil.Ek(ek) + (uz ?? Uz(p)))); }
    public static void Cop(string p)
    {
        if (U.Test) { var k = Path.Combine(App.Veri, "cop"); Directory.CreateDirectory(k); if (Directory.Exists(p)) Directory.Move(p, Tekil(Path.Combine(k, Ad(p)))); else File.Move(p, Tekil(Path.Combine(k, Ad(p)))); return; }
        if (Directory.Exists(p)) FileSystem.DeleteDirectory(p, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
        else FileSystem.DeleteFile(p, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
    }
    public static void Kopya(string a, string b) { if (Directory.Exists(a)) { if (Icinde(b, a)) throw new Hata(Dil.T("Klasör kendi içine kopyalanamaz.")); FileSystem.CopyDirectory(a, b); } else File.Copy(a, b); }
    public static bool Icinde(string alt, string ust) { return (alt.TrimEnd('\\') + "\\").StartsWith(ust.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase); }
    /// Yerinde degisiklikten once ozgun dosyayi veri\yedek altina kopyalar.
    public static void Yedekle(string p)
    {
        var k = Path.Combine(App.Veri, "yedek", DateTime.Now.ToString("yyyy-MM-dd")); Directory.CreateDirectory(k);
        File.Copy(p, Tekil(Path.Combine(k, DateTime.Now.ToString("HHmmss") + " " + Path.GetFileName(p))));
    }
    public static string Boyut(long b)
    {
        string[] u = { "B", "KB", "MB", "GB", "TB" }; double d = b; int i = 0;
        while (d >= 1024 && i < 4) { d /= 1024; i++; }
        return d.ToString(i == 0 ? "0" : "0.##") + " " + u[i];
    }
    /// Erisilemeyen klasorleri ve baglari (junction/symlink) atlayarak dolasir.
    public static IEnumerable<FileSystemInfo> Gez(string kok, bool klasorler = false)
    {
        var y = new Stack<DirectoryInfo>(); y.Push(new DirectoryInfo(kok));
        while (y.Count > 0)
        {
            P.Denetle();
            FileSystemInfo[] l;
            try { l = y.Pop().GetFileSystemInfos(); } catch (UnauthorizedAccessException) { continue; } catch (IOException) { continue; }
            foreach (var f in l)
            {
                var d = f as DirectoryInfo;
                if (d == null) { yield return f; continue; }
                if (klasorler) yield return d;
                if ((d.Attributes & FileAttributes.ReparsePoint) == 0) y.Push(d);
            }
        }
    }
    public static IEnumerable<FileInfo> DosyaGez(string kok) { return File.Exists(kok) ? new[] { new FileInfo(kok) } : Gez(kok).OfType<FileInfo>(); }

    // ---- Geri alinabilir tasima
    static readonly List<string> gunluk = new List<string>();
    public static void KlasorAc(string p) { if (!Directory.Exists(p)) { Directory.CreateDirectory(p); gunluk.Add("K\t" + p); } }
    public static string Tasi(string a, string b)
    {
        // Yalnizca harf buyuklugu degisiyorsa hedef "var" gorunur ama ayni dosyadir.
        bool ayni = string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        if (a == b) return a;
        if (!ayni) b = Tekil(b);
        if (Directory.Exists(a))
        {
            if (!ayni && Icinde(b, a)) throw new Hata(Dil.T("Klasör kendi içine taşınamaz."));
            if (ayni) { var g = a + "~rightmaxx"; Directory.Move(a, g); Directory.Move(g, b); }
            else FileSystem.MoveDirectory(a, b);
        }
        else File.Move(a, b);
        gunluk.Add("T\t" + a + "\t" + b);
        return b;
    }
    public static void GunlukYaz()
    {
        if (gunluk.Count == 0) return;
        var k = Path.Combine(App.Veri, "geri-al"); Directory.CreateDirectory(k);
        File.WriteAllLines(Path.Combine(k, DateTime.Now.Ticks + ".txt"), gunluk, new UTF8Encoding(false));
        foreach (var e in Directory.GetFiles(k).OrderByDescending(x => x).Skip(50)) File.Delete(e);
    }
    public static void GeriAl()
    {
        var k = Path.Combine(App.Veri, "geri-al");
        var son = Directory.Exists(k) ? Directory.GetFiles(k).OrderByDescending(x => x).FirstOrDefault() : null;
        if (son == null) throw new Hata(Dil.T("Geri alınacak bir işlem yok."));
        int n = 0;
        foreach (var s in File.ReadAllLines(son).Reverse())
        {
            var p = s.Split('\t');
            try
            {
                if (p[0] == "K") { if (Directory.Exists(p[1]) && !Directory.EnumerateFileSystemEntries(p[1]).Any()) Directory.Delete(p[1]); continue; }
                if (!Var(p[2])) { U.Hatalar.Add(Dil.T("Artık yerinde değil: ") + p[2]); continue; }
                Directory.CreateDirectory(Path.GetDirectoryName(p[1]));
                Tasi(p[2], p[1]); n++;
            }
            catch (IOException e) { U.Hatalar.Add(Ad(p[2]) + ": " + e.Message); }
        }
        gunluk.Clear(); File.Delete(son);
        U.Bitti(n + Dil.T(" öğe eski yerine/adına döndü"));
    }
}

static partial class Eylemler
{
    public static readonly SortedDictionary<string, Action<Ctx>> Hepsi = new SortedDictionary<string, Action<Ctx>>(StringComparer.Ordinal);
    static void E(string ad, Action<Ctx> f) { Hepsi.Add(ad, f); }
    static Eylemler() { Kopya(); Yeni(); Duzen(); Adlandir(); Ac(); Resim(); Medya(); Pdf(); Metin(); Arsiv(); Guvenlik(); Oznitelik(); Analiz(); Git(); Sistem(); EkResim(); EkMedya(); EkPdf(); EkOfis(); EkMetin(); EkDosya(); EkSistem(); }

    public static void Calistir(Ctx c)
    {
        Action<Ctx> f;
        int i = c.Eylem.IndexOf(':');
        var ad = i < 0 ? c.Eylem : c.Eylem.Substring(0, i);
        c.Arg = i < 0 ? "" : c.Eylem.Substring(i + 1);
        if (!Hepsi.TryGetValue(ad, out f)) throw new Hata(Dil.T("Bilinmeyen eylem: ") + c.Eylem);
        try { f(c); } finally { D.GunlukYaz(); }
        SonaYaz(c.Eylem);
    }

    /// Menunun "Son kullandiklarin" bolumu buradan beslenir (en yeni en ustte).
    static void SonaYaz(string eylem)
    {
        var y = Path.Combine(App.Veri, "son.txt");
        try
        {
            Directory.CreateDirectory(App.Veri);
            var l = File.Exists(y) ? File.ReadAllLines(y).ToList() : new List<string>();
            l.Remove(eylem); l.Insert(0, eylem); File.WriteAllLines(y, l.Take(30), new UTF8Encoding(false));
        }
        catch (IOException) { } // iki komut ayni anda bittiyse biri listeye girmeyebilir
    }

    /// Her ogeye uygular; biri hata verirse digerleri devam eder.
    static void Her(IList<string> l, string yapilan, Action<string> f)
    {
        if (l.Count == 0) throw new Hata(Dil.T("Bu işlem için uygun öğe seçilmedi."));
        P.Basla(l.Count, Dil.T("İşleniyor")); int n = 0;
        foreach (var p in l)
        {
            P.Adim(D.Ad(p));
            try { f(p); n++; }
            catch (IptalEx) { throw; }
            catch (Exception e) { P.Denetle(); U.Hatalar.Add(D.Ad(p) + ": " + e.Message); }
        }
        if (n > 0) U.Bitti(yapilan + ": " + (n == 1 && l.Count == 1 ? D.Ad(l[0]) : n + Dil.T(" öğe")));
    }

    // Explorer'daki gibi dogal siralama: 2 < 10
    [System.Runtime.InteropServices.DllImport("shlwapi.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern int StrCmpLogicalW(string a, string b);
    static List<string> Dogal(IEnumerable<string> l) { var r = l.ToList(); r.Sort(StrCmpLogicalW); return r; }
}
