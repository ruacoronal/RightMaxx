"""Ek araclarin testleri; test_motor.py tarafindan yuklenir."""
import base64, ctypes, json, os, re, struct, zipfile, time
from test_motor import *
import test_motor as M

def h(ad, *a): ff(*a, os.path.join(ORTAK, ad))
def hazirla_ek():
    o = lambda a: os.path.join(ORTAK, a)
    with cf.ThreadPoolExecutor(4) as p:
        list(p.map(lambda a: h(*a), [
            ("sahne.mp4", "-f", "lavfi", "-i", "color=red:s=320x240:d=1:r=10[a];color=blue:s=320x240:d=1:r=10[b];[a][b]concat", "-c:v", "libx264", "-pix_fmt", "yuv420p"),
            ("kutu.mp4", "-f", "lavfi", "-i", "testsrc=s=320x240:r=10:d=2,pad=320:400:0:80", "-c:v", "libx264", "-pix_fmt", "yuv420p"),
            ("bosluk.wav", "-f", "lavfi", "-i", "sine=440:d=1[a];anullsrc=r=44100:cl=mono,atrim=0:1.2[b];sine=600:d=1[c];[a][b][c]concat=n=3:v=0:a=1"),
            ("cift.wav", "-f", "lavfi", "-i", "sine=440:d=2[a];sine=600:d=2[b];[a][b]join=inputs=2:channel_layout=stereo"),
            ("kapakli.mp3", "-i", o("s.mp3"), "-i", o("b.jpg"), "-map", "0", "-map", "1", "-c:a", "copy", "-c:v", "mjpeg", "-disposition:v", "attached_pic", "-metadata", "title=Gece: Yarısı", "-metadata", "artist=Ayşe")]))
    d = lambda ad, s: open(o(ad), "wb").write(s.encode("utf-8"))
    d("x.xml", '<?xml version="1.0"?><a><b c="1">şey</b><d/></a>'); d("sayi.csv", "ad;tutar\nA;1.234,50\nB;10,5\n"); d("adres.txt", "Yaz: ali@ornek.com, ALI@ornek.com veya https://a.com/x?y=1. Tel 0532 123 45 67 ip 10.0.0.1\nERROR: patladı\nbir bir bir\n")
    d("p.json", '{"ad":"Ayşe Nur","on":"yes","l":[1,{"x":2.5}],"bos":[],"yok":null}')
    ct = '<?xml version="1.0"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Default Extension="png" ContentType="image/png"/>%s</Types>'
    R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships"; rel = '<?xml version="1.0"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="r1" Type="' + R + '/officeDocument" Target="%s"/><Relationship Id="r2" Type="http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties" Target="docProps/core.xml"/></Relationships>'
    core = '<?xml version="1.0"?><cp:coreProperties xmlns:cp="http://schemas.openxmlformats.org/package/2006/metadata/core-properties" xmlns:dc="http://purl.org/dc/elements/1.1/"><dc:title>Rapor</dc:title><dc:creator>Gizli Kişi</dc:creator><cp:lastModifiedBy>Gizli Kişi</cp:lastModifiedBy></cp:coreProperties>'; cp = '<Override PartName="/docProps/core.xml" ContentType="application/vnd.openxmlformats-package.core-properties+xml"/>'
    for ad, m in (("d.docx", "Merhaba şğı"), ("e.docx", "İkinci belge")):
        with zipfile.ZipFile(o(ad), "w") as z:
            z.writestr("[Content_Types].xml", ct % ('<Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/>' + cp)); z.writestr("_rels/.rels", rel % "word/document.xml"); z.writestr("docProps/core.xml", core); z.write(o("a.png"), "word/media/image1.png")
            z.writestr("word/document.xml", f'<?xml version="1.0"?><w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body><w:p><w:r><w:t>{m}</w:t></w:r></w:p><w:p><w:r><w:t>Satır &amp; iki</w:t></w:r></w:p></w:body></w:document>')
    with zipfile.ZipFile(o("t.xlsx"), "w") as z:
        z.writestr("[Content_Types].xml", ct % ('<Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>' + cp)); z.writestr("_rels/.rels", rel % "xl/workbook.xml"); z.writestr("docProps/core.xml", core)
        z.writestr("xl/workbook.xml", f'<?xml version="1.0"?><workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="{R}"><sheets><sheet name="Sayfa" sheetId="1" r:id="r1"/></sheets></workbook>'); z.writestr("xl/_rels/workbook.xml.rels", f'<?xml version="1.0"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="r1" Type="{R}/worksheet" Target="worksheets/sheet1.xml"/></Relationships>')
        z.writestr("xl/worksheets/sheet1.xml", '<?xml version="1.0"?><worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetData><row r="1"><c r="A1" t="inlineStr"><is><t>çay</t></is></c><c r="B1"><v>42</v></c></row></sheetData></worksheet>')

