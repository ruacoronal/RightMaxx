"""menu.txt'deki HER eylemi gercek dosyalar uzerinde, penceresiz test kipinde calistirir.
Kullanim: python test_motor.py [grup ...]   (grup: eylem on eki, or. resim video)"""
import concurrent.futures as cf, json, os, re, shutil, subprocess, sys, tempfile, threading, zipfile

KOK = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); CIKTI = os.path.join(KOK, "cikti"); EXE = os.path.join(CIKTI, "RightMaxx.exe")
sys.stdout.reconfigure(encoding="utf-8")
ARAC = dict(s.strip().split("=", 1) for s in open(os.path.join(CIKTI, "araclar.txt"), encoding="utf-8") if "=" in s)
T = tempfile.mkdtemp(prefix="rightmaxxtest_"); ORTAK = os.path.join(T, "ortak"); os.makedirs(ORTAK)
GIZLI = 0x08000000

def kos(*a, **k): return subprocess.run(a, capture_output=True, creationflags=GIZLI, stdin=subprocess.DEVNULL, **k)
def ff(*a): r = kos(ARAC["ffmpeg"], "-v", "error", "-y", *a); assert r.returncode == 0, r.stderr.decode("utf-8", "replace")
def probe(p, alan, akis="v:0"): return kos(ARAC["ffprobe"], "-v", "error", "-select_streams", akis, "-show_entries", alan, "-of", "csv=p=0", p).stdout.decode().strip()
def sure(p): return float(probe(p, "format=duration"))
def boy(p): return tuple(int(x) for x in probe(p, "stream=width,height").splitlines()[0].strip(",").split(",")[:2])

def hazirla():
    o = lambda a: os.path.join(ORTAK, a); font = "C\\:/Windows/Fonts/arial.ttf"
    isler = [
        ("-f", "lavfi", "-i", "color=white:s=800x500", "-vf", f"drawbox=x=0:y=300:w=800:h=200:color=0x2060C0:t=fill,drawtext=fontfile='{font}':text='MERHABA DUNYA 2026':x=60:y=100:fontsize=60:fontcolor=black", "-frames:v", "1", "-update", "1", o("a.png")),
        ("-f", "lavfi", "-i", "testsrc=s=640x360", "-frames:v", "1", "-update", "1", o("b.jpg")),
        ("-f", "lavfi", "-i", "testsrc=s=320x240", "-frames:v", "1", o("c.webp")),
        ("-f", "lavfi", "-i", "testsrc=s=427x241:r=15:d=4", "-f", "lavfi", "-i", "sine=440:d=4", "-c:v", "libx264", "-pix_fmt", "yuv444p", "-c:a", "aac", o("v.mp4")),
        ("-f", "lavfi", "-i", "testsrc2=s=320x240:r=10:d=3", "-c:v", "libx264", "-pix_fmt", "yuv420p", o("w.mp4")),
        ("-f", "lavfi", "-i", "sine=440:d=4", o("s.mp3")), ("-f", "lavfi", "-i", "sine=880:d=3", o("t.wav"))]
    with cf.ThreadPoolExecutor(4) as h: list(h.map(lambda a: ff(*a), isler))
    open(o("v.srt"), "w", encoding="utf-8").write("1\n00:00:00,000 --> 00:00:03,000\nMerhaba şçğ\n")
    ps = "%!PS\n/Helvetica findfont 40 scalefont setfont\n" + "".join(f"72 600 moveto (Sayfa metni {i}) show showpage\n" for i in (1, 2, 3)); open(o("x.ps"), "w").write(ps)
    r = kos(ARAC["gs"], "-q", "-dBATCH", "-dNOPAUSE", "-sDEVICE=pdfwrite", "-sOutputFile=" + o("p.pdf"), o("x.ps")); assert r.returncode == 0; shutil.copy(o("p.pdf"), o("q.pdf"))
    d = lambda ad, s, k="utf-8": open(o(ad), "wb").write(s.encode(k))
    d("m.txt", "çilek\r\nelma\r\n\r\nelma\r\nşeker\tx  \r\n"); d("n.txt", "çilek\r\narmut\r\nşeker\r\n"); d("eski.txt", "ığüşöç\r\n", "cp1254")
    d("j.json", '{"b":[1,2,{"x":"a{b"}],"a":1.50,"bos":{}}'); d("l.json", '[{"ad":"Ayşe; Nur","yas":3.5},{"ad":"Can","il":"İzmir"}]'); d("t.csv", 'ad;yaş\r\n"Ay""şe; N";5\r\nCan;7\r\n')
    d("r.md", "# Başlık\n\nBu **kalın** ve `<kod>`.\n\n- bir\n- iki\n\n|a|b|\n|-|-|\n|1|2|\n"); d("b64.txt", "TWVyaGFiYQ=="); d("k.py", "print(1)\n")
    with zipfile.ZipFile(o("z.zip"), "w") as z: z.writestr("iç/şey.txt", "selam"); z.writestr("m.txt", "arşivdeki")

sayac, kilit = [0], threading.Lock()
class Yer:
    """Her test icin ayri, zor adli klasor."""
    def __init__(s, *dosya):
        with kilit: sayac[0] += 1; n = sayac[0]
        s.ust = os.path.join(T, f"{n}"); s.k = os.path.join(s.ust, "İş & 100% (ö)'s"); os.makedirs(s.k); s.p = [s.koy(d) for d in dosya]
    def koy(s, d):
        h = s / d; os.makedirs(os.path.dirname(h), exist_ok=True)
        if d.endswith("/"): os.makedirs(h, exist_ok=True); return h.rstrip("\\")
        k = os.path.join(ORTAK, os.path.basename(d)); (shutil.copy(k, h) if os.path.exists(k) else open(h, "wb").write(b"icerik " + os.path.basename(d).encode())); return h
    def __truediv__(s, a): return os.path.join(s.k, a.replace("/", "\\"))
    def var(s, a): return os.path.exists(s / a)
    def oku(s, a, k="utf-8"): return open(s / a, "rb").read().decode(k)
    def liste(s): return sorted(os.listdir(s.k))
    def calis(s, eylem, girdi="", pano="", arka=False, p=None, hata=False, **ort):
        with kilit: sayac[0] += 1; n = sayac[0]
        l, g = os.path.join(s.ust, f"liste{n}.txt"), os.path.join(s.ust, f"gunluk{n}.txt"); p = s.p if p is None else p
        open(l, "w", encoding="utf-8", newline="\n").write("\n".join([eylem, "arka" if arka else "secim", s.k] + ([] if arka else p)) + "\n")
        r = kos(EXE, "@" + l, env=dict(dict(os.environ, RIGHTMAXX_DIL=os.environ.get("DIL", "tr")), RIGHTMAXX_TEST=g, RIGHTMAXX_GIRDI=girdi, RIGHTMAXX_PANO=pano, RIGHTMAXX_VERI=os.path.join(s.ust, "veri"), RIGHTMAXX_OZEL=os.path.join(s.ust, "ozel"), **ort), timeout=170)
        s.g = open(g, encoding="utf-8").read() if os.path.exists(g) else ""; assert ("HATA\t" in s.g or r.returncode != 0) == hata, s.g or f"çıkış {r.returncode} {r.stderr[-400:]}"; return s.g

