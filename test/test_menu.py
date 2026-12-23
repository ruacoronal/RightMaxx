"""Eklentiyi Explorer'in kullandigi COM cagrilariyla yukler, menuyu bellekte kurup okur.
Hicbir pencere acmaz, kayit defterine dokunmaz."""
import ctypes as C, os, subprocess, sys, tempfile, shutil, time, struct, zlib
from ctypes import wintypes as W

KOK = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CIKTI = os.path.join(KOK, "cikti")
sys.stdout.reconfigure(encoding="utf-8")
os.environ["RIGHTMAXX_DIL"] = os.environ.get("DIL", "tr")
vp = C.c_void_p
shell32, user32, ole32, gdi32 = C.WinDLL("shell32"), C.WinDLL("user32"), C.OleDLL("ole32"), C.WinDLL("gdi32")
ole32.CoInitialize(None)

def guid(s):
    b = (C.c_byte * 16)(); ole32.CLSIDFromString(C.c_wchar_p(s), b); return b

IID = {k: guid(v) for k, v in dict(
    cf="{00000001-0000-0000-C000-000000000046}", init="{000214E8-0000-0000-C000-000000000046}",
    menu="{000214E4-0000-0000-C000-000000000046}", data="{0000010E-0000-0000-C000-000000000046}",
    ben="{7B1E5C52-3D0A-4F6E-9C57-5A617A54494B}").items()}

def cagir(p, i, tipler, *a):
    vt = C.cast(p, C.POINTER(C.POINTER(vp))).contents
    return C.WINFUNCTYPE(C.c_long, vp, *tipler)(vt[i])(p, *a)

class MII(C.Structure):
    _fields_ = [("cb", W.UINT), ("mask", W.UINT), ("type", W.UINT), ("state", W.UINT), ("id", W.UINT), ("sub", vp), ("c", vp), ("u", vp),
                ("data", C.c_size_t), ("text", W.LPWSTR), ("cch", W.UINT), ("bmp", vp)]
class ICI(C.Structure):
    _fields_ = [("cb", W.DWORD), ("mask", W.DWORD), ("hwnd", vp), ("verb", vp), ("par", vp), ("dir", vp), ("show", C.c_int), ("hot", W.DWORD), ("icon", vp)]
user32.CreatePopupMenu.restype = vp
user32.GetMenuItemInfoW.argtypes = [vp, W.UINT, W.BOOL, C.POINTER(MII)]
user32.GetMenuItemCount.argtypes = user32.DestroyMenu.argtypes = [vp]
shell32.ILCreateFromPathW.restype = vp; shell32.ILCreateFromPathW.argtypes = [W.LPCWSTR]
shell32.ILFindLastID.restype = vp; shell32.ILFindLastID.argtypes = [vp]

dll = C.WinDLL(os.path.join(CIKTI, "RightMaxx.dll"))

def nesne(yollar=None, klasor=None):
    f = vp(); assert dll.DllGetClassObject(IID["ben"], IID["cf"], C.byref(f)) == 0
    init = vp(); assert cagir(f, 3, [vp, vp, vp], None, IID["init"], C.byref(init)) == 0
    if yollar:
        ust = shell32.ILCreateFromPathW(yollar[0]); shell32.ILRemoveLastID(vp(ust))  # surucude ust oge "Bu Bilgisayar"
        dizi = (vp * len(yollar))(*[shell32.ILFindLastID(shell32.ILCreateFromPathW(y)) for y in yollar])
        veri = vp(); hr = shell32.SHCreateDataObject(vp(ust), len(yollar), dizi, None, IID["data"], C.byref(veri)); assert hr == 0, hex(hr)
        z = time.perf_counter(); hr = cagir(init, 3, [vp, vp, vp], None, veri, None); SURE[1] = (time.perf_counter() - z) * 1000
    else:
        hr = cagir(init, 3, [vp, vp, vp], shell32.ILCreateFromPathW(klasor), None, None)
    assert hr == 0, hex(hr)
    m = vp(); assert cagir(init, 0, [vp, vp], IID["menu"], C.byref(m)) == 0
    return m

def oku(h, d=0):
    r = []
    for i in range(user32.GetMenuItemCount(h)):
        b = C.create_unicode_buffer(300); m = MII(cb=C.sizeof(MII), mask=0x1 | 0x2 | 0x4 | 0x40 | 0x80 | 0x100, text=C.cast(b, W.LPWSTR), cch=300)
        assert user32.GetMenuItemInfoW(h, i, 1, C.byref(m))
        r.append(dict(ad=b.value, id=m.id, ayrac=bool(m.type & 0x800), imli=bool(m.state & 8), pasif=bool(m.state & 3) and not m.type & 0x800, bmp=m.bmp, alt=oku(m.sub, d + 1) if m.sub else None))
    return r