V = lambda ek, wh=None, s=None: (lambda y, g: (wh is None or boy(y / ek) == wh) and (s is None or abs(sure(y / ek) - s) < .6) and os.path.getsize(y / ek) > 200)
# ---- Resim
basit("resim.cevir:jxl", ["a.png"], lambda y, g: os.path.getsize(y / "a.jxl") > 100); basit("resim.boyut:%200", ["c.webp"], V("c yüzde200.webp", (640, 480)))
for a in "1080x1080 1080x1350 1080x1920 1280x720 1200x630 1500x500".split(): basit("resim.doldur:" + a, ["a.png"], V(f"a {a}.png", tuple(map(int, a.split("x")))))
for a, b in (("1x1", (800, 800)), ("9x16", (800, 1422)), ("16x9", (889, 500))): basit("resim.bulanik-zemin:" + a, ["a.png"], V(f"a {a} bulanık.png", b))
for a in "sicak soguk canli mozaik keskin vinyet otomatik belge".split(): basit("resim.efekt:" + a, ["b.jpg"], V(f"b {a}.jpg", (640, 360)))
for a, n in (("3x1", 3), ("2x2", 4), ("3x3", 9)): basit("resim.izgara-bol:" + a, ["a.png"], lambda y, g, n=n: len(os.listdir(y / "a parçalar")) == n)
basit("resim.polaroid", ["a.png"], V("a polaroid.png", (888, 720))); basit("resim.golge", ["a.png"], V("a gölgeli.png", (928, 628))); basit("resim.az-renk", ["b.jpg"], V("b az renk.png", (640, 360))); basit("resim.palet", ["a.png"], lambda y, g: boy(y / "a palet.png")[1] == 160)
@test("resim.logo", "video.logo")
def _(e): v = e.startswith("video"); y = Yer("v.mp4" if v else "a.png", "b.jpg"); y.calis(e, y.p[1], p=y.p[:1]); assert boy(y / ("v logolu.mp4" if v else "a logolu.png")) == ((426, 240) if v else (800, 500))
@test("resim.fark")
def _(e): y = Yer("a.png", "b.jpg"); y.calis(e); assert y.var("a fark.png"); shutil.copy(y.p[0], y / "a2.png"); assert "Görünür fark yok" in y.calis(e, p=[y.p[0], y / "a2.png"])
@test("uret.qr", "resim.qr-oku", "uret.wifi-qr")
def _(e):
    y = Yer("a.png"); m = 'https://örnek.com/?a=1&b=%{x}\nikinci: "satır"'; y.calis("uret.qr", pano=m, arka=True); q = [x for x in y.liste() if x.startswith("QR")][0]; assert "PANO\t" + m + "\n" in y.calis("resim.qr-oku", p=[y / q]); y.calis("resim.qr-oku", hata=True)
    y.calis("uret.wifi-qr", "Ev; Ağı|par:ola", arka=True); assert r"WIFI:T:WPA;S:Ev\; Ağı;P:par\:ola;;" in y.calis("resim.qr-oku", p=[y / "Wi-Fi Ev; Ağı.png"]); y.calis("uret.qr", pano="x" * 2000, arka=True, hata=True)
