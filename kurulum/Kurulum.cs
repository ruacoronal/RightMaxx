// RightMaxx kurulumu: kurar, gunceller, kaldirir. Yonetici gerekmez; yalnizca bu kullanici icin (HKCU) yazar.
//   RightMaxx-Setup.exe [/sessiz] [/kaldir] [/hedef=klasor] [/kok=anahtar]     (/kok yalnizca testler icin)
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("RightMaxx Setup")]
[assembly: AssemblyProduct("RightMaxx")]
[assembly: AssemblyVersion("1.0.0.0")]

/// Kullaniciya oldugu gibi gosterilecek, beklenen sorun.
class Sorun : Exception { public Sorun(string m) : base(m) { } }

static class Kurucu
{
    const string Kimlik = "{7B1E5C52-3D0A-4F6E-9C57-5A617A54494B}", Gercek = @"Software\Classes", Ben = "RightMaxx-Setup.exe";
    public static string Kok = Gercek, Hedef;
    /// Kaldirmadan sonra klasorde kullaniciya ait bir sey kaldi mi; kurulumda eski menunun yedegi.
    public static bool Kaldi; public static string Yedek;
    static readonly bool en = Ingilizce();
    static List<Dictionary<string, object>> kayit;

    [DllImport("shell32.dll")] static extern void SHChangeNotify(int e, uint f, IntPtr a, IntPtr b);
    [DllImport("kernel32.dll")] static extern ushort GetUserDefaultUILanguage();
    [DllImport("kernel32.dll")] static extern bool IsWow64Process2(IntPtr surec, out ushort surecTuru, out ushort makine);
    [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();

    static bool Ingilizce() { var s = Environment.GetEnvironmentVariable("RIGHTMAXX_DIL"); return s == "en" || s != "tr" && (GetUserDefaultUILanguage() & 0x3FF) != 0x1F; }
    public static string T(string tr, string ing) { return en ? ing : tr; }
    public static string Surum { get { return Assembly.GetExecutingAssembly().GetName().Version.ToString(3); } }

    // Windows'un "Yuklu uygulamalar" listesindeki kayit. Testlerde o da deneme anahtarinin altinda kalir.
    static string Uygulama { get { return Kok == Gercek ? @"Software\Microsoft\Windows\CurrentVersion\Uninstall\RightMaxx" : Kok + @"\Uninstall\RightMaxx"; } }
    static string Kayit { get { return Path.Combine(Hedef, "kurulum.json"); } }

    /// Var olan kurulumun klasoru; kurulu degilse null.
    public static string Kurulu()
    {
        using (var k = Registry.CurrentUser.OpenSubKey(Uygulama)) { var y = k == null ? null : k.GetValue("InstallLocation") as string; return !string.IsNullOrEmpty(y) && Directory.Exists(y) ? y : null; }
    }

    public static void Kur()
    {
        ushort surec, makine;
        if (!Environment.Is64BitOperatingSystem) throw new Sorun(T("RightMaxx 64 bit Windows gerektirir.", "RightMaxx needs 64-bit Windows."));
        try { if (IsWow64Process2(GetCurrentProcess(), out surec, out makine) && makine == 0xAA64) throw new Sorun(T("RightMaxx ARM işlemcili Windows'ta çalışmaz.", "RightMaxx does not run on Windows on ARM.")); }
        catch (EntryPointNotFoundException) { }   // Windows 10'un ilk surumleri: ARM zaten yok

        bool yeni = !File.Exists(Kayit);
        Directory.CreateDirectory(Hedef);
        kayit = KayitOku();
        try
        {
            Yaz("RightMaxx.exe", Kaynak("RightMaxx.exe"));
            var menu = Kaynak("menu.txt"); var my = Path.Combine(Hedef, "menu.txt");
            if (File.Exists(my) && !File.ReadAllBytes(my).SequenceEqual(menu)) { Yedek = "menu.yedek-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt"; File.Copy(my, Path.Combine(Hedef, Yedek), true); }
            File.WriteAllBytes(my, menu);

            // DLL adi icerige gore degisir: Explorer eskisini kullanirken de guncelleme yapilabilir.
            var dll = Kaynak("RightMaxx.dll"); string ad;
            using (var h = SHA256.Create()) ad = "RightMaxx-" + BitConverter.ToString(h.ComputeHash(dll)).Replace("-", "").Substring(0, 8) + ".dll";
            if (!File.Exists(Path.Combine(Hedef, ad))) Yaz(ad, dll);
            foreach (var f in Directory.GetFiles(Hedef, "RightMaxx-*.dll")) if (!Path.GetFileName(f).Equals(ad, StringComparison.OrdinalIgnoreCase)) Kurtul(f);

            // Kaldirici: bu programin kendisi. Kurulu kopyadan calisiyorsa zaten yerinde.
            var ben = Assembly.GetExecutingAssembly().Location; var orada = Path.Combine(Hedef, Ben);
            if (!string.Equals(Path.GetFullPath(ben), Path.GetFullPath(orada), StringComparison.OrdinalIgnoreCase)) Yaz(Ben, File.ReadAllBytes(ben));
            using (var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Path.Combine(Hedef, "RightMaxx.exe"), "--araclar") { UseShellExecute = false, CreateNoWindow = true })) p.WaitForExit(30000);

            var c = Kok + @"\CLSID\" + Kimlik;
            Deger(c, "", "RightMaxx");
            Deger(c + @"\InprocServer32", "", Path.Combine(Hedef, ad));
            Deger(c + @"\InprocServer32", "ThreadingModel", "Apartment");
            foreach (var t in new[] { "AllFilesystemObjects", "Drive", @"Directory\Background" }) Deger(Kok + "\\" + t + @"\shellex\ContextMenuHandlers\00RightMaxx", "", Kimlik);
            Deger(Uygulama, "DisplayName", "RightMaxx");
            Deger(Uygulama, "DisplayVersion", Surum);
            Deger(Uygulama, "Publisher", "RightMaxx");
            Deger(Uygulama, "DisplayIcon", orada);
            Deger(Uygulama, "InstallLocation", Hedef);
            Deger(Uygulama, "UninstallString", "\"" + orada + "\" /kaldir");
            Deger(Uygulama, "QuietUninstallString", "\"" + orada + "\" /kaldir /sessiz");
            Deger(Uygulama, "EstimatedSize", (int)(new DirectoryInfo(Hedef).GetFiles().Sum(f => f.Length) / 1024));
            Deger(Uygulama, "NoModify", 1); Deger(Uygulama, "NoRepair", 1);
        }
        catch { if (yeni) try { Kaldir(); } catch (Exception) { } throw; }   // Yarim kurulum birakma; asil hatayi bildir.
        Bildir();
    }

    public static void Kaldir()
    {
        kayit = KayitOku(); kayit.Reverse();
        foreach (var d in kayit)
            using (var k = Registry.CurrentUser.OpenSubKey((string)d["yol"], true))
            {
                if (k == null) continue;
                if (d["eski"] == null) k.DeleteValue((string)d["ad"], false); else k.SetValue((string)d["ad"], d["eski"]);
            }
        // Yalnizca kurulumun actigi ve artik bos olan anahtarlar silinir; en derinden baslanir.
        foreach (var y in kayit.SelectMany(d => ((IEnumerable)d["acilan"]).Cast<string>()).Distinct().OrderByDescending(y => y.Length))
        {
            bool bos; using (var k = Registry.CurrentUser.OpenSubKey(y)) bos = k != null && k.SubKeyCount + k.ValueCount == 0;
            if (bos) Registry.CurrentUser.DeleteSubKey(y, false);
        }
        Bildir();
        if (!Directory.Exists(Hedef)) return;

        var menu = Path.Combine(Hedef, "menu.txt");
        if (File.Exists(menu) && File.ReadAllBytes(menu).SequenceEqual(Kaynak("menu.txt"))) File.Delete(menu);   // Duzenlenmemis: kullaniciya ait degil
        foreach (var f in new[] { "kurulum.json", "araclar.txt", "RightMaxx.exe", Ben, @"veri\son.txt", @"veri\dil.txt", @"veri\pil-raporu.html" }.Select(f => Path.Combine(Hedef, f)).Concat(Directory.GetFiles(Hedef, "RightMaxx-*.dll"))) Kurtul(f);
        foreach (var k in new[] { Path.Combine(Hedef, "veri"), Hedef }) if (Directory.Exists(k) && !Directory.EnumerateFileSystemEntries(k).Any()) try { Directory.Delete(k); } catch (IOException) { }
        Kaldi = Directory.Exists(Hedef) && Directory.EnumerateFileSystemEntries(Hedef).Any();
    }

    static List<Dictionary<string, object>> KayitOku()
    {
        if (!File.Exists(Kayit)) return new List<Dictionary<string, object>>();
        try { return new JavaScriptSerializer().Deserialize<List<Dictionary<string, object>>>(File.ReadAllText(Kayit)); }
        catch (ArgumentException) { throw new Sorun(T("Kurulum kaydı okunamadı: ", "The installation record cannot be read: ") + Kayit); }
    }

    static void Deger(string yol, string ad, object deger)
    {
        if (!kayit.Any(d => (string)d["yol"] == yol && (string)d["ad"] == ad))
        {
            object eski = null; var acilan = new List<string>();
            using (var k = Registry.CurrentUser.OpenSubKey(yol)) if (k != null) eski = k.GetValue(ad, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            for (var y = yol; y.Contains('\\'); y = y.Substring(0, y.LastIndexOf('\\'))) using (var k = Registry.CurrentUser.OpenSubKey(y)) { if (k != null) break; acilan.Add(y); }
            kayit.Add(new Dictionary<string, object> { { "yol", yol }, { "ad", ad }, { "eski", eski }, { "acilan", acilan } });
            // Once kaydet, sonra degistir: yarida kesilse bile geri alinabilir.
            File.WriteAllText(Kayit, new JavaScriptSerializer().Serialize(kayit), new UTF8Encoding(false));
        }
        using (var k = Registry.CurrentUser.CreateSubKey(yol)) k.SetValue(ad, deger);
    }

    static byte[] Kaynak(string ad) { using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(ad)) using (var m = new MemoryStream()) { s.CopyTo(m); return m.ToArray(); } }
    static void Yaz(string ad, byte[] icerik) { var y = Path.Combine(Hedef, ad); Kurtul(y); File.WriteAllBytes(y, icerik); }

    /// Dosyayi siler. Kullanimdaysa (Explorer'daki DLL, calisan exe) silinemez ama tasinabilir: Temp'e, baska diskteyse yanina.
    static void Kurtul(string y)
    {
        if (!File.Exists(y)) return;
        try { File.Delete(y); return; } catch (UnauthorizedAccessException) { } catch (IOException) { }
        var temp = Path.GetTempPath(); var ad = "rightmaxx-eski-" + Guid.NewGuid().ToString("N") + ".tmp";
        bool ayniDisk = string.Equals(Path.GetPathRoot(Path.GetFullPath(y)), Path.GetPathRoot(temp), StringComparison.OrdinalIgnoreCase);
        File.Move(y, Path.Combine(ayniDisk ? temp : Path.GetDirectoryName(y), ad));
    }

    static void Bildir() { if (Kok == Gercek) SHChangeNotify(0x8000000, 0, IntPtr.Zero, IntPtr.Zero); }

    /// Windows 11'in kisa sag tik menusu acik mi (klasik menu ayari yapilmamis mi).
    static bool KisaMenu()
    {
        using (var s = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion")) { int n; if (s == null || !int.TryParse(s.GetValue("CurrentBuildNumber") as string, out n) || n < 22000) return false; }
        using (var k = Registry.CurrentUser.OpenSubKey(Gercek + @"\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32")) return k == null;
    }
    public static string KurulduMetni()
    {
        return T("RightMaxx kuruldu. Bir dosyaya sağ tıkla ve RightMaxx'i seç.", "RightMaxx is installed. Right-click a file and choose RightMaxx.")
            + (KisaMenu() ? T(" Menüde \"Daha fazla seçenek göster\" altında çıkar.", " It is under \"Show more options\".") : "")
            + (Yedek != null ? "\n\n" + T("Düzenlediğin menü saklandı: ", "Your edited menu was kept as: ") + Yedek : "");
    }
    public static string KaldirildiMetni()
    {
        return T("RightMaxx kaldırıldı.", "RightMaxx has been removed.")
            + (Kaldi ? "\n\n" + T("Yedeklerin ve düzenlediğin dosyalar şu klasörde duruyor, istersen sil:\n", "Your backups and edited files are still in this folder; delete it if you like:\n") + Hedef : "");
    }

    [STAThread]
    static int Main(string[] a)
    {
        Func<string, bool> var_ = s => a.Any(x => x.Equals(s, StringComparison.OrdinalIgnoreCase));
        Func<string, string> al = s => a.Where(x => x.StartsWith(s, StringComparison.OrdinalIgnoreCase)).Select(x => x.Substring(s.Length)).FirstOrDefault();
        Kok = al("/kok=") ?? Gercek;
        bool kaldir = var_("/kaldir");
        var burasi = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        Hedef = al("/hedef=") ?? (File.Exists(Path.Combine(burasi, "kurulum.json")) ? burasi : null) ?? Kurulu() ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "RightMaxx");
        if (var_("/sessiz"))
        {
            try { if (kaldir) Kaldir(); else Kur(); Cikti(kaldir ? KaldirildiMetni() : KurulduMetni()); return 0; }
            catch (Exception e) { Cikti(e.Message); return 1; }
        }
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        using (var p = new Pencere(kaldir)) { Application.Run(p); return p.Sonuc; }
    }
    static void Cikti(string s) { var b = Encoding.UTF8.GetBytes(s + "\r\n"); using (var o = Console.OpenStandardOutput()) o.Write(b, 0, b.Length); }
}