TESTLER, DENENEN = [], set()
def test(*eylemler):
    def d(f):
        for e in eylemler: DENENEN.add(e); TESTLER.append((e, f))
        return f
    return d
def basit(eylem, dosya, kosul, girdi="", pano="", arka=False):
    DENENEN.add(eylem)
    def f(e):
        y = Yer(*dosya); g = y.calis(e, girdi, pano, arka); assert kosul(y, g), f"koşul tutmadı; klasör={y.liste()} günlük={g[:600]}"
    TESTLER.append((eylem, f))

# ---- Kopyala
for e, k in {"yol": lambda y, g: y.p[0] in g and y.p[1] in g, "yol-tirnak": lambda y, g: f'"{y.p[0]}"' in g, "ad": lambda y, g: "PANO\tm.txt\nalt" in g, "ad-uzantisiz": lambda y, g: "PANO\tm\nalt" in g,
             "klasor": lambda y, g: "PANO\t" + y.k + "\n" in g, "yol-unix": lambda y, g: y.p[0].replace("\\", "/") in g, "yol-wsl": lambda y, g: "PANO\t/mnt/c/" in g, "yol-kacis": lambda y, g: y.p[0].replace("\\", "\\\\") in g,
             "yol-url": lambda y, g: "file:///C:/" in g and "100%25" in g, "markdown": lambda y, g: "[m.txt](file:///" in g, "html": lambda y, g: '<a href="file:///' in g, "liste": lambda y, g: "m.txt\t" in g and "klasör" in g, "json": lambda y, g: json.loads(g.split("PANO\t")[1].split("BITTI")[0]) == y.p}.items():
    basit("kopya." + e, ["m.txt", "alt/"], k)
basit("kopya.icerik", ["m.txt"], lambda y, g: "PANO\tçilek" in g); basit("kopya.gorsel", ["a.png"], lambda y, g: "800x500" in g); basit("kopya.base64", ["b64.txt"], lambda y, g: "VFdWeWFHRmlZUT09" in g); basit("kopya.datauri", ["a.png"], lambda y, g: "data:image/png;base64,iVBOR" in g)
basit("kopya.agac", ["m.txt", "alt/n.txt"], lambda y, g: "├── alt\\\n│   └── n.txt\n└── m.txt" in g, arka=True); basit("kopya.klasor-adlari", ["m.txt", "alt/n.txt"], lambda y, g: "alt\nm.txt" in g, arka=True)

# ---- Yeni
A = dict(arka=True)
basit("yeni.tarih-klasor", [], lambda y, g: re.match(r"\d{4}-\d\d-\d\d$", y.liste()[0]), **A); basit("yeni.seri-klasor", [], lambda y, g: len(y.liste()) == 12 and y.var("Gün 01"), "Gün #|12", **A)
basit("yeni.pano-klasorler", [], lambda y, g: y.liste() == ["a-b", "Çay"], pano="Çay\r\na/b\r\n\r\nÇay", **A); basit("yeni.aylar", [], lambda y, g: y.var("2027/01 Ocak") and y.var("2027/12 Aralık"), "2027", **A)
basit("yeni.yol", [], lambda y, g: y.var("x/y/z") and len(y.liste()) == 1, "x\\..\\y/z", **A); basit("yeni.pano-metin", [], lambda y, g: y.liste()[0].endswith(".json"), pano='{"a":1}', **A); basit("yeni.pano-gorsel", [], lambda y, g: y.liste()[0].endswith(".png"), **A)
basit("yeni.bos", [], lambda y, g: y.var("not-.log"), "not?.log", **A)
for u in "txt md html json csv py ps1 bat gitignore readme".split(): basit("yeni.dosya:" + u, [], lambda y, g, u=u: y.var({"gitignore": ".gitignore", "readme": "README.md"}.get(u, "yeni." + u)), **A)
basit("yeni.proje-web", [], lambda y, g: y.var("site/css/stil.css") and "stil.css" in y.oku("site/index.html"), "site", **A); basit("yeni.proje-python", [], lambda y, g: y.var("p/tests/test_main.py"), "p", **A)
basit("yeni.proje-node", [], lambda y, g: json.loads(y.oku("Çöp Kutusu/package.json"))["name"] == "cop-kutusu", "Çöp Kutusu", **A)

# ---- Duzen
@test("duzen.yeni-klasore", "duzen.geri-al")
def _(e):
    y = Yer("m.txt", "alt/n.txt"); y.p[1] = y / "alt"; y.calis("duzen.yeni-klasore", "Yeni"); assert y.liste() == ["Yeni"] and y.var("Yeni/alt/n.txt"); y.calis("duzen.geri-al", arka=True); assert y.liste() == ["alt", "m.txt"], y.liste(); y.calis("duzen.geri-al", arka=True, hata=True)
basit("duzen.kendi-klasorune", ["m.txt", "a.png"], lambda y, g: y.var("m/m.txt") and y.var("a/a.png"))
@test("duzen.uste")
def _(e): y = Yer("alt/m.txt", "m.txt"); k = y.k; y.k = y / "alt"; y.calis(e, p=[y.p[0]]); y.k = k; assert y.liste() == ["alt", "m (2).txt", "m.txt"], y.liste()
@test("duzen.tasi", "duzen.kopyala", "duzen.tasi:masaustu", "duzen.kopyala:masaustu", "duzen.tasi:belgeler", "duzen.tasi:indirilenler")
def _(e):
    y = Yer("m.txt", "alt/n.txt"); y.p[1] = y / "alt"; h = os.path.join(y.ust, "ozel"); os.makedirs(h); open(os.path.join(h, "m.txt"), "w").write("eski"); y.calis(e, h if ":" not in e else ""); assert sorted(os.listdir(h)) == ["alt", "m (2).txt", "m.txt"] and open(os.path.join(h, "m.txt")).read() == "eski" and (len(y.liste()) == 2) == ("kopyala" in e)