# ---- Video
basit("video.nvenc", ["v.mp4"], V("v hızlı.mp4", (426, 240), 4)); basit("video.cevir:webp", ["v.mp4"], lambda y, g: b"ANIM" in open(y / "v.webp", "rb").read(200))
for a in ("30", "60"): basit("video.fps:" + a, ["v.mp4"], lambda y, g, a=a: probe(y / f"v {a}fps.mp4", "stream=r_frame_rate").strip(",") == a + "/1")
for a, b in (("gurultu", "temiz"), ("canli", "canlı"), ("gri", "gri"), ("keskin", "keskin"), ("aydinlat", "aydınlık"), ("sabitle", "sabit")): basit("video." + a, ["v.mp4"], V(f"v {b}.mp4", (426, 240), 4))
@test("video.siyah-kirp")
def _(e): y = Yer("kutu.mp4", "v.mp4"); y.calis(e, p=y.p[:1]); assert abs(boy(y / "kutu kırpılmış.mp4")[1] - 240) <= 4; y.calis(e, p=y.p[1:], hata=True)
basit("video.bulanik-dikey", ["w.mp4"], V("w dikey bulanık.mp4", (1080, 1920), 3)); basit("video.yazi", ["v.mp4"], V("v yazılı.mp4", (426, 240)), "Şey: %{x} 'a'")
@test("video.ses-ekle")
def _(e): y = Yer("w.mp4", "t.wav"); y.calis(e, y.p[1], p=y.p[:1]); assert abs(sure(y / "w yeni ses.mp4") - 3) < .3 and probe(y / "w yeni ses.mp4", "stream=codec_name", "a").strip(",") == "aac"
@test("video.altyazi-iz", "video.altyazi-cikar")
def _(e): y = Yer("v.mp4", "v.srt"); y.calis("video.altyazi-cikar", p=y.p[:1], hata=True); y.calis("video.altyazi-iz", p=y.p[:1]); y.calis("video.altyazi-cikar", p=[y / "v altyazı izli.mkv"]); assert "Merhaba şçğ" in y.oku("v altyazı izli.srt")
basit("video.gif-kesit", ["v.mp4"], V("v kesit.gif", None, 2), "1|2"); basit("video.sahneler", ["sahne.mp4"], lambda y, g: len(os.listdir(y / "sahne sahneler")) == 2); basit("video.dongu", ["w.mp4"], V("w x3.mp4", None, 9), "3"); basit("video.bumerang", ["w.mp4"], V("w bumerang.mp4", None, 6)); basit("video.son-kare", ["v.mp4"], V("v son kare.jpg", (427, 241)))
for a, n in (("30", 1), ("60", 1), ("", 2)): basit("video.bol-sn" + (":" + a if a else ""), ["v.mp4"], lambda y, g, a=a, n=n: len(os.listdir(y / f"v {a or 2} sn parçalar")) == n, "2")
@test("medya.temizle")
def _(e): y = Yer("kapakli.mp3"); y.calis(e); assert "Gece" not in probe(y / "kapakli temiz.mp3", "format_tags=title") and sure(y / "kapakli temiz.mp3") > 3
# ---- Ses
for a, b in (("gurultu", "temiz"), ("konusma", "net"), ("bas", "bas"), ("tiz", "tiz"), ("ters", "ters"), ("perde:2", "perde2"), ("perde:-2", "perde-2")): basit("ses." + a, ["s.mp3", "t.wav"], lambda y, g, b=b: abs(sure(y / f"s {b}.mp3") - 4) < .4 and abs(sure(y / f"t {b}.wav") - 3) < .4)
for a in ("0.75", "1.25", "2"): basit("ses.hiz:" + a, ["t.wav"], V(f"t {a}x.wav", None, 3 / float(a)))
@test("ses.karaoke")
def _(e): y = Yer("cift.wav", "t.wav"); y.calis(e, p=y.p[:1]); assert y.var("cift karaoke.wav"); y.calis(e, p=y.p[1:], hata=True)
basit("ses.zil", ["s.mp3"], V("s zil.m4r", None, 4)); basit("ses.dalga", ["s.mp3"], V("s dalga.png", (1600, 400))); basit("ses.spektrum", ["s.mp3"], lambda y, g: boy(y / "s spektrum.png")[0] >= 1600); basit("ses.video", ["s.mp3"], V("s dalgalı.mp4", (1280, 720), 4)); basit("ses.bol", ["s.mp3"], V("s parça 2.mp3", None, 2), "2"); basit("ses.bol-sessiz", ["bosluk.wav"], lambda y, g: abs(sure(y / "bosluk bölüm 01.wav") - 1.6) < .2 and y.var("bosluk bölüm 02.wav") and not y.var("bosluk bölüm 03.wav"))
@test("ses.kapak")
def _(e): y = Yer("kapakli.mp3", "s.mp3"); y.calis(e, p=y.p[:1]); assert boy(y / "kapakli kapak.jpg") == (640, 360); y.calis(e, p=y.p[1:], hata=True)
@test("ses.etiket", "ses.etiket-ad")
def _(e): y = Yer("s.mp3", "kapakli.mp3"); y.calis("ses.etiket", "Şarkı|Can|", p=y.p[:1]); y.calis("ses.etiket-ad", p=[y / "s etiketli.mp3", y.p[1]]); assert {"Can - Şarkı.mp3", "Ayşe - Gece- Yarısı.mp3"} <= set(y.liste()), y.liste(); y.calis("ses.etiket-ad", p=y.p[:1], hata=True)
# ---- PDF
def donus(p): t = p + ".s.pdf"; shutil.copy(p, t); k = os.path.join(T, f"r{os.path.basename(os.path.dirname(os.path.dirname(p)))}.pdf"); shutil.move(t, k); return kos(ARAC["gs"], "-q", "-dNODISPLAY", "-dNOSAFER", "-c", "(" + k.replace("\\", "/") + ") (r) file runpdfbegin 1 1 pdfpagecount {pdfgetpage dup /Rotate knownoget not {0} if = /MediaBox knownoget {==} if} for quit").stdout.decode().split("\n")
def metin(y, ad): y.calis("pdf.metin", p=[y / ad]); return y.oku(ad[:-4] + ".txt")
for a in ("90", "180", "270"): basit("pdf.dondur:" + a, ["p.pdf"], lambda y, g, a=a: donus(y / "p döndürülmüş.pdf")[0].strip() == a)
basit("pdf.numara", ["p.pdf"], lambda y, g: re.search(r"^\s+3\s*$", metin(y, "p numaralı.pdf"), re.M)); basit("pdf.filigran", ["p.pdf"], lambda y, g: "GİZLİ (ş)" in re.sub(r"\s+\(", " (", metin(y, "p filigranlı.pdf")), "GİZLİ (ş)")
basit("pdf.ters", ["p.pdf"], lambda y, g: re.findall(r"metni (\d)", metin(y, "p ters.pdf")) == ["3", "2", "1"]); basit("pdf.sayfalar:odd", ["p.pdf"], lambda y, g: re.findall(r"metni (\d)", metin(y, "p tek sayfalar.pdf")) == ["1", "3"]); basit("pdf.sayfalar:even", ["p.pdf"], lambda y, g: re.findall(r"metni (\d)", metin(y, "p çift sayfalar.pdf")) == ["2"])
@test("pdf.sil")
def _(e): y = Yer("p.pdf"); y.calis(e, "2-3"); assert re.findall(r"metni (\d)", metin(y, "p eksiltilmiş.pdf")) == ["1"]; y.calis(e, "1-3", hata=True); y.calis(e, "9", hata=True)
basit("pdf.bol", ["p.pdf"], lambda y, g: re.findall(r"metni (\d)", metin(y, "p bölüm 2.pdf")) == ["3"], "2"); basit("pdf.a4", ["p.pdf"], lambda y, g: "595" in donus(y / "p A4.pdf")[1])
for a in ("2x1", "2x2"): basit("pdf.ikili:" + a, ["p.pdf"], lambda y, g, a=a: len(re.findall(r"MediaBox|\[", "".join(donus(y / f"p {a}.pdf")))) == (2 if a == "2x1" else 1))
basit("pdf.uzun-resim", ["p.pdf"], lambda y, g: boy(y / "p uzun.png")[1] > 3000)
# ---- Office (gorunmez acilir)
OFIS = threading.Lock()
def ofis(eylem, dosya, kosul, girdi=""):
    DENENEN.add(eylem)
    def f(e):
        with OFIS: y = Yer(*dosya); g = y.calis(e, girdi); assert kosul(y, g), f"{y.liste()} {g[:400]}"
    TESTLER.append((eylem, f))