class Pencere : Form
{
    public int Sonuc = 2;   // 0 tamam, 1 hata, 2 vazgecildi
    readonly float o; readonly Label metin, klasorBaslik; readonly TextBox klasor; readonly Button degistir, kaldir, ana, iptal;
    static string T(string tr, string en) { return Kurucu.T(tr, en); }
    int B(int x) { return (int)Math.Round(x * o); }

    public Pencere(bool yalnizKaldir)
    {
        using (var g = Graphics.FromHwnd(IntPtr.Zero)) o = g.DpiX / 96f;
        bool kurulu = Kurucu.Kurulu() != null;
        Font = new Font("Segoe UI", 9f); AutoScaleMode = AutoScaleMode.None; BackColor = Color.White; ForeColor = Color.FromArgb(32, 32, 32);
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterScreen;
        Text = yalnizKaldir ? T("RightMaxx'i kaldır", "Remove RightMaxx") : T("RightMaxx kurulumu", "RightMaxx Setup");
        ClientSize = new Size(B(460), B(252));
        using (var s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("simge")) Icon = new Icon(s, 32, 32);
        Bitmap logo; using (var s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("simge")) using (var i = new Icon(s, B(40), B(40))) logo = i.ToBitmap();
        Controls.Add(new PictureBox { Image = logo, SizeMode = PictureBoxSizeMode.StretchImage, Bounds = new Rectangle(B(20), B(20), B(40), B(40)) });
        Controls.Add(new Label { Text = "RightMaxx", Font = new Font("Segoe UI Semibold", 15f), AutoSize = true, Location = new Point(B(68), B(16)) });
        Controls.Add(new Label { Text = T("Sürüm ", "Version ") + Kurucu.Surum, ForeColor = Color.DimGray, AutoSize = true, Location = new Point(B(71), B(45)) });
        metin = new Label { Bounds = new Rectangle(B(20), B(78), B(420), B(48)), Text = yalnizKaldir
            ? T("RightMaxx sağ tık menüsünden kaldırılacak. Yedeklerin ve düzenlediğin menü silinmez.", "RightMaxx will be removed from the right-click menu. Your backups and edited menu are kept.")
            : T("Sağ tık menüsüne tek bir RightMaxx alt menüsü ekler. Windows'un kendi öğelerine dokunmaz, yönetici izni istemez.", "Adds a single RightMaxx submenu to the right-click menu. Windows' own items are left alone and no administrator rights are needed.") };
        klasorBaslik = new Label { Text = T("Klasör", "Folder"), ForeColor = Color.DimGray, AutoSize = true, Location = new Point(B(20), B(132)) };
        klasor = new TextBox { Text = Kurucu.Hedef, ReadOnly = true, BackColor = Color.White, TabStop = false, Bounds = new Rectangle(B(20), B(152), B(yalnizKaldir || kurulu ? 420 : 320), B(24)) };
        degistir = Dugme(T("Değiştir...", "Change..."), 348, 150, 92); degistir.Visible = !yalnizKaldir && !kurulu;
        kaldir = Dugme(T("Kaldır", "Remove"), 20, 208, 92); kaldir.Visible = kurulu && !yalnizKaldir;
        iptal = Dugme(T("İptal", "Cancel"), 348, 208, 92);
        ana = Dugme(yalnizKaldir ? T("Kaldır", "Remove") : kurulu ? T("Güncelle", "Update") : T("Kur", "Install"), 248, 208, 92);
        Controls.AddRange(new Control[] { metin, klasorBaslik, klasor, degistir, kaldir, ana, iptal });
        AcceptButton = ana; CancelButton = iptal; ActiveControl = ana;
        degistir.Click += delegate { Sec(); };
        kaldir.Click += delegate { Yap(true); };
        ana.Click += delegate { Yap(yalnizKaldir); };
        iptal.Click += delegate { Close(); };
    }

