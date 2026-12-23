//! menu.txt okuma, gorunurluk kosullari ve simge cizimi.
use crate::ffi::*;
use std::collections::{HashMap, HashSet};
use std::ffi::c_void;
use std::path::{Path, PathBuf};
use std::ptr::null_mut;
use std::sync::{Arc, Mutex, OnceLock};
use std::time::SystemTime;

#[derive(Default, Clone)]
pub struct Dugum {
    pub baslik: String,
    pub eylem: String,
    pub kosul: Vec<String>,
    pub simge: u32,
    pub renk: u32,
    pub ayrac: bool,
    /// "=== Metin": ayrac + tiklanamayan bolum basligi
    pub bolum: bool,
    pub cocuklar: Vec<Dugum>,
}

/// Satir bicimi: <2 bosluk girinti>Baslik | eylem | kosullar | simge#renk
/// Eylem ">" ise alt menudur.
pub fn coz(metin: &str) -> Vec<Dugum> {
    let satirlar: Vec<(usize, &str)> = metin
        .trim_start_matches('\u{feff}')
        .lines()
        .map(|s| ((s.len() - s.trim_start_matches(' ').len()) / 2, s.trim()))
        .filter(|(_, s)| !s.is_empty() && !s.starts_with('#') && !s.starts_with('@'))
        .collect();
    let mut i = 0;
    seviye(&satirlar, &mut i, 0, 0x0078D4)
}

fn seviye(s: &[(usize, &str)], i: &mut usize, derinlik: usize, renk: u32) -> Vec<Dugum> {
    let mut v = Vec::new();
    while *i < s.len() && s[*i].0 >= derinlik {
        let satir = s[*i].1;
        *i += 1;
        if let Some(b) = satir.strip_prefix("===") {
            v.push(Dugum { baslik: b.trim().to_string(), bolum: true, ..Default::default() });
            continue;
        }
        if satir.starts_with("---") {
            v.push(Dugum { ayrac: true, ..Default::default() });
            continue;
        }
        // " |" ile bol: " | " bos alanlarda ("a | > | | E8A7") ust uste binip simgeyi yutar.
        let p: Vec<&str> = satir.split(" |").map(|x| x.trim()).collect();
        let mut d = Dugum { baslik: p[0].to_string(), renk, ..Default::default() };
        d.eylem = p.get(1).unwrap_or(&"").to_string();
        d.kosul = p.get(2).unwrap_or(&"").split_whitespace().map(String::from).collect();
        if let Some(x) = p.get(3) {
            let mut y = x.split('#');
            d.simge = u32::from_str_radix(y.next().unwrap_or(""), 16).unwrap_or(0);
            if let Some(r) = y.next().and_then(|r| u32::from_str_radix(r, 16).ok()) {
                d.renk = r;
            }
        }
        let alt = d.eylem == ">";
        if alt {
            d.eylem.clear();
        }
        let r = d.renk;
        let c = seviye(s, i, derinlik + 1, r);
        if alt {
            d.cocuklar = c;
        }
        if alt || !d.eylem.is_empty() {
            v.push(d);
        }
    }
    v
}

pub struct Agac {
    pub dugumler: Vec<Dugum>,
    /// menu.txt'de "@renk kategori" varsa Windows rengi yerine satirlardaki renkler kullanilir.
    pub kategori_rengi: bool,
}

// ---------------------------------------------------------------- Dil

/// Windows'un gorunen dili Turkceyse Turkce, degilse Ingilizce; veri\dil.txt ("tr"/"en") ezer. Motordaki Dil.cs ile ayni kural.
pub fn ingilizce(taban: &Path) -> bool {
    match dil_secimi(taban).as_str() {
        "en" => true,
        "tr" => false,
        _ => unsafe { GetUserDefaultUILanguage() & 0x3FF != 0x1F },
    }
}

/// "tr", "en" ya da "otomatik"
pub fn dil_secimi(taban: &Path) -> String {
    let s = std::env::var("RIGHTMAXX_DIL").ok().filter(|s| !s.is_empty()).unwrap_or_else(|| std::fs::read_to_string(veri(taban).join("dil.txt")).unwrap_or_default());
    match s.trim() {
        x @ ("tr" | "en") => x.to_string(),
        _ => "otomatik".to_string(),
    }
}

/// Ingilizce karsilik; tabloda yoksa (ornegin kullanicinin ekledigi satir) metnin kendisi.
pub fn cevir(s: &str) -> &str {
    static T: OnceLock<HashMap<&str, &str>> = OnceLock::new();
    T.get_or_init(|| include_str!("../../dil/menu-en.txt").lines().filter_map(|l| l.split_once('\t')).collect()).get(s).copied().unwrap_or(s)
}

