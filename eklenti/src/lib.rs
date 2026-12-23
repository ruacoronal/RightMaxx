//! RightMaxx - Explorer sag tik menusu eklentisi (IShellExtInit + IContextMenu).
//! Bu DLL yalnizca menuyu cizer; secilen eylemi ayri surecte RightMaxx.exe calistirir.
#![allow(non_snake_case, non_camel_case_types, clippy::missing_safety_doc)]

mod ffi;
mod menu;
mod tema;

use ffi::*;
use menu::{Baglam, Bicim, Dugum};
use std::ffi::{c_void, OsString};
use std::os::windows::ffi::{OsStrExt, OsStringExt};
use std::panic::{catch_unwind, AssertUnwindSafe};
use std::path::{Path, PathBuf};
use std::ptr::{null, null_mut};
use std::sync::atomic::{AtomicU32, AtomicUsize, Ordering};
use std::sync::Mutex;

const CLSID_RIGHTMAXX: GUID = GUID(0x7B1E5C52, 0x3D0A, 0x4F6E, [0x9C, 0x57, 0x5A, 0x61, 0x7A, 0x54, 0x49, 0x4B]);

static MODUL: AtomicUsize = AtomicUsize::new(0);

#[no_mangle]
pub extern "system" fn DllMain(h: *mut c_void, neden: u32, _: *mut c_void) -> i32 {
    if neden == 1 {
        MODUL.store(h as usize, Ordering::SeqCst);
    }
    1
}

fn klasorum() -> PathBuf {
    let mut b = [0u16; 1024];
    let n = unsafe { GetModuleFileNameW(MODUL.load(Ordering::SeqCst) as *mut c_void, b.as_mut_ptr(), 1024) };
    let p = PathBuf::from(OsString::from_wide(&b[..n as usize]));
    p.parent().map(|x| x.to_path_buf()).unwrap_or_default()
}

fn guvenli<F: FnOnce() -> HRESULT>(f: F) -> HRESULT {
    catch_unwind(AssertUnwindSafe(f)).unwrap_or(E_FAIL)
}

// ---------------------------------------------------------------- COM nesnesi

#[derive(Default)]
struct Durum {
    yollar: Vec<PathBuf>,
    klasor: PathBuf,
    arka: bool,
    komutlar: Vec<String>,
}

#[repr(C)]
struct Eklenti {
    vt_init: *const InitVtbl,
    vt_menu: *const MenuVtbl,
    sayac: AtomicU32,
    durum: Mutex<Durum>,
}

#[repr(C)]
struct InitVtbl {
    qi: extern "system" fn(*mut c_void, *const GUID, *mut *mut c_void) -> HRESULT,
    addref: extern "system" fn(*mut c_void) -> u32,
    release: extern "system" fn(*mut c_void) -> u32,
    initialize: extern "system" fn(*mut c_void, *const c_void, *mut c_void, *mut c_void) -> HRESULT,
}

#[repr(C)]
struct MenuVtbl {
    qi: extern "system" fn(*mut c_void, *const GUID, *mut *mut c_void) -> HRESULT,
    addref: extern "system" fn(*mut c_void) -> u32,
    release: extern "system" fn(*mut c_void) -> u32,
    query: extern "system" fn(*mut c_void, *mut c_void, u32, u32, u32, u32) -> HRESULT,
    invoke: extern "system" fn(*mut c_void, *const CMINVOKECOMMANDINFO) -> HRESULT,
    getstr: extern "system" fn(*mut c_void, usize, u32, *mut u32, *mut u8, u32) -> HRESULT,
    ileti: extern "system" fn(*mut c_void, u32, usize, isize) -> HRESULT,
    ileti2: extern "system" fn(*mut c_void, u32, usize, isize, *mut isize) -> HRESULT,
}

static INIT_VT: InitVtbl = InitVtbl { qi: init_qi, addref: init_addref, release: init_release, initialize };
static MENU_VT: MenuVtbl = MenuVtbl { qi: menu_qi, addref: menu_addref, release: menu_release, query, invoke, getstr, ileti, ileti2 };