@test("duzen.cogalt")
def _(e): y = Yer("m.txt", "v1.2/n.txt"); y.p[1] = y / "v1.2"; y.calis(e); assert y.var("m - kopya.txt") and y.var("v1.2 - kopya/n.txt"), y.liste()
basit("duzen.yedek", ["m.txt"], lambda y, g: len(y.liste()) == 2)
@test("duzen.kisayol")
def _(e): y = Yer("m.txt"); h = os.path.join(y.ust, "ozel"); os.makedirs(h); y.calis(e); assert os.listdir(h) == ["m.lnk"]
@test("duzen.symlink", "duzen.hardlink", "duzen.junction")
def _(e):
    y = Yer("alt/n.txt" if e.endswith("junction") else "m.txt"); h = os.path.join(y.ust, "hedef"); os.makedirs(h); y.calis(e, h, p=[y / "alt"] if e.endswith("junction") else None)
    if e.endswith("symlink"): assert "mklink" in y.g
    elif e.endswith("hardlink"): assert os.path.samefile(os.path.join(h, "m.txt"), y.p[0])
    else: assert os.listdir(os.path.join(h, "alt")) == ["n.txt"]; os.rmdir(os.path.join(h, "alt")); assert y.var("alt/n.txt")
basit("duzen.ture-gore", ["m.txt", "a.png", "z.zip"], lambda y, g: y.var("Belgeler/m.txt") and y.var("Resimler/a.png") and y.var("Arşivler/z.zip"), **A); basit("duzen.uzantiya-gore", ["m.txt", "README"], lambda y, g: y.var("txt/m.txt") and y.var("uzantısız/README"), **A)
basit("duzen.aya-gore", ["m.txt"], lambda y, g: re.match(r"\d{4}-\d\d$", y.liste()[0]), **A); basit("duzen.duzlestir", ["m.txt", "a/m.txt", "a/b/n.txt"], lambda y, g: {"m.txt", "m (2).txt", "n.txt"} <= set(y.liste()), **A)
basit("duzen.bos-klasor-sil", ["a/b/c/", "d/m.txt"], lambda y, g: y.liste() == ["d"], **A)

# ---- Ad
for e, dosya, girdi, son in [("degistir", ["Elma kek.txt"], "elma|Ar$1mut", ["Ar$1mut kek.txt"]), ("regex", ["IMG_12.txt"], r"IMG_(\d+)|foto $1", ["foto 12.txt"]), ("basa", ["a.txt"], "X ", ["X a.txt"]), ("sona", ["v1.2/"], " son", ["v1.2 son"]),
        ("sirala", ["b10.txt", "b2.txt"], "No # *|9", ["No 09 b2.txt", "No 10 b10.txt"]), ("uzanti", ["a.txt"], "md", ["a.md"]), ("kucuk", ["IŞIK İL.TXT"], "", ["ışık il.TXT"]), ("buyuk", ["iyi ılık.txt"], "", ["İYİ ILIK.txt"]), ("baslik", ["iyi gün.txt"], "", ["İyi Gün.txt"]),
        ("altcizgi", ["a b  c.txt"], "", ["a_b_c.txt"]), ("tire", ["a b.txt"], "", ["a-b.txt"]), ("bosluk", ["a_b-c.txt"], "", ["a b c.txt"]), ("ascii", ["Şığ Çöğüş İ.txt"], "", ["Sig Cogus I.txt"]), ("slug", ["Şu Güzel İş!.txt"], "", ["su-guzel-is.txt"]),
        ("temizle", ["Rapor - Kopya (3).txt", "a (1) - Copy.txt"], "", ["Rapor.txt", "a.txt"])]:
    basit("ad." + e, dosya, lambda y, g, son=son: y.liste() == sorted(son), girdi)
basit("ad.tarih", ["m.txt"], lambda y, g: re.match(r"\d{4}-\d\d-\d\d m\.txt$", y.liste()[0])); basit("ad.klasor-adi", ["m.txt"], lambda y, g: y.liste() == ["İş & 100% (ö)'s - m.txt"]); basit("ad.rastgele", ["m.txt"], lambda y, g: re.match(r"[0-9a-f]{12}\.txt$", y.liste()[0]))
@test("ad.exif")
def _(e):
    y = Yer("b.jpg"); j = open(y.p[0], "rb").read(); tiff = b"II*\0\x08\0\0\0\x01\0\x69\x87\x04\0\x01\0\0\0\x1a\0\0\0\0\0\0\0" + b"\x01\0\x03\x90\x02\0\x14\0\0\0\x2c\0\0\0\0\0\0\0" + b"2025:06:07 08:09:10\0"; x = b"Exif\0\0" + tiff
    open(y.p[0], "wb").write(j[:2] + b"\xff\xe1" + (len(x) + 2).to_bytes(2, "big") + x + j[2:]); y.calis(e); assert y.liste() == ["2025-06-07 08.09.10.jpg"], y.liste()

# ---- Ac / Calistir (program acilmaz, komut kaydedilir ve hedefin varligi denetlenir)
AC = lambda y, g: "AC\t" in g
for e in "terminal terminal-yonetici powershell cmd gitbash wsl code yeni-pencere everything".split(): basit("ac." + e, ["alt/"], AC)
for e in "npp notepad tarayici konum yonetici baska-kullanici argumanla".split(): basit("ac." + e, ["k.py"], lambda y, g: "AC\t" in g or "runasuser" in g)
basit("ac.hex", ["m.txt"], lambda y, g: "C3 A7" in g)
@test("ac.hedef")
def _(e): y = Yer("m.txt"); h = os.path.join(y.ust, "ozel"); os.makedirs(h); y.calis("duzen.kisayol"); y.calis(e, p=[os.path.join(h, "m.lnk")]); assert y.p[0] in y.g
basit("calistir.betik", ["k.py"], lambda y, g: "python" in g and y.p[0] in g)
@test('calistir:"C:\\Windows\\notepad.exe" "{dosya}"')
def _(e): y = Yer("m.txt", "n.txt"); y.calis(e); assert y.g.count("AC\t") == 2 and '""' not in y.g