fn hepsini_cevir(l: &mut [Dugum]) {
    for d in l {
        d.baslik = cevir(&d.baslik).to_string();
        hepsini_cevir(&mut d.cocuklar);
    }
}

fn veri(taban: &Path) -> PathBuf {
    std::env::var_os("RIGHTMAXX_VERI").map(PathBuf::from).unwrap_or_else(|| taban.join("veri"))
}

type Onbellek = Mutex<Option<(PathBuf, Option<SystemTime>, bool, Arc<Agac>)>>;

/// menu.txt degismediyse onbellekten verir; degistiyse yeniden okur.
pub fn yukle(taban: &Path, en: bool) -> Arc<Agac> {
    static O: OnceLock<Onbellek> = OnceLock::new();
    let yol = taban.join("menu.txt");
    let zaman = std::fs::metadata(&yol).and_then(|m| m.modified()).ok();
    let mut k = O.get_or_init(|| Mutex::new(None)).lock().unwrap();
    if let Some((y, z, e, a)) = k.as_ref() {
        if *y == yol && *z == zaman && *e == en {
            return a.clone();
        }
    }
    let metin = std::fs::read_to_string(&yol).unwrap_or_default();
    let kategori_rengi = metin.lines().any(|s| s.split_whitespace().eq(["@renk", "kategori"]));
    let mut dugumler = coz(&metin);
    if en {
        hepsini_cevir(&mut dugumler);
    }
    let agac = Arc::new(Agac { dugumler, kategori_rengi });
    *k = Some((yol, zaman, en, agac.clone()));
    agac
}

// ---------------------------------------------------------------- Son kullanilanlar

/// Yanlis tiklamanin bedeli agir olan eylemler son kullanilanlara girmez.
const SONA_GIRMEZ: [&str; 4] = ["sistem.dil", "sistem.guc", "sistem.cop", "guvenlik.guvenli-sil"];

/// Motorun yazdigi son.txt'den, bu secimde gecerli olan ilk `en_cok` komut.
/// Baslik "JPG" gibi tek basina anlamsizsa ust menunun adi eklenir; sagda kategori yazar.
pub fn son_kullanilan(taban: &Path, agac: &[Dugum], b: &Baglam, en_cok: usize) -> Vec<Dugum> {
    let metin = std::fs::read_to_string(veri(taban).join("son.txt")).unwrap_or_default();
    metin
        .lines()
        .filter(|e| !SONA_GIRMEZ.iter().any(|x| e.split(':').next() == Some(x)))
        .filter_map(|e| {
            let mut yol = Vec::new();
            bul(agac, e.trim(), b, &mut yol).then(|| {
                let mut d = (*yol.last().unwrap()).clone();
                if d.simge == 0 {
                    d.simge = yol.iter().rev().find(|x| x.simge != 0).map_or(0, |x| x.simge);
                }
                if yol.len() > 2 {
                    d.baslik = format!("{}: {}", yol[yol.len() - 2].baslik, d.baslik);
                }
                if yol.len() > 1 {
                    d.baslik = format!("{}\t{}", d.baslik, yol[0].baslik);
                }
                d
            })
        })
        .take(en_cok)
        .collect()
}

fn bul<'a>(l: &'a [Dugum], eylem: &str, b: &Baglam, yol: &mut Vec<&'a Dugum>) -> bool {
    for d in l.iter().filter(|d| !d.ayrac && !d.bolum && b.uyar(&d.kosul)) {
        yol.push(d);
        if (!d.eylem.is_empty() && d.eylem == eylem) || bul(&d.cocuklar, eylem, b, yol) {
            return true;
        }
        yol.pop();
    }
    false
}

// ---------------------------------------------------------------- Kosullar

const DOSYA: u8 = 1;
const KLASOR: u8 = 2;
const SURUCU: u8 = 4;
const ARKA: u8 = 8;

/// Cok buyuk secimlerde menunun gecikmemesi icin en fazla bu kadar oge incelenir.
const INCELEME_SINIRI: usize = 64;

