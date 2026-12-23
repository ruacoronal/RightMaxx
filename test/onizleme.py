"""Gercek Windows menusunu gorunmez bir masaustunde acip PNG'ye ceker (acik ve koyu tema).
Kullanim: python onizleme.py <cikti klasoru> [koyu]   (DIL=en: Ingilizce)"""
import ctypes as C, os, sys, threading, time, tempfile, shutil, struct, zlib
from ctypes import wintypes as W
u, g, k = C.WinDLL("user32", use_last_error=True), C.WinDLL("gdi32"), C.WinDLL("kernel32"); vp = C.c_void_p
u.CreateDesktopW.restype = vp; u.CreateDesktopW.argtypes = [W.LPCWSTR, vp, vp, W.DWORD, W.DWORD, vp]; u.SetThreadDesktop.argtypes = [vp]
masa = u.CreateDesktopW(f"RightMaxxOnizleme{os.getpid()}", None, None, 0, 0x10000000, None); assert masa and u.SetThreadDesktop(masa)
u.SetProcessDPIAware(); koyu = "koyu" in sys.argv
if koyu: os.environ["RIGHTMAXX_TEMA"] = "koyu"
if koyu:
    ux = C.WinDLL("uxtheme"); k.GetProcAddress.restype = vp; k.GetProcAddress.argtypes = [vp, vp]
    C.WINFUNCTYPE(C.c_int, C.c_int)(k.GetProcAddress(ux._handle, 135))(2); C.WINFUNCTYPE(None)(k.GetProcAddress(ux._handle, 136))()
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import test_menu as m
u.CreateWindowExW.restype = vp; u.CreateWindowExW.argtypes = [W.DWORD, W.LPCWSTR, W.LPCWSTR, W.DWORD, C.c_int, C.c_int, C.c_int, C.c_int, vp, vp, vp, vp]
u.TrackPopupMenuEx.argtypes = [vp, W.UINT, C.c_int, C.c_int, vp, vp]; u.PostMessageW.argtypes = [vp, W.UINT, vp, vp]; u.SetForegroundWindow.argtypes = [vp]
u.FindWindowExW.restype = vp; u.FindWindowExW.argtypes = [vp, vp, W.LPCWSTR, W.LPCWSTR]; u.GetWindowRect.argtypes = [vp, vp]; u.PrintWindow.argtypes = [vp, vp, W.UINT]; u.IsWindowVisible.argtypes = [vp]
u.GetSubMenu.restype = vp; u.GetSubMenu.argtypes = [vp, C.c_int]
for f in (g.CreateCompatibleDC, g.CreateDIBSection, g.SelectObject): f.restype = vp
DOLU = [False]
def cek(h, yol):
    r = W.RECT(); u.GetWindowRect(h, C.byref(r)); w, y = r.right - r.left, r.bottom - r.top
    bi = struct.pack("<IiiHHIIiiII", 40, w, -y, 1, 32, 0, 0, 0, 0, 0, 0); bits = vp(); dc = vp(g.CreateCompatibleDC(None)); b = vp(g.CreateDIBSection(dc, bi, 0, C.byref(bits), None, 0)); g.SelectObject(dc, b); u.PrintWindow(h, dc, 2); g.GdiFlush(); ham = C.string_at(bits, w * y * 4); DOLU[0] = any(ham[i] for i in range(0, len(ham), 4))
    m.png(yol, w, y, [bytes(v for i in range(w) for v in (ham[(q * w + i) * 4 + 2], ham[(q * w + i) * 4 + 1], ham[(q * w + i) * 4])) for q in range(y)]); return w, y
def ac(hm, yol):
    def izle():
        u.SetThreadDesktop(masa)
        for _ in range(60):
            time.sleep(.05); h = u.FindWindowExW(None, None, "#32768", None)
            if h and u.IsWindowVisible(h): 
                for _ in range(20):  # yuk altinda menu gec cizilir: siyah kare gelirse yeniden cek
                    time.sleep(.35); b = cek(h, yol)
                    if DOLU[0]: break
                print(os.path.basename(yol), *b, "" if DOLU[0] else "BOŞ KARE"); break
        else: print("menü penceresi görülmedi")
        u.PostMessageW(sahip, 0x1F, None, None)
    t = threading.Thread(target=izle); t.start(); u.SetForegroundWindow(sahip); u.TrackPopupMenuEx(hm, 0x100, 10, 10, sahip, None); t.join()
# Explorer gibi: menu iletilerini IContextMenu2'ye aktar.
WP = C.WINFUNCTYPE(vp, vp, W.UINT, vp, vp); u.DefWindowProcW.restype = vp; u.DefWindowProcW.argtypes = [vp, W.UINT, vp, vp]; u.SetWindowLongPtrW.argtypes = [vp, C.c_int, WP]; u.SetWindowLongPtrW.restype = vp; m2 = vp()
@WP
def yordam(h, i, w, l):
    if i == 0x117 and m2: m.cagir(m2, 6, [W.UINT, vp, vp], i, w, l); return 0
    return u.DefWindowProcW(h, i, w, l) or 0
sahip = u.CreateWindowExW(0, "STATIC", "x", 0x80000000, 0, 0, 10, 10, None, None, None, None); u.SetWindowLongPtrW(sahip, -4, yordam); T = tempfile.mkdtemp(prefix="rightmaxxon_"); on = "koyu-" if koyu else "acik-"
try:
    os.environ["RIGHTMAXX_VERI"] = T; open(os.path.join(T, "son.txt"), "w").write("resim.cevir:webp\nresim.boyut:1920\nkopya.yol\nac.terminal\n"); r = os.path.join(T, "foto.jpg"); open(r, "w").close()
    nes = m.nesne([r]); hm = u.CreatePopupMenu(); hm = vp(hm)
    for i, a in enumerate(["Open", "Open with", "Cut", "Copy", "Properties"] if os.environ.get("DIL") == "en" else ["Aç", "Birlikte aç", "Kes", "Kopyala", "Özellikler"]): u.AppendMenuW(hm, 0, i + 1, a)
    assert m.cagir(nes, 0, [vp, vp], m.guid("{000214F4-0000-0000-C000-000000000046}"), C.byref(m2)) == 0
    m.cagir(nes, 3, [vp, W.UINT, W.UINT, W.UINT, W.UINT], hm, 2, 100, 0x7000, 0); kok = u.GetSubMenu(hm, 2)
    c = sys.argv[1]; ac(hm, os.path.join(c, on + "0.png")); ac(kok, os.path.join(c, on + "1.png")); adlar = [x["ad"] for x in m.oku(kok)]
    for n, ad in enumerate(["Image", "Clipboard and generate" if "arka" in sys.argv else "Copy"] if os.environ.get("DIL") == "en" else ["Resim", "Kopyala"]): ac(u.GetSubMenu(kok, adlar.index(ad)), os.path.join(c, on + f"{n + 2}.png"))
    f = m.dll.RightMaxxKenarlikSonucu; f.restype = C.c_int32; print("kenarlık rengi:", "Windows kabul etti" if f() == 0 else hex(f() & 0xFFFFFFFF))
finally: shutil.rmtree(T, ignore_errors=True)