# ---- Resim
for u in "png jpg webp avif bmp gif tiff ico".split(): basit("resim.cevir:" + u, ["a.png", "c.webp"], lambda y, g, u=u: all(os.path.getsize(y / (a + "." + u)) > 100 for a in ("a", "c")) and boy(y / ("a (2).png" if u == "png" else "a." + u))[0] >= 16)
for a, b in [("%75", (600, 375)), ("%50", (400, 250)), ("%25", (200, 125)), ("3840", (800, 500)), ("1920", (800, 500)), ("1280", (800, 500)), ("800", (800, 500)), ("256", (256, 160))]: basit("resim.boyut:" + a, ["a.png"], lambda y, g, a=a, b=b: boy(y / f"a {a.replace('%', 'yüzde')}.png") == b)
basit("resim.boyut", ["a.png"], lambda y, g: boy(y / "a 300x200.png") == (300, 200), "300x200")
for a, b in [("90", (500, 800)), ("270", (500, 800)), ("180", (800, 500)), ("yatay", (800, 500)), ("dikey", (800, 500))]: basit("resim.dondur:" + a, ["a.png"], lambda y, g, b=b: boy(y / "a döndürülmüş.png") == b)
for a, b in [("1x1", (500, 500)), ("16x9", (800, 450)), ("9x16", (281, 500)), ("4x5", (400, 500))]: basit("resim.kirp:" + a, ["a.png"], lambda y, g, a=a, b=b: boy(y / f"a {a}.png") == b)
basit("resim.kenar-kirp", ["a.png"], lambda y, g: boy(y / "a kırpılmış.png")[1] < 420); basit("resim.kareye-tamamla", ["a.png"], lambda y, g: boy(y / "a kare.png") == (800, 800))
for a in "gri sepya negatif parlak kontrast bulanik".split(): basit("resim.efekt:" + a, ["b.jpg"], lambda y, g, a=a: boy(y / f"b {a}.jpg") == (640, 360))
for e, a in [("yuvarla", "b yuvarlak.png"), ("cerceve", "b çerçeveli.jpg"), ("saydam", "b saydam.png"), ("filigran", "b filigranlı.jpg"), ("exif-sil", "b temiz.jpg"), ("sikistir:80", "b sıkışık.jpg"), ("sikistir:60", "b sıkışık.jpg")]: basit("resim." + e, ["b.jpg"], lambda y, g, a=a: boy(y / a)[0] >= 640)
basit("resim.hedef-boyut", ["b.jpg"], lambda y, g: os.path.getsize(y / "b küçük.jpg") <= 10240, "10"); basit("resim.birlestir:yatay", ["a.png", "b.jpg"], lambda y, g: boy(y / "Birleşik.png") == (1216, 360)); basit("resim.birlestir:dikey", ["a.png", "b.jpg"], lambda y, g: boy(y / "Birleşik.png")[0] == 640); basit("resim.birlestir:izgara", ["a.png", "b.jpg", "c.webp"], lambda y, g: boy(y / "Birleşik.png") == (1236, 1236))
@test("resim.pdf")
def _(e): y = Yer("a.png", "b.jpg"); y.calis(e); p = [a for a in y.liste() if a.endswith(".pdf")][0]; y.calis("pdf.bilgi", p=[y / p]); assert "2 sayfa" in y.g, y.g; y.calis("pdf.ocr", p=[y / p]); assert "MERHABA" in y.oku(p[:-4] + " ocr.txt").upper()
basit("resim.gif", ["a.png", "b.jpg"], lambda y, g: os.path.getsize(y / "Animasyon.gif") > 1000, "300"); basit("resim.favicon", ["a.png"], lambda y, g: len(os.listdir(y / "favicon")) == 8); basit("resim.ocr", ["a.png"], lambda y, g: "MERHABA" in g.upper()); basit("resim.ocr-txt", ["a.png"], lambda y, g: "2026" in y.oku("a.txt"))
basit("resim.renkler", ["a.png"], lambda y, g: "#FEFEFE" in g or "#FFFFFF" in g); basit("resim.bilgi", ["b.jpg", "c.webp"], lambda y, g: "640 x 360" in g and "16:9" in g); basit("resim.duvar", ["a.png"], lambda y, g: "SISTEM\tduvar" in g)

