"""Gercek pencereleri (soru, onay, rapor, ilerleme, hata) ayri ve gorunmez bir Windows masaustunde acar.
Kullanicinin ekraninda hicbir sey gorunmez; fare/klavye kullanilmaz, panoya dokunulmaz."""
import ctypes as C, os, shutil, subprocess, sys, tempfile, time, struct, zlib
from ctypes import wintypes as W
KOK = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); EXE = os.path.join(KOK, "cikti", "RightMaxx.exe"); sys.stdout.reconfigure(encoding="utf-8")
u, k, g = C.WinDLL("user32", use_last_error=True), C.WinDLL("kernel32", use_last_error=True), C.WinDLL("gdi32"); vp = C.c_void_p
class SI(C.Structure): _fields_ = [("cb", W.DWORD), ("r", W.LPWSTR), ("desk", W.LPWSTR), ("title", W.LPWSTR)] + [(f"d{i}", W.DWORD) for i in range(8)] + [("sw", W.WORD), ("r2", W.WORD), ("r3", vp), ("i", vp), ("o", vp), ("e", vp)]
class PI(C.Structure): _fields_ = [("p", vp), ("t", vp), ("pid", W.DWORD), ("tid", W.DWORD)]
u.CreateDesktopW.restype = vp; u.CreateDesktopW.argtypes = [W.LPCWSTR, vp, vp, W.DWORD, W.DWORD, vp]; u.SetThreadDesktop.argtypes = u.CloseDesktop.argtypes = [vp]
u.SendMessageTimeoutW.argtypes = [vp, W.UINT, vp, vp, W.UINT, W.UINT, vp]; u.PostMessageW.argtypes = [vp, W.UINT, vp, vp]; k.WaitForSingleObject.argtypes = [vp, W.DWORD]; k.TerminateProcess.argtypes = [vp, W.UINT]
for f in ("GetWindowTextW", "GetClassNameW"): getattr(u, f).argtypes = [vp, W.LPWSTR, C.c_int]
u.IsWindowVisible.argtypes = [vp]; u.GetWindowThreadProcessId.argtypes = [vp, vp]; u.GetWindowRect.argtypes = [vp, vp]; u.PrintWindow.argtypes = [vp, vp, W.UINT]
EP = C.WINFUNCTYPE(W.BOOL, vp, vp); u.EnumDesktopWindows.argtypes = [vp, EP, vp]; u.EnumChildWindows.argtypes = [vp, EP, vp]
u.SetProcessDPIAware()
AD = f"RightMaxxTest{os.getpid()}"; masa = u.CreateDesktopW(AD, None, None, 0, 0x10000000, None); assert masa and u.SetThreadDesktop(masa), C.get_last_error()
T = tempfile.mkdtemp(prefix="rightmaxxpencere_"); hata = 0
def dene(ad, kosul, ek=""):
    global hata; hata += not kosul; print(("  tamam  " if kosul else "  HATA   ") + ad, "" if kosul else ek)
def metin(h):
    b = C.create_unicode_buffer(60000); r = C.c_size_t(); u.SendMessageTimeoutW(h, 0xD, 60000, C.cast(b, vp), 2, 3000, C.byref(r)); return b.value