ofis("ofis.pdf", ["d.docx", "t.xlsx"], lambda y, g: "Merhaba" in metin(y, "d.pdf") and "42" in metin(y, "t.pdf")); ofis("ofis.html", ["d.docx"], lambda y, g: "Merhaba şğı" in y.oku("d.html")); ofis("ofis.csv", ["t.xlsx"], lambda y, g: re.match("çay[;,]42", y.oku("t.csv", "utf-8-sig"))); ofis("ofis.birlestir", ["d.docx", "e.docx"], lambda y, g: "Merhaba" in (y.calis("ofis.metin", p=[y / "Birleşik.docx"]), y.oku("Birleşik.txt"))[1] and "İkinci" in y.oku("Birleşik.txt"))
@test("ofis.slayt", "ofis.yeni-bicim")
def _(e):
    with OFIS:
        y = Yer(); open(y / "r.rtf", "w").write(r"{\rtf1\ansi Selam}"); p = y / "s.pptx"; b = "$p = New-Object -ComObject PowerPoint.Application; $s = $p.Presentations.Add(0); [void]$s.Slides.Add(1,1); $s.Slides.Item(1).Shapes.Item(1).TextFrame.TextRange.Text = 'Merhaba'; $s.SaveAs('%s'); $s.Close(); if ($p.Presentations.Count -eq 0) { $p.Quit() }" % p.replace("'", "''"); kos("powershell", "-NoProfile", "-Command", b)
        y.calis("ofis.slayt", p=[p]); assert boy(y / "s slaytlar/Slayt 01.png")[0] == 1920; y.calis("ofis.pdf", p=[p]); assert y.var("s.pdf"); y.calis("ofis.metin", p=[p]); assert "Merhaba" in y.oku("s.txt"); y.calis("ofis.yeni-bicim", p=[y / "r.rtf"]); assert zipfile.is_zipfile(y / "r.docx")