# ---- Video ve ses
for a, u in [("mp4", "v (2).mp4"), ("h265", "v h265.mp4"), ("webm", "v.webm"), ("mkv", "v.mkv"), ("gif", "v.gif")]: basit("video.cevir:" + a, ["v.mp4"], lambda y, g, u=u: abs(sure(y / u) - 4) < .5)
for a in ("26", "30", "35"): basit("video.sikistir:" + a, ["v.mp4"], lambda y, g: boy(y / "v sıkışık.mp4") == (426, 240))
for a in ("16", "25"): basit("video.hedef:" + a, ["v.mp4"], lambda y, g, a=a: 0 < os.path.getsize(y / f"v {a}MB.mp4") < int(a) << 20)
basit("video.hedef", ["v.mp4", "w.mp4"], lambda y, g: 0 < os.path.getsize(y / "v 1MB.mp4") < 1 << 20 and y.var("w 1MB.mp4"), "1")
for a in ("1080", "720", "480"): basit("video.boyut:" + a, ["v.mp4"], lambda y, g, a=a: boy(y / f"v {a}p.mp4")[1] == int(a))
basit("video.dikey", ["v.mp4"], lambda y, g: boy(y / "v dikey.mp4")[0] < 140)
for a in ("0.5", "1.5", "2", "4"): basit("video.hiz:" + a, ["v.mp4", "w.mp4"], lambda y, g, a=a: abs(sure(y / f"v {a}x.mp4") - 4 / float(a)) < .5 and y.var(f"w {a}x.mp4"))
for a in ("90", "270", "180"): basit("video.dondur:" + a, ["v.mp4"], lambda y, g, a=a: boy(y / "v döndürülmüş.mp4") == ((426, 240) if a == "180" else (240, 426)))
basit("video.kes", ["v.mp4"], lambda y, g: abs(sure(y / "v kesit.mp4") - 2) < .3, "0:01|0:03"); basit("video.birlestir", ["v.mp4", "w.mp4"], lambda y, g: abs(sure(y / "Birleşik.mp4") - 7) < .5); basit("video.bol", ["v.mp4"], lambda y, g: abs(sure(y / "v parça 2.mp4") - 2) < .4, "2"); basit("video.ters", ["w.mp4"], lambda y, g: abs(sure(y / "w ters.mp4") - 3) < .4)
basit("video.ses:mp3", ["v.mp4"], lambda y, g: abs(sure(y / "v.mp3") - 4) < .3); basit("video.ses:wav", ["v.mp4"], lambda y, g: abs(sure(y / "v.wav") - 4) < .3); basit("video.sessiz", ["v.mp4"], lambda y, g: probe(y / "v sessiz.mp4", "stream=index", "a") == ""); basit("video.ses-esitle", ["v.mp4"], lambda y, g: y.var("v eşit.mp4"))
basit("video.kare", ["v.mp4"], lambda y, g: boy(y / "v kapak.jpg") == (427, 241)); basit("video.kareler", ["v.mp4"], lambda y, g: len(os.listdir(y / "v kareler")) == 4); basit("video.tablo", ["v.mp4"], lambda y, g: boy(y / "v önizleme.jpg")[0] > 1200); basit("medya.bilgi", ["v.mp4", "s.mp3"], lambda y, g: "h264" in g and "00:00:04" in g)
@test("video.altyazi")
def _(e): y = Yer("v.mp4", "v.srt"); y.calis(e, p=[y.p[0]]); assert y.var("v altyazılı.mp4")
for a in "mp3 mp3k wav flac m4a ogg opus".split(): basit("ses.cevir:" + a, ["t.wav"], lambda y, g, a=a: abs(sure(y / ("t (2).wav" if a == "wav" else "t." + a.replace("mp3k", "mp3"))) - 3) < .3)
basit("ses.kes", ["s.mp3"], lambda y, g: abs(sure(y / "s kesit.mp3") - 3) < .3, "1"); basit("ses.birlestir", ["s.mp3", "t.wav"], lambda y, g: abs(sure(y / "Birleşik.mp3") - 7) < .3); basit("ses.mono", ["s.mp3"], lambda y, g: probe(y / "s mono.mp3", "stream=channels", "a").strip(",") == "1"); basit("ses.hiz:1.5", ["t.wav"], lambda y, g: abs(sure(y / "t 1.5x.wav") - 2) < .3)
for e, a in [("esitle", "eşit"), ("yukselt", "yüksek"), ("sessizlik", "kırpılmış"), ("gecis", "geçişli")]: basit("ses." + e, ["s.mp3", "t.wav"], lambda y, g, a=a: sure(y / f"s {a}.mp3") > 3 and y.var(f"t {a}.wav"))

# ---- PDF
basit("pdf.birlestir", ["p.pdf", "q.pdf"], lambda y, g: y.var("Birleşik.pdf") and "6 sayfa" in y.calis("pdf.bilgi", p=[y / "Birleşik.pdf"])); basit("pdf.ayir", ["p.pdf"], lambda y, g: sorted(os.listdir(y / "p sayfalar")) == ["Sayfa 01.pdf", "Sayfa 02.pdf", "Sayfa 03.pdf"])
basit("pdf.aralik", ["p.pdf"], lambda y, g: "2 sayfa" in y.calis("pdf.bilgi", p=[y / "p s1_3.pdf"]), "1,3"); basit("pdf.gri", ["p.pdf"], lambda y, g: y.var("p gri.pdf")); basit("pdf.bilgi", ["p.pdf"], lambda y, g: "3 sayfa" in g)
for a in ("png", "jpg"): basit("pdf.resim:" + a, ["p.pdf"], lambda y, g, a=a: len(os.listdir(y / ("p " + a))) == 3)
basit("pdf.metin", ["p.pdf"], lambda y, g: "Sayfa metni 3" in y.oku("p.txt")); basit("pdf.ocr", ["p.pdf"], lambda y, g: "Sayfa 3" in y.oku("p ocr.txt") and "metni" in y.oku("p ocr.txt"))
@test("pdf.sikistir:ebook", "pdf.sikistir:screen")
def _(e):
    y = Yer("a.png"); r = y.koy("buyuk.bmp"); ff("-f", "lavfi", "-i", "testsrc2=s=2400x1600,noise=alls=40", "-frames:v", "1", "-update", "1", r); y.calis("resim.pdf", p=[r]); p = y / "buyuk.pdf"; k = os.path.join(y.ust, "k.pdf"); shutil.copy(p, k); q = os.path.join(y.ust, "q.pdf"); kos(ARAC["gs"], "-q", "-dBATCH", "-dNOPAUSE", "-sDEVICE=pdfwrite", "-dFIXEDMEDIA", "-dPDFFitPage", "-dDEVICEWIDTHPOINTS=600", "-dDEVICEHEIGHTPOINTS=400", "-sOutputFile=" + q, k); shutil.copy(q, p); y.calis(e, p=[p]); assert os.path.getsize(y / "buyuk sıkışık.pdf") < os.path.getsize(p)
@test("pdf.parola", "pdf.parola-kaldir")
def _(e): y = Yer("p.pdf"); y.calis("pdf.parola", "gizli1|gizli1"); q = y / "p parolalı.pdf"; y.calis("pdf.metin", p=[q], hata=True); y.calis("pdf.parola-kaldir", "yanlis", p=[q], hata=True); y.calis("pdf.parola-kaldir", "gizli1", p=[q]); y.calis("pdf.metin", p=[y / "p parolalı parolasız.pdf"])

