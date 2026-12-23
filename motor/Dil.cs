// Dil: Windows'un gorunen dili Turkceyse Turkce, degilse Ingilizce. veri\dil.txt ("tr" ya da "en") bunu ezer.
// Kaynaktaki Turkce metin anahtardir; karsiligi dil\motor-en.txt'dedir ve exe'ye gomulur. Karsiligi yoksa Turkcesi cikar.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

static class Dil
{
    [DllImport("kernel32.dll")] static extern ushort GetUserDefaultUILanguage();
    static Dictionary<string, string> tablo;
    static bool en;
    public static bool Ingilizce { get { return en; } }
    public static string Dosya { get { return Path.Combine(App.Veri, "dil.txt"); } }
    /// Gun ve ay adlari icin arayuz dilinin kulturu.
    public static CultureInfo Kultur { get { return !en ? new CultureInfo("tr-TR") : CultureInfo.CurrentCulture.TwoLetterISOLanguageName == "en" ? CultureInfo.CurrentCulture : new CultureInfo("en-GB"); } }

    static Dil() { Yukle(); }
    public static void Yukle()
    {
        var s = Environment.GetEnvironmentVariable("RIGHTMAXX_DIL");
        try { if (string.IsNullOrEmpty(s) && File.Exists(Dosya)) s = File.ReadAllText(Dosya).Trim(); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        en = s == "en" || s != "tr" && (GetUserDefaultUILanguage() & 0x3FF) != 0x1F;
        if (!en || tablo != null) return;
        var t = new Dictionary<string, string>();
        using (var r = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("motor-en"), Encoding.UTF8))
            for (string l; (l = r.ReadLine()) != null;) { var p = l.Split('\t'); if (p.Length == 2) t[Coz(p[0])] = Coz(p[1]); }
        tablo = t;
    }
    static string Coz(string s)
    {
        if (s.IndexOf('\\') < 0) return s;
        var b = new StringBuilder(); for (int i = 0; i < s.Length; i++) { if (s[i] != '\\' || i + 1 == s.Length) { b.Append(s[i]); continue; } var c = s[++i]; b.Append(c == 'n' ? '\n' : c == 'r' ? '\r' : c == 't' ? '\t' : c); }
        return b.ToString();
    }
    public static string T(string s) { string e; return en && tablo.TryGetValue(s, out e) ? e : s; }
    /// Dosya adina eklenen " gri" gibi ekler: tabloda bosluksuz da aranir.
    public static string Ek(string s) { return s.StartsWith(" ") && T(s) == s ? " " + T(s.Substring(1)) : T(s); }
}