SURE = [0, 0]
def menu(yollar=None, klasor=None, bayrak=0, ilk=100, son=0x7000):
    m = nesne(yollar, klasor); h = user32.CreatePopupMenu()
    user32.AppendMenuW(vp(h), 0, 1, "Aç (Windows)"); user32.AppendMenuW(vp(h), 0, 2, "Özellikler (Windows)")
    z = time.perf_counter(); hr = cagir(m, 3, [vp, W.UINT, W.UINT, W.UINT, W.UINT], h, 1, ilk, son, bayrak); SURE[0] = (time.perf_counter() - z) * 1000
    return m, hr, oku(h)

def duzgun(l):
    """Hicbir menu ayracla baslamaz/bitmez, ust uste ayrac ya da altinda oge olmayan baslik tasimaz."""
    if not l or l[0]["ayrac"] or l[-1]["ayrac"] or l[-1]["pasif"]: return False
    if any(b["ayrac"] and (a["ayrac"] or a["pasif"]) or a["pasif"] and b["pasif"] for a, b in zip(l, l[1:])): return False
    return all(x["bmp"] or x["ayrac"] or x["pasif"] for x in l) and all(duzgun(x["alt"]) for x in l if x["alt"] is not None)

def yapraklar(l, on=""):
    for x in l:
        if x["alt"] is not None: yield from yapraklar(x["alt"], on + x["ad"] + " > ")
        elif not x["ayrac"] and not x["pasif"]: yield on + x["ad"], x

def png(yol, w, h, satirlar):
    ham = b"".join(b"\0" + s for s in satirlar)
    p = lambda t, d: struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d))
    open(yol, "wb").write(b"\x89PNG\r\n\x1a\n" + p(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0)) + p(b"IDAT", zlib.compress(ham)) + p(b"IEND", b""))

class DIB(C.Structure):
    _fields_ = [("t", C.c_long), ("w", C.c_long), ("h", C.c_long), ("wb", C.c_long), ("pl", W.WORD), ("bpp", W.WORD), ("bits", vp)]