# ---- Metin
M = lambda e, d, son, girdi="", k="utf-8": basit("metin." + e, [d], lambda y, g: open(y / d, "rb").read() == son.encode(k), girdi)
M("kod:utf8", "eski.txt", "ığüşöç\r\n"); M("kod:utf8bom", "eski.txt", "\ufeffığüşöç\r\n"); M("kod:1254", "n.txt", "çilek\r\narmut\r\nşeker\r\n", k="cp1254"); M("satir:lf", "n.txt", "çilek\narmut\nşeker\n"); M("satir:crlf", "r.md", open(__file__, encoding="utf-8").read()[0:0] + "# Başlık\r\n\r\nBu **kalın** ve `<kod>`.\r\n\r\n- bir\r\n- iki\r\n\r\n|a|b|\r\n|-|-|\r\n|1|2|\r\n")
M("sekme", "m.txt", "çilek\r\nelma\r\n\r\nelma\r\nşeker    x  \r\n"); M("sirala", "n.txt", "armut\r\nçilek\r\nşeker\r\n"); M("sirala-ters", "n.txt", "şeker\r\nçilek\r\narmut\r\n"); M("tekil", "m.txt", "çilek\r\nelma\r\n\r\nşeker\tx  \r\n"); M("bos-sil", "m.txt", "çilek\r\nelma\r\nelma\r\nşeker\tx  \r\n"); M("kirp", "m.txt", "çilek\r\nelma\r\n\r\nelma\r\nşeker\tx\r\n"); M("ters", "n.txt", "şeker\r\narmut\r\nçilek\r\n"); M("numara", "n.txt", "1  çilek\r\n2  armut\r\n3  şeker\r\n"); M("degistir", "n.txt", "çilek\r\nayva\r\nşeker\r\n", "armut|ayva")
M("json-guzel", "j.json", '{\n  "b": [\n    1,\n    2,\n    {\n      "x": "a{b"\n    }\n  ],\n  "a": 1.50,\n  "bos": {}\n}\n'); M("json-kucult", "j.json", '{"b":[1,2,{"x":"a{b"}],"a":1.50,"bos":{}}')
basit("metin.ara", ["m.txt"], lambda y, g: "m.txt:2: elma" in g and "(2 satır)" in g, "ELMA"); basit("metin.istatistik", ["m.txt", "eski.txt"], lambda y, g: "Satır            : 5" in g and "1254" in g); basit("metin.birlestir", ["m.txt", "eski.txt"], lambda y, g: "ığüşöç" in y.oku("Birleşik.txt")); basit("metin.bol", ["m.txt"], lambda y, g: y.oku("m parça 3.txt") == "şeker\tx  \r\n", "2")
basit("metin.fark", ["m.txt", "n.txt"], lambda y, g: "+ armut" in g and "- elma" in g); basit("metin.json-dogrula", ["j.json"], lambda y, g: "Geçerli JSON" in g); basit("metin.json-csv", ["l.json"], lambda y, g: y.oku("l.csv", "utf-8-sig") == 'ad;yas;il\r\n"Ayşe; Nur";3.5;\r\nCan;;İzmir\r\n'); basit("metin.csv-json", ["t.csv"], lambda y, g: json.loads(y.oku("t.json")) == [{"ad": 'Ay"şe; N', "yaş": "5"}, {"ad": "Can", "yaş": "7"}])
basit("metin.md-html", ["r.md"], lambda y, g: all(x in y.oku("r.html") for x in ("<h1>Başlık</h1>", "<strong>kalın</strong>", "<code>&lt;kod&gt;</code>", "<li>iki</li>", "<th>a</th>", "<td>2</td>"))); basit("metin.base64-coz", ["b64.txt"], lambda y, g: y.oku("b64 çözülmüş.txt") == "Merhaba")

# ---- Arsiv
basit("arsiv.cikar-buraya", ["z.zip", "m.txt"][:1], lambda y, g: y.oku("iç/şey.txt") == "selam"); basit("arsiv.cikar", ["z.zip"], lambda y, g: y.var("z/iç/şey.txt")); basit("arsiv.liste", ["z.zip"], lambda y, g: "şey.txt" in g); basit("arsiv.sina", ["z.zip"], lambda y, g: "Sağlam" in g); basit("arsiv.cikar-sil", ["z.zip"], lambda y, g: y.liste() == ["z"])
@test("arsiv.cikar-sec")
def _(e): y = Yer("z.zip"); h = os.path.join(y.ust, "h"); y.calis(e, h); assert os.path.exists(os.path.join(h, "m.txt"))
@test("sikistir:zip", "sikistir:7z", "sikistir:targz")
def _(e): y = Yer("m.txt", "alt/n.txt"); y.p[1] = y / "alt"; y.calis(e); a = [x for x in y.liste() if x.endswith((".zip", ".7z", ".gz"))]; assert len(a) == 1, y.liste(); y.calis("arsiv.cikar", p=[y / a[0]]); k = [x for x in y.liste() if x not in ("alt", "m.txt", a[0])][0]; assert y.oku(k + "/alt/n.txt") == y.oku("alt/n.txt") and y.var(k + "/m.txt")
basit("sikistir.ayri", ["m.txt", "@n.txt"], lambda y, g: y.var("m.zip") and y.var("@n.zip")); basit("sikistir.tarihli", ["m.txt"], lambda y, g: re.match(r"m \d{4}-.*\.zip$", [x for x in y.liste() if x != "m.txt"][0])); basit("sikistir.parcali", ["m.txt"], lambda y, g: y.var("m.7z.001") and os.path.getsize(y / "m.7z.001") > 0, "1")
@test("sikistir.parola", "arsiv.cikar-parola")
def _(e): y = Yer("m.txt"); y.calis("sikistir.parola", "şif re|şif re"); a = [y / "m.7z"]; y.calis("arsiv.cikar", p=a, hata=True); y.calis("arsiv.cikar-parola", "yanlış", p=a, hata=True); y.calis("arsiv.cikar-parola", "şif re", p=a); assert any(os.path.exists(y / f"{k}/m.txt") for k in y.liste())

# ---- Guvenlik
import hashlib
for t, f in [("SHA256", "sha256"), ("MD5", "md5"), ("SHA1", "sha1"), ("SHA512", "sha512")]: basit("guvenlik.ozet:" + t, ["m.txt"], lambda y, g, f=f: hashlib.new(f, open(y.p[0], "rb").read()).hexdigest() in g)
basit("guvenlik.ozetler", ["m.txt"], lambda y, g: "SHA512" in g); basit("guvenlik.ozet-dosya", ["m.txt"], lambda y, g: y.oku("m.txt.sha256").endswith("  m.txt\n")); basit("guvenlik.karsilastir", ["m.txt", "n.txt"], lambda y, g: "FARKLI" in g)
@test("guvenlik.dogrula")
def _(e): y = Yer("m.txt"); h = hashlib.md5(open(y.p[0], "rb").read()).hexdigest(); assert "Eşleşiyor" in y.calis(e, pano="MD5: " + h.upper()); assert "EŞLEŞMİYOR" in y.calis(e, pano="0" * 64)
@test("guvenlik.sifrele", "guvenlik.coz")
def _(e):
    y = Yer("a.png", "bos.txt"); open(y.p[1], "wb").close(); ozgun = open(y.p[0], "rb").read(); y.calis("guvenlik.sifrele", "pş1|pş1"); s = [y / "a.png.sifreli", y / "bos.txt.sifreli"]; assert ozgun[:50] not in open(s[0], "rb").read(); y.calis("guvenlik.coz", "yanlış", p=s, hata=True); assert not y.var("a (2).png")
    y.calis("guvenlik.coz", "pş1", p=s); assert open(y / "a (2).png", "rb").read() == ozgun and os.path.getsize(y / "bos (2).txt") == 0; b = bytearray(open(s[0], "rb").read()); b[100] ^= 1; open(s[0], "wb").write(b); y.calis("guvenlik.coz", "pş1", p=s[:1], hata=True)