fn tur(ad: &str) -> &'static [&'static str] {
    match ad {
        "resim" => &["jpg", "jpeg", "jfif", "png", "bmp", "gif", "tif", "tiff", "webp", "avif", "ico", "heic"],
        "video" => &["mp4", "mkv", "avi", "mov", "wmv", "webm", "flv", "m4v", "mpg", "mpeg", "ts", "3gp"],
        "ses" => &["mp3", "wav", "flac", "m4a", "aac", "ogg", "opus", "wma", "aiff"],
        "pdf" => &["pdf"],
        "arsiv" => &["zip", "7z", "rar", "tar", "gz", "tgz", "bz2", "xz", "zst", "iso", "cab"],
        "metin" => &[
            "txt", "md", "log", "csv", "tsv", "json", "xml", "html", "htm", "css", "js", "mjs", "jsx", "tsx", "py", "ps1", "bat", "cmd", "sh",
            "ini", "cfg", "conf", "yml", "yaml", "toml", "sql", "c", "h", "cpp", "hpp", "cs", "java", "kt", "go", "rs", "php", "rb", "lua", "srt",
            "vtt", "env", "gitignore", "reg", "svg", "liquid",
        ],
        "program" => &["exe", "msi", "bat", "cmd", "ps1", "lnk", "msc"],
        _ => &[],
    }
}

pub struct Baglam {
    maske: u8,
    uzantilar: Vec<String>,
    sayi: usize,
    git: bool,
    shift: bool,
    araclar: HashSet<String>,
}

impl Baglam {
    pub fn yeni(yollar: &[PathBuf], klasor: &Path, arka: bool, shift: bool, taban: &Path) -> Self {
        let mut maske = if arka { ARKA } else { 0 };
        let mut uzantilar = Vec::new();
        for y in yollar.iter().take(INCELEME_SINIRI) {
            let a = crate::oznitelik(y);
            if y.parent().is_none() {
                maske |= SURUCU;
            } else if a != u32::MAX && a & 0x10 != 0 {
                maske |= KLASOR;
            } else {
                maske |= DOSYA;
                uzantilar.push(y.extension().map(|x| x.to_string_lossy().to_lowercase()).unwrap_or_default());
            }
        }
        let yer = if yollar.len() == 1 && maske & (KLASOR | SURUCU) != 0 { &yollar[0] } else { klasor };
        // Ag yollarinda ust klasorleri taramak menuyu bekletebilir; atla.
        let git = !yer.to_string_lossy().starts_with("\\\\") && yer.ancestors().any(|k| crate::oznitelik(&k.join(".git")) != u32::MAX);
        let araclar = std::fs::read_to_string(taban.join("araclar.txt"))
            .unwrap_or_default()
            .trim_start_matches('\u{feff}')
            .lines()
            .filter_map(|s| s.split_once('=').map(|x| x.0.trim().to_string()))
            .collect();
        Baglam { maske, uzantilar, sayi: yollar.len(), git, shift, araclar }
    }

    pub fn uyar(&self, kosul: &[String]) -> bool {
        let (mut izin, mut tur_var, mut turler) = (0u8, false, Vec::<&str>::new());
        for k in kosul {
            match k.as_str() {
                "dosya" => izin |= DOSYA,
                "klasor" => izin |= KLASOR,
                "surucu" => izin |= SURUCU,
                "arka" => izin |= ARKA,
                "secim" => izin |= DOSYA | KLASOR | SURUCU,
                "tek" if self.sayi != 1 => return false,
                "iki" if self.sayi != 2 => return false,
                "cok" if self.sayi < 2 => return false,
                "git" if !self.git => return false,
                "!git" if self.git => return false,
                "shift" if !self.shift => return false,
                x => {
                    if let Some(a) = x.strip_prefix('+') {
                        if !self.araclar.contains(a) {
                            return false;
                        }
                    } else if let Some(t) = x.strip_prefix('.') {
                        tur_var = true;
                        let l = tur(t);
                        if l.is_empty() {
                            turler.push(t);
                        } else {
                            turler.extend_from_slice(l);
                        }
                    }
                }
            }
        }
        if izin != 0 && self.maske & !izin != 0 {
            return false;
        }
        if tur_var {
            return self.maske == DOSYA && self.uzantilar.iter().all(|u| turler.contains(&u.as_str()));
        }
        true
    }
}

// ---------------------------------------------------------------- Simgeler

#[derive(Clone, Copy, PartialEq, Eq, Hash)]
pub enum Bicim {
    /// Windows'un kendi ogeleriyle ayni satir boyunda (16 px) kutucuk
    Kok,
    /// Dolu, yuvarlak koseli kutucukta simge
    Kutu,
    /// Yalnizca renkli simge
    Sade,
}

/// Menulerin istedigi on carpimli 32 bit bitmap. Satir yuksekligini de bu bitmap belirler.
pub fn simge(kod: u32, renk: u32, bicim: Bicim) -> *mut c_void {
    static O: OnceLock<Mutex<HashMap<(u32, u32, Bicim), usize>>> = OnceLock::new();
    let mut o = O.get_or_init(|| Mutex::new(HashMap::new())).lock().unwrap();
    *o.entry((kod, renk, bicim)).or_insert_with(|| unsafe { ciz(kod, renk, bicim) } as usize) as *mut c_void
}

