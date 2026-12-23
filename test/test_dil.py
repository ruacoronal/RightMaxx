"""Dil denetimi. Kaynak: Turkce kalan metin, karsiligi olmayan anahtar. Calisma: butun araclar Ingilizce kipte
calistirilir, gunluklerinde Turkce anahtar aranir. Kullanim: python test_dil.py [kaynak | calis] (PARCA=0/3 ...)"""
import glob, os, re, sys
KOK = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); sys.stdout.reconfigure(encoding="utf-8"); TR = re.compile("[çğıöşüÇĞİÖŞÜ]")
tablo = lambda a: dict(l.split("\t") for l in open(os.path.join(KOK, "dil", a), encoding="utf-8").read().splitlines())
MOTOR, MENU = tablo("motor-en.txt"), tablo("menu-en.txt")
def kaynak():
    h = []; m = open(os.path.join(KOK, "menu.txt"), encoding="utf-8").read()
    for l in m.split("\n"):
        t = l.strip()
        if not t or t[0] in "#@" or t.startswith("---"): continue
        b = t[3:].strip() if t.startswith("===") else t.split(" |")[0].strip()
        if b not in MENU and TR.search(b) and b != "Türkçe": h.append("menü çevrilmemiş: " + b)
    R = re.compile(r'''//[^\n]*|/\*.*?\*/|'(?:\\.|[^'\\])+'|@"(?:""|[^"])*"|"(?:\\.|[^"\\\n])*"''', re.S)
    for p in glob.glob(os.path.join(KOK, "motor", "*.cs")):
        s = open(p, encoding="utf-8").read()
        for x in R.finditer(s):
            t = x.group()
            if t[0] != '"': continue
            sar = s[:x.start()].endswith("Dil.T(")
            if sar and t[1:-1] not in MOTOR: h.append(f"karşılığı yok: {os.path.basename(p)} {t}")
            if not sar and TR.search(t) and t[1:-1].split("|")[-1] not in MOTOR: h.append(f"sarılmamış: {os.path.basename(p)} {t[:90]}")
    for a, b in list(MOTOR.items()) + list(MENU.items()):
        if TR.search(b): h.append("İngilizcede Türkçe harf: " + b)
        if [a.count(x) for x in ("\\n", "$", "|")] != [b.count(x) for x in ("\\n", "$", "|")] and "adresine gönderilsin" not in a: h.append(f"biçim farkı: {a} => {b}")
    return h
def calis():
    os.environ["DIL"] = "en"; sys.path.insert(0, os.path.join(KOK, "test")); import concurrent.futures as cf, test_motor as M; sys.modules["test_motor"] = M; import test_ek
    gun = []; asil = M.Yer.calis
    def calis2(s, e, *a, **k):
        try: return asil(s, e, *a, **k)
        finally: gun.append((e, getattr(s, "g", ""), os.listdir(s.k)))
    M.Yer.calis = calis2; i, n = map(int, os.environ.get("PARCA", "0/1").split("/")); M.hazirla(); test_ek.hazirla_ek()
    def tek(t):
        try: t[1](t[0])
        except Exception: pass  # testler Turkce sonuc bekler; burada yalnizca gunluge bakilir
    gorulen = set(); L = [t for t in M.TESTLER if t[0] not in ("ofis.pdf", "ofis.html", "ofis.csv", "ofis.birlestir", "ofis.slayt", "ofis.yeni-bicim") and not t[0].startswith("sistem.dil:") and not (t[0] in gorulen or gorulen.add(t[0]))]
    with cf.ThreadPoolExecutor(6) as p: list(p.map(tek, [t for x, t in enumerate(L) if x % n == i]))
    ac = lambda s: s.replace("\\r", "\r").replace("\\n", "\n").replace('\\"', '"').replace("\\\\", "\\"); A = [ac(a).strip() for a, b in MOTOR.items() if a != b and len(a.strip()) > 5 and TR.search(a)]; h = set()
    if os.environ.get("DOKUM"): open(os.environ["DOKUM"], "w", encoding="utf-8").write("\n".join(f"{e} § " + g.replace("\r", "").replace("\n", " ⏎ ")[:330] + " § " + ", ".join(l)[:120] for e, g, l in gun))
    for e, g, l in gun:
        if e in ("sistem.programlar", "sistem.baslangic", "sistem.islemler"): continue  # baska programlarin kendi adlari
        for a in A:
            if a in g or any(a in x for x in l): h.add(f"{e}: {a}")
    print(len(gun), "çalıştırma"); return sorted(h)
if __name__ == "__main__":
    h = (kaynak() if "calis" not in sys.argv else []) + (calis() if "kaynak" not in sys.argv else [])
    print("\n".join(h)); print("SONUÇ:", "TAMAM" if not h else f"{len(h)} SORUN"); sys.exit(bool(h))