basit("guvenlik.guvenli-sil", ["m.txt", "a.png"], lambda y, g: "ONAY" in g and y.liste() == []); basit("guvenlik.tara", ["m.txt"], lambda y, g: "MpCmdRun" in g); basit("guvenlik.virustotal", ["m.txt"], lambda y, g: "/gui/file/" in g and "m.txt" not in g.split("AC\t")[1])
@test("guvenlik.engel-kaldir")
def _(e): y = Yer("m.txt"); z = y.p[0] + ":Zone.Identifier"; open(z, "w").write("[ZoneTransfer]\nZoneId=3"); y.calis(e); assert not os.path.exists(z); y.calis(e)
@test("guvenlik.imza")
def _(e): y = Yer("m.txt"); y.calis(e, p=[r"C:\Windows\explorer.exe"]); assert "Valid" in y.g and "Microsoft" in y.g, y.g

# ---- Oznitelik
@test("oznitelik.gizli", "oznitelik.salt")
def _(e): y = Yer("m.txt", "alt/"); b = 2 if e.endswith("gizli") else 1; a = lambda: [bool(os.stat(p).st_file_attributes & b) for p in y.p]; y.calis(e); assert a() == [True, True]; y.calis(e); assert a() == [False, False]
@test("oznitelik.salt-kaldir")
def _(e): y = Yer("alt/m.txt"); os.chmod(y.p[0], 0o444); y.calis(e, p=[y / "alt"]); assert os.access(y.p[0], os.W_OK)
@test("oznitelik.simdi", "oznitelik.tarih", "oznitelik.esitle")
def _(e):
    import time; y = Yer("m.txt", "alt/"); os.utime(y.p[0], (1e9, 1e9)); y.calis(e, "05.03.2020 10:30" if e.endswith("tarih") else ""); s = os.stat(y.p[0]); y2 = time.localtime(s.st_mtime)
    assert (e.endswith("simdi") and time.time() - s.st_mtime < 60) or (e.endswith("tarih") and y2[:5] == (2020, 3, 5, 10, 30)) or (e.endswith("esitle") and abs(s.st_birthtime - 1e9) < 2), y2
basit("oznitelik.izin", ["m.txt"], lambda y, g: ":(" in g)
@test("oznitelik.sahiplik", "oznitelik.izin-sifirla")
def _(e): y = Yer("m.txt"); d = y.ust + "\\sade"; os.makedirs(d); y.calis(e, p=[d]); assert "ONAY" in y.g and "[yonetici]" in y.g and "icacls" in y.g; y.calis(e, p=[r"C:\Windows\System32"], hata=True); y.calis(e, p=["C:\\"], hata=True)

# ---- Analiz
AG = ["m.txt", "alt/m.txt", "alt/k.py", "bos/", "node_modules/k.py"]
for e, k in {"boyut": "Toplam: ", "klasorler": "alt", "buyukler": "alt\\m.txt", "uzantilar": ".py", "son": "alt\\k.py", "yinelenen": "2 grup", "bos": "klasör  bos", "uzun-yol": "bulunamadı", "kod": "1 dosya", "ara": "alt\\m.txt:2: elma"}.items(): basit("analiz." + e, AG, lambda y, g, k=k: k in g, "elma" if e == "ara" else "", **A)
for a, k in [("csv", "Dosya listesi.csv"), ("html", "Dosya listesi.html"), ("agac", "Klasör ağacı.txt")]: basit("analiz.liste:" + a, AG, lambda y, g, k=k: "k.py" in y.oku(k), **A)
@test("analiz.klasor-fark")
def _(e): y = Yer("a/m.txt", "b/m.txt", "a/n.txt", "b/k.py", "a/x.txt", "b/x.txt"); open(y / "b/x.txt", "w").write("ba$ka"); y.calis(e, p=[y / "a", y / "b"]); assert "(1)\n    n.txt" in y.g and "(1)\n    k.py" in y.g and "farklı (1)\n    x.txt" in y.g, y.g
@test("analiz.kilit")
def _(e):
    y = Yer("m.txt")
    with open(y.p[0]): y.calis(e); assert str(os.getpid()) in y.g, y.g

# ---- Git
def depo():
    y = Yer("m.txt"); y.p = [y.p[0]]; g = lambda *a: kos(ARAC["git"], "-c", "user.name=t", "-c", "user.email=t@t", *a, cwd=y.k)
    g("init", "-b", "ana"); g("config", "user.name", "Test"); g("config", "user.email", "t@example.com"); g("add", "-A"); g("commit", "-m", "ilk şey"); y.git = lambda *a: g(*a).stdout.decode("utf-8", "replace").strip(); return y