unsafe fn qi(e: *mut Eklenti, iid: *const GUID, out: *mut *mut c_void) -> HRESULT {
    if out.is_null() || iid.is_null() {
        return E_POINTER;
    }
    *out = null_mut();
    if *iid == IID_IUNKNOWN || *iid == IID_ISHELLEXTINIT {
        *out = e as *mut c_void;
    } else if [IID_ICONTEXTMENU, IID_ICONTEXTMENU2, IID_ICONTEXTMENU3].contains(&*iid) {
        *out = &mut (*e).vt_menu as *mut _ as *mut c_void;
    } else {
        return E_NOINTERFACE;
    }
    (*e).sayac.fetch_add(1, Ordering::SeqCst);
    S_OK
}
unsafe fn birak(e: *mut Eklenti) -> u32 {
    let n = (*e).sayac.fetch_sub(1, Ordering::SeqCst) - 1;
    if n == 0 {
        drop(Box::from_raw(e));
    }
    n
}
fn menuden(p: *mut c_void) -> *mut Eklenti {
    // vt_menu ikinci alan: IContextMenu isaretcisinden nesnenin basina don.
    (p as usize - std::mem::size_of::<usize>()) as *mut Eklenti
}

extern "system" fn init_qi(p: *mut c_void, i: *const GUID, o: *mut *mut c_void) -> HRESULT { unsafe { qi(p as *mut Eklenti, i, o) } }
extern "system" fn init_addref(p: *mut c_void) -> u32 { unsafe { (*(p as *mut Eklenti)).sayac.fetch_add(1, Ordering::SeqCst) + 1 } }
extern "system" fn init_release(p: *mut c_void) -> u32 { unsafe { birak(p as *mut Eklenti) } }
extern "system" fn menu_qi(p: *mut c_void, i: *const GUID, o: *mut *mut c_void) -> HRESULT { unsafe { qi(menuden(p), i, o) } }
extern "system" fn menu_addref(p: *mut c_void) -> u32 { unsafe { (*menuden(p)).sayac.fetch_add(1, Ordering::SeqCst) + 1 } }
extern "system" fn menu_release(p: *mut c_void) -> u32 { unsafe { birak(menuden(p)) } }

// ---------------------------------------------------------------- IShellExtInit

unsafe fn secimi_oku(veri: *mut c_void) -> Vec<PathBuf> {
    let mut sonuc = Vec::new();
    let bicim = FORMATETC { cf: 15, ptd: null(), aspect: 1, lindex: -1, tymed: 1 };
    let mut m = STGMEDIUM { tymed: 0, veri: null_mut(), punk: null_mut() };
    let vt = *(veri as *const *const DataObjectVtbl);
    if ((*vt).get_data)(veri, &bicim, &mut m) < 0 {
        return sonuc;
    }
    let n = DragQueryFileW(m.veri, 0xFFFF_FFFF, null_mut(), 0);
    for i in 0..n {
        let uz = DragQueryFileW(m.veri, i, null_mut(), 0) as usize;
        let mut b = vec![0u16; uz + 1];
        DragQueryFileW(m.veri, i, b.as_mut_ptr(), b.len() as u32);
        b.truncate(uz);
        sonuc.push(PathBuf::from(OsString::from_wide(&b)));
    }
    ReleaseStgMedium(&mut m);
    sonuc
}

extern "system" fn initialize(p: *mut c_void, pidl: *const c_void, veri: *mut c_void, _: *mut c_void) -> HRESULT {
    guvenli(|| unsafe {
        let e = &*(p as *mut Eklenti);
        let mut d = Durum::default();
        if !veri.is_null() {
            d.yollar = secimi_oku(veri);
        }
        if d.yollar.is_empty() {
            if pidl.is_null() {
                return E_INVALIDARG;
            }
            let mut b = vec![0u16; 32768];
            if SHGetPathFromIDListEx(pidl, b.as_mut_ptr(), b.len() as u32, 0) == 0 {
                return E_INVALIDARG;
            }
            let n = b.iter().position(|&c| c == 0).unwrap_or(0);
            if n == 0 {
                return E_INVALIDARG;
            }
            d.klasor = PathBuf::from(OsString::from_wide(&b[..n]));
            d.arka = true;
        } else {
            let ilk = &d.yollar[0];
            d.klasor = ilk.parent().unwrap_or(ilk).to_path_buf();
        }
        *e.durum.lock().unwrap() = d;
        S_OK
    })
}

// ---------------------------------------------------------------- IContextMenu

fn genis(s: &str) -> Vec<u16> {
    s.encode_utf16().chain(Some(0)).collect()
}