def sinif(h): b = C.create_unicode_buffer(200); u.GetClassNameW(h, b, 200); return b.value
def cocuk(h): l = []; u.EnumChildWindows(h, EP(lambda x, _: l.append(x) or 1), None); return l
class Is:
    def __init__(s, eylem, *p, arka=False):
        l = os.path.join(T, "l%d.txt" % time.perf_counter_ns()); open(l, "w", encoding="utf-8").write("\n".join([eylem, "arka" if arka else "secim", T, *p]) + "\n"); s.pi = PI(); si = SI(cb=C.sizeof(SI), desk=AD)
        os.environ.pop("RIGHTMAXX_TEST", None); os.environ["RIGHTMAXX_DIL"] = "tr"; os.environ["RIGHTMAXX_VERI"] = os.path.join(T, "veri"); assert k.CreateProcessW(EXE, C.create_unicode_buffer(f'"{EXE}" "@{l}"'), None, None, 0, 0, None, None, C.byref(si), C.byref(s.pi)), C.get_last_error()
    @classmethod
    def komut(c, exe, *a, dil="tr"):
        s = c.__new__(c); s.pi = PI(); si = SI(cb=C.sizeof(SI), desk=AD); os.environ["RIGHTMAXX_DIL"] = dil
        assert k.CreateProcessW(exe, C.create_unicode_buffer(" ".join(f'"{x}"' for x in (exe, *a))), None, None, 0, 0, None, None, C.byref(si), C.byref(s.pi)), C.get_last_error(); return s
    def pencere(s, sn=10, kosul=lambda h: True):
        son = time.time() + sn
        while time.time() < son:
            l = []
            def f(h, _):
                pid = W.DWORD(); u.GetWindowThreadProcessId(h, C.byref(pid)); r = W.RECT(); u.GetWindowRect(h, C.byref(r))
                if pid.value == s.pi.pid and u.IsWindowVisible(h) and r.right - r.left > 100: l.append(h)
                return 1
            u.EnumDesktopWindows(masa, EP(f), None); l = [h for h in l if kosul(h)]
            if l: time.sleep(.25); return l[0]
            time.sleep(.05)
    def tikla(s, h, ad): b = [x for x in cocuk(h) if "BUTTON" in sinif(x).upper() and metin(x).replace("&", "") == ad]; assert b, (ad, [metin(x) for x in cocuk(h)]); u.PostMessageW(b[0], 0xF5, None, None)
    def bekle(s, sn=20): r = k.WaitForSingleObject(s.pi.p, sn * 1000) == 0; r or k.TerminateProcess(s.pi.p, 1); return r
def resim(h, yol):
    r = W.RECT(); u.GetWindowRect(h, C.byref(r)); w, y = r.right - r.left, r.bottom - r.top
    for f in (g.CreateCompatibleDC, g.CreateDIBSection, g.SelectObject): f.restype = vp
    bi = struct.pack("<IiiHHIIiiII", 40, w, -y, 1, 32, 0, 0, 0, 0, 0, 0); bits = vp(); dc = vp(g.CreateCompatibleDC(None)); bmp = vp(g.CreateDIBSection(dc, bi, 0, C.byref(bits), None, 0)); g.SelectObject(dc, bmp); u.PrintWindow(h, dc, 2); ham = C.string_at(bits, w * y * 4)
    p = lambda t, d: struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d)); s = b"".join(b"\0" + bytes(v for i in range(w) for v in (ham[(q * w + i) * 4 + 2], ham[(q * w + i) * 4 + 1], ham[(q * w + i) * 4])) for q in range(y))
    open(yol, "wb").write(b"\x89PNG\r\n\x1a\n" + p(b"IHDR", struct.pack(">IIBBBBB", w, y, 8, 2, 0, 0, 0)) + p(b"IDAT", zlib.compress(s)) + p(b"IEND", b""))