/// (x, y) pikselinin yuvarlak koseli karenin ne kadar icinde kaldigi: 0..1 (kenar yumusatmali).
fn kaplama(x: f32, y: f32, orta: f32, yari: f32, kose: f32) -> f32 {
    let dx = ((x + 0.5 - orta).abs() - (yari - kose)).max(0.0);
    let dy = ((y + 0.5 - orta).abs() - (yari - kose)).max(0.0);
    (kose - (dx * dx + dy * dy).sqrt() + 0.5).clamp(0.0, 1.0)
}

unsafe fn ciz(kod: u32, renk: u32, bicim: Bicim) -> *mut c_void {
    let olcek = GetDpiForSystem().max(96) as f32 / 96.0;
    let px = |n: f32| (n * olcek).round();
    let (tuval, glif) = match bicim {
        Bicim::Kok => (px(16.0) as i32, px(11.0) as i32),
        Bicim::Kutu => (px(28.0) as i32, px(14.0) as i32),
        Bicim::Sade => (px(24.0) as i32, px(16.0) as i32),
    };
    let bi = BITMAPINFOHEADER {
        biSize: 40, biWidth: tuval, biHeight: -tuval, biPlanes: 1, biBitCount: 32, biCompression: 0,
        biSizeImage: 0, biXPelsPerMeter: 0, biYPelsPerMeter: 0, biClrUsed: 0, biClrImportant: 0, renk: 0,
    };
    let mut bitler: *mut c_void = null_mut();
    let dc = CreateCompatibleDC(null_mut());
    let bmp = CreateDIBSection(dc, &bi, 0, &mut bitler, null_mut(), 0);
    if bmp.is_null() {
        DeleteDC(dc);
        return null_mut();
    }
    if kod != 0 {
        let font_var = Path::new("C:\\Windows\\Fonts\\SegoeIcons.ttf").exists();
        let ad: Vec<u16> = (if font_var { "Segoe Fluent Icons" } else { "Segoe MDL2 Assets" }).encode_utf16().chain(Some(0)).collect();
        let font = CreateFontW(-glif, 0, 0, 0, 400, 0, 0, 0, 1, 0, 0, 4, 0, ad.as_ptr());
        let eski_bmp = SelectObject(dc, bmp);
        let eski_font = SelectObject(dc, font);
        SetTextColor(dc, 0x00FF_FFFF);
        SetBkMode(dc, 1);
        let mut r = RECT(0, 0, tuval, tuval);
        let s = [kod as u16];
        DrawTextW(dc, s.as_ptr(), 1, &mut r, 0x1 | 0x4 | 0x20 | 0x100 | 0x800);
        GdiFlush();
        SelectObject(dc, eski_bmp);
        SelectObject(dc, eski_font);
        DeleteObject(font);
    }
    let pikseller = std::slice::from_raw_parts_mut(bitler as *mut u32, (tuval * tuval) as usize);
    let orta = tuval as f32 / 2.0;
    let uste = crate::tema::uste(renk);
    for (i, p) in pikseller.iter_mut().enumerate() {
        let (x, y) = ((i as i32 % tuval) as f32, (i as i32 / tuval) as f32);
        // GDI beyaz uzerine siyah zeminde cizdi: parlaklik = glif kaplamasi
        let g = (*p & 0xFF).max((*p >> 8) & 0xFF).max((*p >> 16) & 0xFF) as f32 / 255.0;
        let kanal = |k: u32| ((renk >> k) & 0xFF) as f32;
        let ust = |k: u32| ((uste >> k) & 0xFF) as f32;
        let (a, kat) = match bicim {
            Bicim::Kok => (kaplama(x, y, orta, orta, px(4.0)), g),
            Bicim::Kutu => (kaplama(x, y, orta, px(12.0), px(6.0)), g),
            // Simgesi olmayan oge: hizayi ve satir yuksekligini koruyan kucuk nokta
            Bicim::Sade if kod == 0 => (kaplama(x, y, orta, px(2.0), px(2.0)) * 0.7, 0.0),
            Bicim::Sade => (g, 0.0),
        };
        let c = |k: u32| ((kanal(k) + (ust(k) - kanal(k)) * kat) * a).round() as u32;
        *p = ((a * 255.0).round() as u32) << 24 | c(16) << 16 | c(8) << 8 | c(0);
    }
    DeleteDC(dc);
    bmp
}