struct Kurucu {
    ilk: u32,
    son: u32,
    komutlar: Vec<String>,
    /// None: satirlarin kendi renkleri
    tema: Option<tema::Tema>,
    menuler: Vec<usize>,
    /// Yaninda onay imi duracak eylem: secili dil
    imli: String,
}

impl Kurucu {
    /// Gorunen dugumleri hmenu'nun sonuna ekler; eklenen komut/alt menu sayisini dondurur.
    /// Ayrac ve bolum basliklari, arkalarindan gorunen bir oge gelirse yazilir.
    unsafe fn ekle(&mut self, hmenu: *mut c_void, dugumler: &[Dugum], b: &Baglam, bicim: Bicim) -> u32 {
        let (mut sayi, mut ayrac_bekliyor, mut bolum): (u32, bool, Option<&str>) = (0, false, None);
        for d in dugumler {
            if d.ayrac || d.bolum {
                ayrac_bekliyor = sayi > 0;
                bolum = d.bolum.then_some(d.baslik.as_str());
                continue;
            }
            if !b.uyar(&d.kosul) {
                continue;
            }
            let mut alt = null_mut();
            if d.eylem.is_empty() {
                alt = CreatePopupMenu();
                if self.ekle(alt, &d.cocuklar, b, Bicim::Sade) == 0 {
                    DestroyMenu(alt);
                    continue;
                }
            }
            if ayrac_bekliyor {
                ayrac(hmenu, SONA);
                ayrac_bekliyor = false;
            }
            if let Some(m) = bolum.take() {
                self.baslik(hmenu, m);
            }
            if !self.oge(hmenu, SONA, d, alt, bicim) {
                break;
            }
            sayi += 1;
        }
        sayi
    }

    /// Tiklanamayan bolum basligi. Kimlik alir: Explorer bir alt menunun kime ait oldugunu
    /// ilk ogesinin kimliginden anlar.
    unsafe fn baslik(&mut self, hmenu: *mut c_void, metin: &str) {
        let baslik = genis(metin);
        let mut mii: MENUITEMINFOW = std::mem::zeroed();
        mii.cbSize = std::mem::size_of::<MENUITEMINFOW>() as u32;
        mii.fMask = MIIM_STRING | MIIM_STATE;
        mii.fState = 0x3; // MFS_DISABLED
        let kimlik = self.ilk + self.komutlar.len() as u32;
        if kimlik <= self.son {
            mii.fMask |= MIIM_ID;
            mii.wID = kimlik;
            self.komutlar.push(String::new());
        }
        mii.dwTypeData = baslik.as_ptr() as *mut u16;
        InsertMenuItemW(hmenu, SONA, 1, &mii);
    }

    /// Tek oge ekler. Kimlik araligi dolduysa alt menuyu serbest birakip false dondurur.
    unsafe fn oge(&mut self, hmenu: *mut c_void, konum: u32, d: &Dugum, alt: *mut c_void, bicim: Bicim) -> bool {
        let kimlik = self.ilk + self.komutlar.len() as u32;
        if kimlik > self.son {
            if !alt.is_null() {
                DestroyMenu(alt);
            }
            return false;
        }
        self.komutlar.push(d.eylem.clone());
        let baslik = genis(&d.baslik);
        let imli = d.eylem == self.imli;
        let mut mii: MENUITEMINFOW = std::mem::zeroed();
        mii.cbSize = std::mem::size_of::<MENUITEMINFOW>() as u32;
        mii.fMask = MIIM_STRING | MIIM_ID | MIIM_BITMAP;
        mii.wID = kimlik;
        mii.dwTypeData = baslik.as_ptr() as *mut u16;
        if imli {
            mii.fMask |= MIIM_STATE;
            mii.fState = 0x8; // MFS_CHECKED
        }
        let renk = match (self.tema, bicim) {
            (None, _) => d.renk,
            (Some(t), Bicim::Sade) => t.simge,
            (Some(t), _) => t.vurgu,
        };
        mii.hbmpItem = menu::simge(d.simge, renk, bicim);
        if !alt.is_null() {
            mii.fMask |= MIIM_SUBMENU;
            mii.hSubMenu = alt;
            self.menuler.push(alt as usize);
        }
        InsertMenuItemW(hmenu, konum, 1, &mii);
        true
    }
}

/// InsertMenuItemW'de "sona ekle" anlamina gelen konum.
const SONA: u32 = u32::MAX;