def simge_sayfasi(bmpler, yol):
    """Menu simgelerini beyaz zeminde tek PNG'de toplar; bos cizilen simge sayisini dondurur."""
    gdi32.GetObjectW.argtypes = [vp, C.c_int, vp]; hucre, bos = [], 0
    for b in bmpler:
        d = DIB(); gdi32.GetObjectW(b, C.sizeof(d), C.byref(d)); n = d.w; ham = C.string_at(d.bits, n * n * 4)
        bos += not any(ham[3::4])
        hucre.append([[tuple(min(255, ham[(y * n + x) * 4 + k] + 255 - ham[(y * n + x) * 4 + 3]) for k in (2, 1, 0)) for x in range(n)] for y in range(n)])
    hucre = [h for h in hucre]; n, sut, o = max(map(len, hucre)), 20, 1; sat = -(-len(hucre) // sut); w = sut * (n + 6) * o; h = sat * (n + 6) * o; s = []
    for y in range(h):
        r = bytearray(b"\xff" * (w * 3)); yy, i0 = (y // o) % (n + 6) - 3, (y // o) // (n + 6)
        if 0 <= yy < n:
            for x in range(w):
                xx, j = (x // o) % (n + 6) - 3, (x // o) // (n + 6); k = i0 * sut + j
                if 0 <= xx < n and k < len(hucre) and yy < len(hucre[k]) and xx < len(hucre[k]): r[x * 3:x * 3 + 3] = bytes(hucre[k][yy][xx])
        s.append(bytes(r))
    png(yol, w, h, s); return bos

if __name__ == "__main__":
    t = tempfile.mkdtemp(prefix="rightmaxxmenu_"); hata = 0; os.environ["RIGHTMAXX_VERI"] = os.path.join(t, "veri")
    def dene(ad, kosul, ek=""):
        global hata; hata += not kosul; print(("  tamam  " if kosul else "  HATA   ") + ad + (" " + str(ek) if ek != "" else ""))
    def yap(ad):
        p = os.path.join(t, ad); open(p, "wb").write(b"x"); return p
    try:
        os.makedirs(os.path.join(t, "Klasör & bir")); os.makedirs(os.path.join(t, "depo", ".git"))
        r1, r2, vid, ses, pdf, txt, zip_, exe, bil = map(yap, ["a.JPG", "b.png", "v.mp4", "s.mp3", "p.pdf", "n.json", "z.zip", "k.exe", "x.bilinmeyen"])
        kl = os.path.join(t, "Klasör & bir"); depo = os.path.join(t, "depo")
        durum = {"tek resim": [r1], "iki resim": [r1, r2], "resim+klasör": [r1, kl], "video": [vid], "ses": [ses], "pdf": [pdf], "json": [txt], "zip": [zip_], "exe": [exe], "bilinmeyen": [bil], "klasör": [kl], "git deposu": [depo]}
        ust, hepsi, bmpler = {}, set(), {}
        for ad, y in list(durum.items()) + [("arka plan", None), ("sürücü", ["C:\\"])]:
            m, hr, l = menu(y, None if y else t); z = SURE[0]
            dene(f"{ad}: Windows'un öğelerinin arasında tek öğe", [x["ad"] for x in l] == ["Aç (Windows)", "RightMaxx", "Özellikler (Windows)"], [x["ad"] for x in l])
            bizim = l[1]["alt"]; ust[ad] = [x["ad"] for x in bizim if not x["ayrac"]]; yl = list(yapraklar(bizim)); hepsi |= {a for a, _ in yl}
            for _, x in yl: bmpler[x["bmp"]] = 1
            dene(f"{ad}: {len(yl)} işlev, {len(ust[ad])} başlık, {z:.0f} ms", hr > 0 and duzgun(bizim))
            kim = [x["id"] for _, x in yl]; dene(f"{ad}: kimlikler tekil ve aralıkta", len(set(kim)) == len(kim) and all(100 <= k < 100 + hr for k in kim))
        kaynak = [q for q in ([a.strip() for a in x.split(" |")] for x in open(os.path.join(CIKTI, "menu.txt"), encoding="utf-8") if not x.startswith("#")) if len(q) == 4 and q[3]]
        kat = {q[0]: q for q in kaynak if q[1] == ">"}; m, hr, l = menu([r1]); kl2 = {x["ad"]: x["bmp"] for x in l[1]["alt"] if x["alt"]}
        dene("her kategorinin kendi simgesi var", len(set(kl2.values())) == len(kl2) and all(a in kat for a in kl2), kl2)
        nokta = next(x["bmp"] for a, x in yapraklar(l) if a.endswith("Tam yol (tırnaklı)")); simgeli = {q[0] for q in kaynak if q[1] != ">"}
        eksik = [a for a, x in yapraklar(l[1]["alt"]) if a.split(" > ")[-1] in simgeli and x["bmp"] == nokta]; dene("menu.txt'deki simgelerin hepsi çiziliyor", not eksik, eksik[:5])
        dene("resimde Resim var, Video yok", "Resim" in ust["tek resim"] and "Video" not in ust["tek resim"])
        dene("karışık seçimde tür menüsü yok", "Resim" not in ust["resim+klasör"])
        dene("video/ses/pdf/json/zip kendi menüsünü açıyor", all(b in ust[a] for a, b in [("video", "Video"), ("ses", "Ses"), ("pdf", "PDF"), ("json", "Metin"), ("zip", "Arşiv")]))
        dene("Git yalnız depoda", "Git" in ust["git deposu"] and "Git" not in ust["klasör"])
        dene("Sistem yalnız arka planda", "Sistem" in ust["arka plan"] and "Sistem" not in ust["klasör"])
        for b in (1, 2, 8): dene(f"bayrak {b}: menüye karışmıyor", menu([r1], None, b)[1] == 0 and len(menu([r1], None, b)[2]) == 2)
        _, hr, l = menu([r1], None, 0, 100, 109); dene("dar kimlik aralığını aşmıyor", 0 <= hr <= 10 and (hr or len(l) == 2), hr)
        bmpler.pop(None, None); bos = simge_sayfasi(list(bmpler), os.path.join(tempfile.gettempdir(), "rightmaxx-simgeler.png")); dene(f"{len(bmpler)} simge çizildi, boş yok", bos == 0, bos)
        # Gercek tiklama yolu: DLL -> gecici liste dosyasi -> RightMaxx.exe
        gun = os.path.join(t, "gunluk.txt"); os.environ["RIGHTMAXX_TEST"] = gun; os.environ["RIGHTMAXX_VERI"] = os.path.join(t, "veri"); C.CDLL("msvcrt")._wputenv(f"RIGHTMAXX_TEST={gun}")
        m, hr, l = menu([r1, kl]); x = dict(yapraklar(l))["RightMaxx > Kopyala > Tam yol"]
        dene("InvokeCommand kabul edildi", cagir(m, 4, [vp], C.byref(ICI(cb=C.sizeof(ICI), verb=x["id"] - 100, show=1))) == 0)
        for _ in range(50):
            if os.path.exists(gun) and "BITTI" in open(gun, encoding="utf-8").read(): break
            time.sleep(.1)
        g = open(gun, encoding="utf-8").read() if os.path.exists(gun) else ""; dene("seçimin tamamı motora ulaştı (& ve Türkçe karakterli ad dahil)", r1 in g and kl in g)
        dene("metin fiil reddedildi", cagir(m, 4, [vp], C.byref(ICI(cb=C.sizeof(ICI), verb=C.cast(C.c_char_p(b"open"), vp).value))) != 0)
        os.makedirs(os.path.join(t, "veri"), exist_ok=True); time.sleep(.3)
        dene("motor son kullanılanı yazdı", open(os.path.join(t, "veri", "son.txt"), encoding="utf-8").read().split() == ["kopya.yol"])
        open(os.path.join(t, "veri", "son.txt"), "w", encoding="utf-8").write("sistem.guc:kapat\nguvenlik.guvenli-sil\nresim.cevir:webp\nvideo.sessiz\nuydurma\nkopya.yol\nac.terminal\n")
        son = lambda y: [x["ad"] for x in menu(y)[2][1]["alt"][1:5]]
        dene("son kullanılanlar: seçime uyanlar, bağlamlı adla", son([r1])[:3] == ["Dönüştür: WebP\tResim", "Tam yol\tKopyala", "Terminal\tBurada aç"], son([r1]))
        dene("videoda resim komutu önerilmiyor", son([vid])[0] == "Sessiz yap\tVideo", son([vid]))
        # Dil: secim menu her acilista okunur, Explorer yeniden baslamaz.
        ortam = lambda ad, d: (os.environ.__setitem__(ad, d), C.CDLL("msvcrt")._wputenv(f"{ad}={d}")); dil_dosya = os.path.join(t, "veri", "dil.txt"); windows = "tr" if C.windll.kernel32.GetUserDefaultUILanguage() & 0x3FF == 0x1F else "en"; ortam("RIGHTMAXX_DIL", "")
        def dilli():
            l = menu(None, t)[2][1]["alt"]; d = next(x for x in l if x["ad"] == "Dil / Language")["alt"]; return l[0]["ad"], [x["ad"] for x in l if x["alt"]][-2], [x["ad"] for x in d if x["imli"]], [x["ad"] for x in d]
        beklenen = {"tr": ("Son kullandıkların", "Sistem"), "en": ("Recently used", "System")}; otomatik = {"tr": "Otomatik (Windows dili)", "en": "Automatic (Windows language)"}[windows]
        g = dilli(); dene(f"dil: seçilmemişse Windows'un dili ({windows})", g[:2] == beklenen[windows] and g[2] == [otomatik] and g[3][1:] == ["Türkçe", "English"], g)
        for d, im in (("en", "English"), ("tr", "Türkçe")): open(dil_dosya, "w").write(d); g = dilli(); dene(f"dil: {d} seçilince menü hemen değişiyor, imi yanında", g[:2] == beklenen[d] and g[2] == [im], g)
        os.remove(dil_dosya); ortam("RIGHTMAXX_DIL", "en"); sys.path.insert(0, os.path.join(KOK, "test")); import test_dil; tr_kalan = set()
        for y in list(durum.values()) + [None, ["C:\\"]]:
            for a, x in yapraklar(menu(y, None if y else t)[2][1]["alt"]): tr_kalan |= {q for q in a.split(" > ") if q in test_dil.MENU and test_dil.MENU[q] != q and q not in test_dil.MENU.values()}
        dene("dil: İngilizce menüde Türkçe başlık kalmıyor", not tr_kalan, sorted(tr_kalan)[:5]); ortam("RIGHTMAXX_DIL", "tr")
        cok = [yap(f"cok{i}.txt") for i in range(1500)]; m, hr, l = menu(cok); dene(f"1500 dosya: menü {SURE[0]:.0f} ms, seçimi okuma {SURE[1]:.0f} ms", hr > 0 and SURE[0] < 300 and SURE[1] < 1500)
        print("\nTek resimdeki başlıklar:", " | ".join(ust["tek resim"])); print("Arka plandaki başlıklar:", " | ".join(ust["arka plan"])); print("Görülen farklı işlev:", len(hepsi))
    finally:
        shutil.rmtree(t, ignore_errors=True)
    print("\nSONUÇ:", "TAMAM" if not hata else f"{hata} HATA"); sys.exit(bool(hata))