    Button Dugme(string ad, int x, int y, int en) { return new Button { Text = ad, Bounds = new Rectangle(B(x), B(y), B(en), B(28)), FlatStyle = FlatStyle.System }; }

    void Sec()
    {
        using (var d = new FolderBrowserDialog { Description = T("RightMaxx nereye kurulsun?", "Where should RightMaxx be installed?") })
        {
            if (d.ShowDialog(this) != DialogResult.OK) return;
            // Dosyalar secilen klasorun icine sacilmasin: her zaman kendi klasorumuz olsun.
            var y = d.SelectedPath; Kurucu.Hedef = klasor.Text = Path.GetFileName(y).Equals("RightMaxx", StringComparison.OrdinalIgnoreCase) ? y : Path.Combine(y, "RightMaxx");
        }
    }

    void Yap(bool sil)
    {
        ana.Enabled = iptal.Enabled = kaldir.Enabled = degistir.Enabled = false; metin.Text = sil ? T("Kaldırılıyor...", "Removing...") : T("Kuruluyor...", "Installing..."); Cursor = Cursors.WaitCursor;
        var w = new BackgroundWorker();
        w.DoWork += delegate { if (sil) Kurucu.Kaldir(); else Kurucu.Kur(); };
        w.RunWorkerCompleted += delegate(object s, RunWorkerCompletedEventArgs e)
        {
            Cursor = Cursors.Default; Sonuc = e.Error == null ? 0 : 1;
            metin.Text = e.Error != null ? (sil ? T("Kaldırılamadı: ", "Could not remove: ") : T("Kurulamadı: ", "Could not install: ")) + e.Error.Message : sil ? Kurucu.KaldirildiMetni() : Kurucu.KurulduMetni();
            metin.Height = B(120); metin.ForeColor = e.Error != null ? Color.Firebrick : ForeColor;
            klasorBaslik.Visible = klasor.Visible = degistir.Visible = kaldir.Visible = ana.Visible = false;
            iptal.Text = T("Kapat", "Close"); iptal.Enabled = true; AcceptButton = iptal; iptal.Focus();
        };
        w.RunWorkerAsync();
    }
    protected override void OnFormClosing(FormClosingEventArgs e) { if (!iptal.Enabled) e.Cancel = true; base.OnFormClosing(e); }
}