unsafe fn ayrac(hmenu: *mut c_void, konum: u32) {
    let mut mii: MENUITEMINFOW = std::mem::zeroed();
    mii.cbSize = std::mem::size_of::<MENUITEMINFOW>() as u32;
    mii.fMask = MIIM_FTYPE;
    mii.fType = 0x800;
    InsertMenuItemW(hmenu, konum, 1, &mii);
}

extern "system" fn query(p: *mut c_void, hmenu: *mut c_void, indeks: u32, ilk: u32, son: u32, bayrak: u32) -> HRESULT {
    guvenli(|| unsafe {
        // CMF_DEFAULTONLY | CMF_VERBSONLY | CMF_NOVERBS: cift tik ve kisayol menulerine karisma.
        if bayrak & (0x1 | 0x2 | 0x8) != 0 {
            return S_OK;
        }
        let e = &*menuden(p);
        let mut d = e.durum.lock().unwrap();
        let taban = klasorum();
        let en = menu::ingilizce(&taban);
        let agac = menu::yukle(&taban, en);
        let shift = bayrak & 0x100 != 0;
        let b = Baglam::yeni(&d.yollar, &d.klasor, d.arka, shift, &taban);
        let renkler = tema::Tema::windows();
        let mut k = Kurucu { ilk, son, komutlar: Vec::new(), tema: (!agac.kategori_rengi).then_some(renkler), menuler: Vec::new(), imli: format!("sistem.dil:{}", menu::dil_secimi(&taban)) };
        // Her sey tek bir ust ogenin altinda: Windows'un kendi menusu oldugu gibi kalir.
        let alt = CreatePopupMenu();
        let sonlar = menu::son_kullanilan(&taban, &agac.dugumler, &b, 4);
        let mut n = 0;
        if !sonlar.is_empty() {
            let m = "Son kullandıkların";
            k.baslik(alt, if en { menu::cevir(m) } else { m });
            n = k.ekle(alt, &sonlar, &b, Bicim::Sade);
            ayrac(alt, SONA);
        }
        n += k.ekle(alt, &agac.dugumler, &b, Bicim::Kutu);
        let kok = Dugum { baslik: "RightMaxx".into(), simge: 0xE945, renk: 0x0F6CBD, ..Default::default() };
        if n == 0 {
            DestroyMenu(alt);
            return S_OK;
        }
        if !k.oge(hmenu, indeks, &kok, alt, Bicim::Kok) {
            return S_OK;
        }
        tema::menuleri_kaydet(std::mem::take(&mut k.menuler), renkler.vurgu);
        let sayi = k.komutlar.len() as i32;
        d.komutlar = k.komutlar;
        sayi
    })
}

extern "system" fn invoke(p: *mut c_void, ici: *const CMINVOKECOMMANDINFO) -> HRESULT {
    guvenli(|| unsafe {
        if ici.is_null() || ((*ici).lpVerb as usize) >> 16 != 0 {
            return E_FAIL;
        }
        let e = &*menuden(p);
        let d = e.durum.lock().unwrap();
        let eylem = match d.komutlar.get((*ici).lpVerb as usize & 0xFFFF) {
            Some(s) if !s.is_empty() => s.clone(),
            _ => return E_FAIL,
        };
        match baslat(&eylem, &d) {
            Ok(()) => S_OK,
            Err(_) => E_FAIL,
        }
    })
}

/// Eylemi ve secimi gecici dosyaya yazip RightMaxx.exe'yi baslatir.
/// Dosya kullanmak komut satiri uzunluk sinirini ve tirnak sorunlarini ortadan kaldirir.
fn baslat(eylem: &str, d: &Durum) -> std::io::Result<()> {
    static SIRA: AtomicU32 = AtomicU32::new(0);
    let mut metin = format!("{}\n{}\n", eylem, if d.arka { "arka" } else { "secim" });
    metin.push_str(&d.klasor.to_string_lossy());
    metin.push('\n');
    for y in &d.yollar {
        metin.push_str(&y.to_string_lossy());
        metin.push('\n');
    }
    let ad = format!("rightmaxx-{}-{}-{}.txt", std::process::id(), unsafe { GetTickCount64() }, SIRA.fetch_add(1, Ordering::SeqCst));
    let liste = std::env::temp_dir().join(ad);
    std::fs::write(&liste, metin)?;
    let mut arg = OsString::from("@");
    arg.push(&liste);
    let cocuk = std::process::Command::new(klasorum().join("RightMaxx.exe")).arg(arg).spawn();
    match cocuk {
        Ok(c) => {
            unsafe { AllowSetForegroundWindow(c.id()) };
            Ok(())
        }
        Err(e) => {
            let _ = std::fs::remove_file(&liste);
            Err(e)
        }
    }
}