try:
    print("  ekran ölçeği: %" + str(u.GetDpiForSystem() * 100 // 96)); cikti = os.environ.get("RESIM", T); a = os.path.join(T, "a.txt"); open(a, "w").write("x y\n")
    i = Is("ad.basa", a); h = i.pencere(); dene("soru penceresi açıldı", bool(h)); e = [x for x in cocuk(h) if "EDIT" in sinif(x).upper()][0]; C.windll.user32.SendMessageW(vp(e), 0xC, None, C.c_wchar_p("Yeni ")); resim(h, os.path.join(cikti, "soru.png")); i.tikla(h, "Tamam"); dene("yazılan değerle ad değişti", i.bekle() and os.path.exists(os.path.join(T, "Yeni a.txt")), os.listdir(T)); a = os.path.join(T, "Yeni a.txt")
    i = Is("ad.basa", a); i.tikla(i.pencere(), "İptal"); dene("İptal: ad değişmedi", i.bekle() and os.path.exists(a))
    i = Is("guvenlik.guvenli-sil", a); h = i.pencere(); resim(h, os.path.join(cikti, "onay.png")); i.tikla(h, "Hayır"); dene("kalıcı silmede Hayır: dosya duruyor", i.bekle() and os.path.exists(a))
    i = Is("guvenlik.guvenli-sil", a); i.tikla(i.pencere(), "Evet"); dene("kalıcı silmede Evet: dosya silindi", i.bekle() and not os.path.exists(a)); open(a, "w").write("x y\n")
    i = Is("metin.istatistik", a); h = i.pencere(); dene("rapor penceresi dolu", any("Kelime           : 2" in metin(x) for x in cocuk(h))); resim(h, os.path.join(cikti, "rapor.png")); i.tikla(h, "Kapat"); dene("rapor kapandı", i.bekle())
    i = Is("metin.json-dogrula", a); h = i.pencere(); dene("hata anlaşılır biçimde gösterildi", any("Geçersiz JSON" in metin(x) for x in cocuk(h))); i.tikla(h, "Tamam"); dene("hata kutusu kapandı", i.bekle())
    v = os.path.join(T, "v.mp4"); ff = dict(s.strip().split("=", 1) for s in open(os.path.join(KOK, "cikti", "araclar.txt"), encoding="utf-8"))["ffmpeg"]
    subprocess.run([ff, "-v", "error", "-f", "lavfi", "-i", "testsrc2=s=1920x1080:r=30:d=40", "-c:v", "libx264", "-preset", "ultrafast", v], creationflags=0x08000000, stdin=subprocess.DEVNULL)
    i = Is("video.cevir:h265", v); h = i.pencere(15, lambda h: any("v.mp4" in metin(x) for x in cocuk(h))); dene("uzun işte ilerleme penceresi açıldı", bool(h)); resim(h, os.path.join(cikti, "ilerleme.png")); i.tikla(h, "İptal"); dene("İptal işi durdurdu, yarım dosya kalmadı", i.bekle(15) and not os.path.exists(os.path.join(T, "v h265.mp4")), os.listdir(T))
    # Kurulum penceresi: gercek menuye dokunmadan, deneme anahtarinda
    import winreg
    ANAHTAR = f"Software\\{AD}"; hedef = os.path.join(T, "RightMaxx"); ek = (f"/hedef={hedef}", f"/kok={ANAHTAR}\\Classes"); setup = os.path.join(KOK, "cikti", "RightMaxx-Setup.exe")
    def anahtar(y):
        try: winreg.CloseKey(winreg.OpenKey(winreg.HKEY_CURRENT_USER, ANAHTAR + y)); return True
        except FileNotFoundError: return False
    yazi = lambda h: " ".join(metin(x) for x in cocuk(h) if u.IsWindowVisible(x))
    def bitince(i, h, s, sn=20):
        son = time.time() + sn
        while time.time() < son and s not in yazi(h): time.sleep(.1)
        return s in yazi(h)
    i = Is.komut(setup, *ek); h = i.pencere(); resim(h, os.path.join(cikti, "kur.png")); i.tikla(h, "İptal"); dene("kurulumda İptal: hiçbir şey yazılmadı", i.bekle() and not os.path.exists(hedef) and not anahtar(""))
    i = Is.komut(setup, *ek); h = i.pencere(); i.tikla(h, "Kur"); dene("Kur düğmesi kurdu", bitince(i, h, "RightMaxx kuruldu") and os.path.exists(os.path.join(hedef, "RightMaxx.exe")) and anahtar("\\Classes\\CLSID"), yazi(h)); resim(h, os.path.join(cikti, "kuruldu.png")); i.tikla(h, "Kapat"); dene("kurulum penceresi kapandı", i.bekle())
    i = Is.komut(setup, *ek, dil="en"); h = i.pencere(); dene("kuruluyken Update ve Remove sunuyor (İngilizce)", all(x in yazi(h) for x in ("Update", "Remove")), yazi(h)); resim(h, os.path.join(cikti, "guncelle.png")); i.tikla(h, "Cancel"); i.bekle()
    i = Is.komut(os.path.join(hedef, "RightMaxx-Setup.exe"), "/kaldir", ek[1]); h = i.pencere(); resim(h, os.path.join(cikti, "kaldir.png")); i.tikla(h, "Kaldır"); dene("Kaldır düğmesi her şeyi sildi", bitince(i, h, "RightMaxx kaldırıldı") and not os.path.exists(hedef) and not anahtar("\\Classes\\CLSID"), yazi(h)); i.tikla(h, "Kapat"); i.bekle()
finally:
    subprocess.run(["reg", "delete", f"HKCU\\Software\\{AD}", "/f"], capture_output=True, creationflags=0x08000000); time.sleep(.3)
    shutil.rmtree(T, ignore_errors=True)
print("SONUÇ:", "TAMAM" if not hata else f"{hata} HATA"); sys.exit(bool(hata))