basit("ofis.metin", ["d.docx", "t.xlsx"], lambda y, g: y.oku("d.txt") == "Merhaba şğı\r\nSatır & iki" and "çay\t42" in y.oku("t.txt")); basit("ofis.resimler", ["d.docx"], lambda y, g: boy(y / "d resimler/image1.png") == (800, 500)); basit("ofis.bilgi", ["d.docx"], lambda y, g: "Gizli Kişi" in g and "Rapor" in g)
@test("ofis.temizle")
def _(e): y = Yer("d.docx", "m.txt"); y.calis(e, p=y.p[:1]); z = zipfile.ZipFile(y / "d temiz.docx"); c = z.read("docProps/core.xml").decode(); assert "Gizli" not in c and "Rapor" in c and z.testzip() is None and len(z.namelist()) == 5; z.close(); y.calis(e, p=y.p[1:], hata=True)
# ---- Metin
Mt = lambda e, d, son, girdi="": basit("metin." + e, [d], lambda y, g: open(y / d, "rb").read() == son.encode(), girdi)
Mt("buyuk", "n.txt", "ÇİLEK\r\nARMUT\r\nŞEKER\r\n"); Mt("kucuk", "n.txt", "çilek\r\narmut\r\nşeker\r\n"); Mt("baslik", "n.txt", "Çilek\r\nArmut\r\nŞeker\r\n"); Mt("ascii", "n.txt", "cilek\r\narmut\r\nseker\r\n"); Mt("basa", "n.txt", "- çilek\r\n- armut\r\n- şeker\r\n", "- "); Mt("sona", "n.txt", "çilek;\r\narmut;\r\nşeker;\r\n", ";"); Mt("regex", "n.txt", "çilek\r\n[arm]ut\r\nşeker\r\n", "^(arm)|[$1]"); Mt("url-kodla", "n.txt", "%C3%A7ilek\r\narmut\r\n%C5%9Feker\r\n"); Mt("html-kac", "r.md", "# Başlık\n\nBu **kalın** ve `&lt;kod&gt;`.\n\n- bir\n- iki\n\n|a|b|\n|-|-|\n|1|2|\n")
Mt("xml-guzel", "x.xml", '<?xml version="1.0"?>\n<a>\n  <b c="1">şey</b>\n  <d />\n</a>\n'); basit("metin.karistir", ["m.txt"], lambda y, g: sorted(y.oku("m.txt").split("\r\n")) == sorted("çilek\r\nelma\r\n\r\nelma\r\nşeker\tx  \r\n".split("\r\n")))
@test("metin.tek-bosluk", "metin.url-coz", "metin.html-coz")
def _(e): y = Yer("m.txt"); open(y.p[0], "wb").write("  a   b\nc%20d &amp; e\n".encode()); y.calis(e); assert y.oku("m.txt") == {"metin.tek-bosluk": "  a b\nc%20d &amp; e\n", "metin.url-coz": "  a   b\nc d &amp; e\n", "metin.html-coz": "  a   b\nc%20d & e\n"}[e], y.oku("m.txt")
for a, b in (("eposta", "ali@ornek.com"), ("url", "https://a.com/x?y=1"), ("telefon", "0532 123 45 67"), ("ip", "10.0.0.1")): basit("metin.cikar:" + a, ["adres.txt"], lambda y, g, b=b: "PANO\t" + b + "\nBITTI" in g)
basit("metin.hatalar", ["adres.txt"], lambda y, g: "adres.txt:2: ERROR: patladı" in g and "(1)" in g); basit("metin.sik", ["adres.txt"], lambda y, g: "      3  bir" in g)
basit("metin.json-yaml", ["p.json"], lambda y, g: y.oku("p.yaml") == 'ad: Ayşe Nur\n"on": "yes"\nl:\n  - 1\n  -\n    x: 2.5\nbos: []\nyok: null\n'); basit("metin.csv-md", ["t.csv"], lambda y, g: y.oku("t.md").startswith('| ad | yaş |\n| --- | --- |\n| Ay"şe; N | 5 |')); basit("metin.csv-excel", ["t.csv"], lambda y, g: open(y / "t excel.csv", "rb").read(3) == b"\xef\xbb\xbf"); basit("metin.csv-ozet", ["sayi.csv"], lambda y, g: "toplam 1245" in g)
# ---- Pano ve uret
for e, a, b in (("duz", "a b", "a b"), ("buyuk", "ışık i", "IŞIK İ"), ("kucuk", "IŞIK İ", "ışık i"), ("baslik", "iyi gün", "İyi Gün"), ("ascii", "Şığ", "Sig"), ("slug", "Şu İş!", "su-is"), ("kirp", " a \n\n\n\n b ", "a\n\nb"), ("tek-bosluk", "a   b", "a b"), ("tek-satir", "a\nb\n", "a, b"), ("tirnak", "a\nb'c", "'a', 'b''c'"), ("sirala", "çay\nbal\ndut", "bal\nçay\ndut"), ("tekil", "a\na\nb", "a\nb"), ("json", '{"a":1}', '{\n  "a": 1\n}'), ("xml-guzel", "<a><b/></a>", "<a>\n  <b />\n</a>"),
        ("url-kodla", "ş &", "%C5%9F%20%26"), ("url-coz", "%C5%9F%20", "ş "), ("base64", "Merhaba", "TWVyaGFiYQ=="), ("base64-coz", "TWVyaGFiYQ==", "Merhaba"), ("html-kac", "<a>", "&lt;a&gt;"), ("html-coz", "&lt;a&gt;", "<a>"), ("url-temiz", "https://a.com/x?utm_source=q&id=5&fbclid=z#b", "https://a.com/x?id=5#b"), ("toplam", "1.234,50 ₺ ve 10,5 ve -5", "1240"), ("say", "bir iki\nüç", None)):
    basit("pano." + e, [], lambda y, g, b=b: ("3 kelime, 2 satır" in g) if b is None else ("PANO\t" + b in g), pano=a, arka=True)