/// IContextMenu2/3: Explorer alt menu acilislarini buradan bildirir.
extern "system" fn ileti(_: *mut c_void, m: u32, w: usize, _: isize) -> HRESULT {
    guvenli(|| {
        const WM_INITMENUPOPUP: u32 = 0x117;
        if m == WM_INITMENUPOPUP {
            tema::menu_aciliyor(w);
        }
        S_OK
    })
}
extern "system" fn ileti2(p: *mut c_void, m: u32, w: usize, l: isize, sonuc: *mut isize) -> HRESULT {
    const WM_MENUCHAR: u32 = 0x120;
    if !sonuc.is_null() {
        unsafe { *sonuc = 0 };
    }
    // Harfle secimi Windows'a birak.
    if m == WM_MENUCHAR { 1 } else { ileti(p, m, w, l) }
}

extern "system" fn getstr(_: *mut c_void, _: usize, _: u32, _: *mut u32, _: *mut u8, _: u32) -> HRESULT {
    E_NOTIMPL
}

// ---------------------------------------------------------------- Sinif fabrikasi

#[repr(C)]
struct FabrikaVtbl {
    qi: extern "system" fn(*mut c_void, *const GUID, *mut *mut c_void) -> HRESULT,
    addref: extern "system" fn(*mut c_void) -> u32,
    release: extern "system" fn(*mut c_void) -> u32,
    create: extern "system" fn(*mut c_void, *mut c_void, *const GUID, *mut *mut c_void) -> HRESULT,
    lock: extern "system" fn(*mut c_void, i32) -> HRESULT,
}
#[repr(C)]
struct Fabrika(*const FabrikaVtbl);
unsafe impl Sync for Fabrika {}
static FABRIKA_VT: FabrikaVtbl = FabrikaVtbl { qi: f_qi, addref: f_ref, release: f_ref, create: f_create, lock: f_lock };
static FABRIKA: Fabrika = Fabrika(&FABRIKA_VT);

extern "system" fn f_qi(p: *mut c_void, iid: *const GUID, out: *mut *mut c_void) -> HRESULT {
    unsafe {
        if out.is_null() || iid.is_null() {
            return E_POINTER;
        }
        if *iid == IID_IUNKNOWN || *iid == IID_ICLASSFACTORY {
            *out = p;
            return S_OK;
        }
        *out = null_mut();
        E_NOINTERFACE
    }
}
extern "system" fn f_ref(_: *mut c_void) -> u32 { 1 }
extern "system" fn f_lock(_: *mut c_void, _: i32) -> HRESULT { S_OK }
extern "system" fn f_create(_: *mut c_void, dis: *mut c_void, iid: *const GUID, out: *mut *mut c_void) -> HRESULT {
    if !dis.is_null() {
        return CLASS_E_NOAGGREGATION;
    }
    guvenli(|| unsafe {
        let e = Box::into_raw(Box::new(Eklenti {
            vt_init: &INIT_VT,
            vt_menu: &MENU_VT,
            sayac: AtomicU32::new(1),
            durum: Mutex::new(Durum::default()),
        }));
        let hr = qi(e, iid, out);
        birak(e);
        hr
    })
}

#[no_mangle]
pub unsafe extern "system" fn DllGetClassObject(clsid: *const GUID, iid: *const GUID, out: *mut *mut c_void) -> HRESULT {
    if clsid.is_null() || *clsid != CLSID_RIGHTMAXX {
        return CLASS_E_CLASSNOTAVAILABLE;
    }
    f_qi(&FABRIKA as *const _ as *mut c_void, iid, out)
}

/// Simge onbellegi surec boyunca yasar; DLL'i bosaltmaya izin verme.
#[no_mangle]
pub extern "system" fn DllCanUnloadNow() -> HRESULT {
    1
}

pub(crate) fn oznitelik(p: &Path) -> u32 {
    let w: Vec<u16> = p.as_os_str().encode_wide().chain(Some(0)).collect();
    unsafe { GetFileAttributesW(w.as_ptr()) }
}