@test("git.durum", "git.fark", "git.gecmis", "git.dosya-gecmis", "git.blame", "git.dallar")
def _(e): y = depo(); open(y / "m.txt", "ab").write("yeni şey\n".encode()); y.calis(e); assert {"durum": "m.txt", "fark": "+yeni şey", "gecmis": "ilk şey", "dosya-gecmis": "ilk şey", "blame": "çilek", "dallar": "ana"}[e[4:]] in y.g, y.g
@test("git.kaydet", "git.geri")
def _(e): y = depo(); y.koy("n.txt"); y.calis("git.kaydet", 'mesaj "tırnak" & $x'); assert y.git("log", "-1", "--pretty=%s") == 'mesaj "tırnak" & $x' and y.git("status", "--short") == ""; y.calis("git.geri"); assert y.git("log", "-1", "--pretty=%s") == "ilk şey" and y.var("n.txt")
@test("git.dal")
def _(e): y = depo(); y.calis(e, "yeni/dal"); assert y.git("branch", "--show-current") == "yeni/dal"; y.calis(e, "--orphan", hata=True)
@test("git.stash", "git.stash-pop")
def _(e): y = depo(); y.koy("n.txt"); y.calis("git.stash"); assert not y.var("n.txt"); y.calis("git.stash-pop"); assert y.var("n.txt")
@test("git.gonder", "git.cek")
def _(e):
    y = depo(); u = y.ust + "\\uzak.git"; y.calis("git.gonder", hata=True); kos(ARAC["git"], "init", "--bare", "-b", "ana", u); y.git("remote", "add", "origin", u); y.calis("git.gonder"); assert "ONAY" in y.g and b"ilk" in kos(ARAC["git"], "log", "--oneline", cwd=u).stdout; y.calis("git.cek")
@test("git.yoksay")
def _(e): y = depo(); y.koy("alt/n.txt"); y.calis(e, p=[y / "alt"]); y.calis(e, p=[y / "alt"]); assert y.oku(".gitignore") == "/alt/\n"
@test("git.uzak")
def _(e): y = depo(); y.git("remote", "add", "origin", "git@github.com:a/b.git"); y.calis(e); assert "AC\thttps://github.com/a/b " in y.g, y.g
basit("git.baslat", [], lambda y, g: y.var(".git"), **A)
@test("git.klonla")
def _(e): y = Yer(); y.calis(e, pano="https://example.com/a.git", arka=True); y.calis(e, pano="--upload-pack=calc", arka=True, hata=True)
for a in ["npm install", "npm start", "npm run dev", "npm run build", "python -m venv .venv", "python -m pip install -r requirements.txt", "docker compose up", "docker compose down"]: basit("gelistir:" + a, [], lambda y, g, a=a: "/k " + a in g, **A)
basit("gelistir.sunucu:yerel", [], lambda y, g: "--bind 127.0.0.1" in g and "http://localhost:" in g, **A); basit("gelistir.sunucu:ag", [], lambda y, g: "ONAY" in g and "PANO\thttp://" in g, **A); basit("gelistir.node-modules", AG, lambda y, g: "ONAY" in g and not y.var("node_modules") and y.var("alt/k.py"), **A)
basit("gelistir.artik", ["p/x.csproj", "p/bin/a.dll", "q/bin/onemli.txt", "p/__pycache__/x"], lambda y, g: not y.var("p/bin") and not y.var("p/__pycache__") and y.var("q/bin/onemli.txt"), **A)

# ---- Sistem (durum degistiren hicbir sey calismaz)
for e in "gizli uzanti tema simgeler dns cop explorer".split(): basit("sistem." + e, [], lambda y, g: "SISTEM\t" in g, **A)
for e in "ortam tanri menu".split(): basit("sistem." + e, [], AC, **A)
for e, k in [("ip", "PANO\t"), ("ag", "DNS"), ("disk", "C:\\"), ("ozet", "Windows")]: basit("sistem." + e, [], lambda y, g, k=k: k in g, **A)
@test("sistem.temp")
def _(e): y = Yer("m.txt", "n.txt"); y.calis("oznitelik.tarih", "05.03.2020 10:30", p=y.p[:1]); g = y.calis(e, arka=True, TMP=y.k, TEMP=y.k); assert "ONAY\t1 eski" in g and "SISTEM\ttemp" in g and len(y.liste()) == 2, g
@test("sistem.wifi")
def _(e):
    y = Yer()
    try: y.calis(e, arka=True); assert "RAPOR" in y.g
    except AssertionError: y.calis(e, arka=True, hata=True)  # Wi-Fi karti olmayan makinede anlasilir hata
for a in "kilit ekran uyku sureli iptal yeniden kapat".split(): basit("sistem.guc:" + a, [], lambda y, g, a=a: ("SISTEM\t" in g or "AC\tshutdown" in g) and ("ONAY" in g) == (a in ("yeniden", "kapat")), **A)

# ---- Genel
@test("geçersiz.eylem")
def _(e): Yer("m.txt").calis(e, hata=True)

if __name__ == "__main__":
    sys.modules["test_motor"] = sys.modules["__main__"]; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import test_ek
    menu = [s.split(" | ")[1].strip() for s in open(os.path.join(KOK, "menu.txt"), encoding="utf-8") if " | " in s and not s.startswith("#")]; menu = {e for e in menu if e and e != ">"}
    for e in menu:
        if e.startswith("sistem.ac:"): basit(e, [], AC, **A)
    sira = os.environ.get("PARCA", "0/1").split("/"); ofis_mi = lambda t: t[0] in ("ofis.pdf", "ofis.html", "ofis.csv", "ofis.birlestir", "ofis.slayt", "ofis.yeni-bicim")
    secili = [t for t in TESTLER if len(sys.argv) < 2 or t[0].split(".")[0].split(":")[0] in sys.argv[1:]]
    if sira[0] == "ofis": secili = [t for t in secili if ofis_mi(t)]
    else: secili = [t for i, t in enumerate(t for t in secili if not ofis_mi(t)) if i % int(sira[1]) == int(sira[0])]; hatalar = []
    try:
        hazirla(); test_ek.hazirla_ek()
        def bir(t):
            try: t[1](t[0]); return None
            except Exception as h: return t[0], f"{type(h).__name__}: {str(h)[:700]}"
        with cf.ThreadPoolExecutor(4) as h: hatalar = [r for r in h.map(bir, secili) if r]
    finally: shutil.rmtree(T, ignore_errors=True)
    for e, h in hatalar: print(f"  HATA {e}\n       {h}")
    if len(sys.argv) < 2 or "kapsam" in sys.argv:
        eksik = menu - DENENEN; motor = set(kos(EXE, "--eylemler").stdout.decode("utf-8", "replace").split()); yok = {e for e in menu if e.split(":")[0] not in motor}; acikta = motor - {e.split(":")[0] for e in menu} - {"calistir"}
        print(f"Menüde {len(menu)} farklı eylem | testsiz: {sorted(eksik)} | motorda yok: {sorted(yok)} | menüde yok: {sorted(acikta)}"); hatalar += list(eksik | yok | acikta)
    print(f"{len(secili)} test, {len(hatalar)} sorun"); sys.exit(bool(hatalar))