basit("pano.temizle", [], lambda y, g: "SISTEM\tpano-temizle" in g, arka=True)
@test("pano.ocr")
def _(e): Yer().calis(e, arka=True, hata=True)  # test panosundaki gorsel bostur: anlasilir hata
for a, n in ((":20", 20), ("", 32)): basit("uret.parola" + a, [], lambda y, g, n=n: len(re.search(r"PANO\t(\S+)\n", g)[1]) == n and re.search(r"PANO\t(\S+)\n", g)[1] not in g.split("BITTI")[1], "32", arka=True)
basit("uret.uuid", [], lambda y, g: re.search(r"PANO\t[0-9a-f]{8}-[0-9a-f]{4}-4", g), arka=True); basit("uret.lorem", [], lambda y, g: g.count("Lorem") == 2, "2", arka=True); basit("uret.zaman:uzun", [], lambda y, g: time.strftime("%Y") in g, arka=True); basit("uret.zaman:iso", [], lambda y, g: re.search(r"PANO\t\d{4}-\d\d-\d\dT[\d:]{8}[+-]\d\d:\d\d", g), arka=True); basit("uret.zaman:unix", [], lambda y, g: abs(int(re.search(r"PANO\t(\d+)", g)[1]) - time.time()) < 60, arka=True)
@test("uret.url-kisayol")
def _(e): y = Yer(); y.calis(e, pano="https://a.com/b/", arka=True); assert "URL=https://a.com/b/" in y.oku("a.com-b.url"); y.calis(e, pano="file:///C:/x", arka=True, hata=True)
for u, ad in dict(sh="yeni.sh", xml="yeni.xml", yml="yeni.yml", css="yeni.css", js="yeni.js", ts="yeni.ts", sql="yeni.sql", svg="yeni.svg", env=".env", editorconfig=".editorconfig", dockerfile="Dockerfile", compose="compose.yml", lisans="LICENSE").items(): basit("yeni.dosya:" + u, [], lambda y, g, ad=ad: y.var(ad), **A)
basit("yeni.proje-eklenti", [], lambda y, g: json.loads(y.oku("Ek/manifest.json"))["manifest_version"] == 3 and "popup.js" in y.oku("Ek/popup.html"), "Ek", **A)
# ---- Duzen, ad, guvenlik, analiz
basit("duzen.harfe-gore", ["m.txt", "Şey.txt", "1.txt"], lambda y, g: y.liste() == ["0-9", "M", "Ş"], **A); basit("duzen.boyuta-gore", ["m.txt"], lambda y, g: y.var("1 MB altı/m.txt"), **A); basit("duzen.nli", ["a1.txt", "a2.txt", "a10.txt"], lambda y, g: y.var("Grup 001/a2.txt") and y.var("Grup 002/a10.txt"), "2", **A); basit("duzen.yapi-kopyala", ["a/b/m.txt", "c/"], lambda y, g: os.path.isdir(y.k + " yapısı\\a\\b") and not os.listdir(y.k + " yapısı\\a\\b"), **A)
@test("duzen.eskiler")
def _(e): y = Yer("m.txt", "n.txt"); os.utime(y.p[0], (1e9, 1e9)); y.calis(e, "30", arka=True); assert y.liste() == ["Eski", "n.txt"]; y.calis("duzen.geri-al", arka=True); assert y.liste() == ["m.txt", "n.txt"]
@test("duzen.esitle")
def _(e): y = Yer("alt/m.txt", "alt/ş/n.txt"); u = y.ust + "\\yedek yeri"; os.makedirs(u + "\\alt"); open(u + "\\alt\\kalan.txt", "w").close(); y.calis(e, u, p=[y / "alt"]); assert sorted(os.listdir(u + "\\alt")) == ["kalan.txt", "m.txt", "ş"] and " 2 dosya" in y.g, y.g; assert " 0 dosya" in y.calis(e, u, p=[y / "alt"]), y.g; y.calis(e, y / "alt", p=[y / "alt"], hata=True)
basit("duzen.yinelenen-sil", ["a.txt", "alt/m.txt", "m.txt", "n.txt"], lambda y, g: "ONAY\t1 fazla" in g and y.var("a.txt") and y.var("n.txt") and y.var("m.txt") != y.var("alt/m.txt"), **A)
@test("ad.pano")
def _(e): y = Yer("a2.txt", "a10.txt"); y.calis(e, pano="tek", hata=True); y.calis(e, pano="İlk\r\nson/2"); assert y.liste() == ["son-2.txt", "İlk.txt"], y.liste()
basit("ad.sifir", ["b 1.txt", "b 12.txt"], lambda y, g: y.liste() == ["b 01.txt", "b 12.txt"]); basit("ad.ilk-sil", ["IMG_5.txt"], lambda y, g: y.liste() == ["5.txt"], "4"); basit("ad.son-sil", ["a_son.txt"], lambda y, g: y.liste() == ["a.txt"], "4"); basit("ad.cozunurluk", ["a.png"], lambda y, g: y.liste() == ["a 800x500.png"]); basit("ad.ozet", ["m.txt"], lambda y, g: re.match(r"[0-9a-f]{16}\.txt$", y.liste()[0]))
@test("ad.tarih-sira")
def _(e): y = Yer("a.txt", "b.txt"); os.utime(y.p[1], (1e9, 1e9)); y.calis(e); assert y.liste() == ["01 b.txt", "02 a.txt"]
@test("guvenlik.sha-dogrula")
def _(e): y = Yer("m.txt", "n.txt"); y.calis("guvenlik.ozet-dosya"); s = [y / "m.txt.sha256", y / "n.txt.sha256"]; assert "2 sağlam, 0 sorunlu" in y.calis(e, p=s); open(y.p[0], "a").write("x"); assert "BOZUK" in y.calis(e, p=s)
@test("guvenlik.tur")
def _(e): y = Yer("a.png", "m.txt", "d.docx"); shutil.copy(y.p[0], y / "x.pdf"); g = y.calis(e, p=y.p + [y / "x.pdf"]); assert g.count("DİKKAT") == 1 and "PNG resmi" in g and "Düz metin" in g and "ZIP tabanlı" in g, g
@test("guvenlik.yazilar", "guvenlik.duvar-engelle", "guvenlik.duvar-ac")
def _(e): y = Yer("m.txt"); g = y.calis(e, p=[r"C:\Windows\notepad.exe"]); assert ("AC\tnetsh.exe advfirewall" in g and "[yonetici]" in g and ("ONAY" in g) == e.endswith("engelle")) if "duvar" in e else "This program cannot" in g, g[:400]
@test("analiz.benzer-resim")
def _(e): y = Yer("b.jpg", "a.png"); y.calis("resim.boyut:%50", p=y.p[:1]); g = y.calis(e, arka=True); assert "1 benzer grup" in g and "b yüzde50.jpg" in g and "a.png" not in g, g
@test("analiz.eskiler", "analiz.aylar", "analiz.todo")
def _(e): y = Yer("m.txt", "k.py"); os.utime(y.p[0], (1e9, 1e9)); open(y.p[1], "w").write("x\n# TODO: yap\n"); g = y.calis(e, arka=True); assert {"eskiler": "1 dosya", "aylar": "2001-09", "todo": "k.py:2: # TODO: yap"}[e[7:]] in g, g
@test("analiz.kisayollar")
def _(e): y = Yer("m.txt"); hd = y.ust + "\\ozel"; os.makedirs(hd); y.calis("duzen.kisayol"); shutil.copy(hd + "\\m.lnk", y / "m.lnk"); assert "bulunamadı" in y.calis(e, arka=True); os.remove(y.p[0]); assert "m.lnk" in y.calis(e, arka=True)
@test("analiz.anlik-al", "analiz.anlik-fark")
def _(e): y = Yer("m.txt", "n.txt"); y.calis("analiz.anlik-fark", arka=True, hata=True); y.calis("analiz.anlik-al", arka=True); os.remove(y.p[0]); open(y.p[1], "a").write("x"); y.koy("k.py"); g = y.calis("analiz.anlik-fark", arka=True); assert "Eklenen (1)\n    k.py" in g and "Silinen (1)\n    m.txt" in g and "Değişen (1)\n    n.txt" in g, g
basit("ac.code-fark", ["m.txt", "n.txt"], lambda y, g: "--diff" in g)
# ---- Git, gelistirici, sistem
@test("git.getir", "git.katki", "git.birlesmis", "git.bugun", "git.boyut", "git.grafik", "git.desktop", "git.ara", "git.yama", "git.zip", "git.etiket", "git.dal-degistir")
def _(e):
    y = depo(); open(y / "m.txt", "ab").write(b"yeni\n") if e.endswith("yama") else None; y.git("branch", "yan/dal"); a = e[4:]; y.calis(e, {"ara": "çilek", "etiket": "v1.0", "dal-degistir": "yan/dal"}.get(a, ""))
    assert {"getir": "RAPOR", "katki": "t@t", "birlesmis": "ana", "bugun": "ilk şey", "boyut": "size", "grafik": "* ", "desktop": "x-github-client://openLocalRepo/", "ara": "ilk şey", "yama": ".patch", "zip": ".zip", "etiket": "v1.0", "dal-degistir": "yan/dal"}[a] in y.g, y.g
    if a == "yama": p = [x for x in y.liste() if x.endswith(".patch")][0]; y.git("checkout", "--", "m.txt"); y.git("apply", p); assert b"yeni" in open(y / "m.txt", "rb").read()
    if a == "etiket": assert y.git("tag") == "v1.0"
    if a == "dal-degistir": assert y.git("branch", "--show-current") == "yan/dal"; y.calis(e, "olmayan", hata=True)
for a in ["npm test", "npm outdated", "npm audit", "npm create vite@latest", "python -m pip freeze > requirements.txt", "python -m pytest", "cargo run", "cargo build --release", "cargo test", "dotnet run", "dotnet build", "dotnet test", "docker compose logs -f --tail 100", "docker ps -a"]: basit("gelistir:" + a, [], lambda y, g, a=a: "/k " + a in g, **A)
@test("gelistir.betikler", "gelistir.env-ornek")
def _(e): y = Yer(); y.calis(e, arka=True, hata=True); open(y / "package.json", "w").write('{"scripts":{"dev":"vite"}}'); open(y / ".env", "w").write("# not\nANAHTAR=gizli\nexport B = c=d\n"); y.calis(e, arka=True); assert ("npm run dev" in y.g) if "betik" in e else y.oku(".env.example") == "# not\nANAHTAR=\nexport B =\n"
@test("gelistir.port", "sistem.baglantilar")
def _(e):
    import socket; s = socket.socket(); s.bind(("127.0.0.1", 0)); s.listen(); g = Yer().calis(e, str(s.getsockname()[1]), arka=True); s.close(); assert "python" in g.lower(), g[:500]
for a, n in (("", "ping -n"), (":iz", "tracert")): basit("sistem.ping" + a, [], lambda y, g, n=n: n in g and "a.com" in g, "a.com", **A)
@test("sistem.ping")
def _(e): Yer().calis(e, "a & calc", arka=True, hata=True)
for a in "startup appdata,local appdata,programfiles,fonts,appsfolder,sendto,recent,downloads".replace("startup appdata", "startup,appdata").split(","): basit("sistem.klasor:" + a, [], lambda y, g, a=a: "shell:" + a in g, **A)
for e, k in (("islemler", "explorer"), ("programlar", "7-Zip"), ("baslangic", "RAPOR")): basit("sistem." + e, [], lambda y, g, k=k: k in g, **A)
for e in ("sistem.hosts", "sistem.konsol:winget upgrade", "sistem.winget", "sistem.konsol-yonetici:sfc /scannow", "sistem.konsol-yonetici:DISM /Online /Cleanup-Image /RestoreHealth", "sistem.konsol-yonetici:chkdsk C: /scan"): basit(e, [], lambda y, g, e=e: "AC\t" in g and ("ONAY" in g) == ("yonetici:" in e or e.endswith("winget")), **A)
for e in ("sistem.dis-ip", "sistem.uyanik:120", "sistem.uyanik"): basit(e, [], lambda y, g: "SISTEM\t" in g, **A)
@test("sistem.pil")
def _(e):
    y = Yer()
    try: y.calis(e, arka=True); assert "pil-raporu.html" in y.g
    except AssertionError: y.calis(e, arka=True, hata=True)  # pilsiz bilgisayar
for a in ("bios", "gelismis"): basit("sistem.guc:" + a, [], lambda y, g: "AC\tshutdown" in g and "ONAY" in g, **A)
@test("sistem.dil:tr", "sistem.dil:en", "sistem.dil:otomatik")
def _(e):
    y = Yer("a.png"); o = dict(RIGHTMAXX_DIL=""); d = y.ust + "\\veri\\dil.txt"; bekle = {"tr": "Kareye tamamlandı", "en": "Padded to square"}; w = "tr" if ctypes.windll.kernel32.GetUserDefaultUILanguage() & 0x3FF == 0x1F else "en"; a = e.split(":")[1]
    y.calis("sistem.dil:" + ("tr" if a == "en" else "en"), arka=True, **o); g = y.calis(e, arka=True, **o); son = w if a == "otomatik" else a
    assert os.path.exists(d) == (a != "otomatik") and {"tr": "Dil: Türkçe", "en": "Language: English"}[son] in g, g
    assert bekle[son] in y.calis("resim.kareye-tamamla", **o), y.g; assert y.var({"tr": "a kare.png", "en": "a square.png"}[son]), y.liste()
