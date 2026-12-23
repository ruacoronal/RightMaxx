//! Windows vurgu/kenarlik rengi: simge kutulari ve alt menulerin kenarligi.
use crate::ffi::*;
use std::cell::{Cell, RefCell};
use std::ffi::c_void;
use std::ptr::null_mut;
use std::sync::atomic::{AtomicI32, Ordering};

#[derive(Clone, Copy)]
pub struct Tema {
    /// Kutularin ve kenarligin rengi (0xRRGGBB)
    pub vurgu: u32,
    /// Zemin uzerine dogrudan cizilen simgelerin rengi
    pub simge: u32,
}

fn genis(s: &str) -> Vec<u16> {
    s.encode_utf16().chain(Some(0)).collect()
}

/// HKCU'dan en fazla N bayt okur; deger yoksa None.
fn oku<const N: usize>(yol: &str, ad: &str) -> Option<[u8; N]> {
    let (mut b, mut n) = ([0u8; N], N as u32);
    const RRF_RT_ANY: u32 = 0xFFFF;
    let hkcu = 0x8000_0001u32 as i32 as isize as *mut c_void;
    let hr = unsafe { RegGetValueW(hkcu, genis(yol).as_ptr(), genis(ad).as_ptr(), RRF_RT_ANY, null_mut(), b.as_mut_ptr() as *mut c_void, &mut n) };
    (hr == 0 && n as usize == N).then_some(b)
}

impl Tema {
    pub fn windows() -> Self {
        let rgb = |b: &[u8]| (b[0] as u32) << 16 | (b[1] as u32) << 8 | b[2] as u32;
        // AccentColor bellekte R,G,B,A sirasindadir.
        let vurgu = oku::<4>("Software\\Microsoft\\Windows\\DWM", "AccentColor").map_or(0x0078D4, |b| rgb(&b));
        let acik = oku::<4>("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", "AppsUseLightTheme").map_or(true, |b| b[0] != 0);
        // Onizleme koyu temayi yalniz kendi surecinde acar; eklentiye bu degiskenle bildirir.
        let acik = std::env::var("RIGHTMAXX_TEMA").map_or(acik, |t| t != "koyu");
        // Palet: 3 acik ton, vurgu, 3 koyu ton. Koyu temada acik, acik temada koyu ton okunur.
        let simge = oku::<32>("Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Accent", "AccentPalette")
            .map_or(vurgu, |b| if acik { rgb(&b[16..]) } else { rgb(&b[4..]) });
        Tema { vurgu, simge }
    }
}

/// Renk uzerinde okunacak yazi rengi: acik zeminde siyah, koyuda beyaz.
pub fn uste(renk: u32) -> u32 {
    let k = |b: u32| ((renk >> b) & 0xFF) as f32;
    if k(16) * 0.299 + k(8) * 0.587 + k(0) * 0.114 > 165.0 { 0x000000 } else { 0xFFFFFF }
}

// ---------------------------------------------------------------- Kenarlik

thread_local! {
    /// Bu is parcaciginda acik olan RightMaxx alt menuleri ve kenarlik rengi
    static MENULER: RefCell<(Vec<usize>, u32)> = const { RefCell::new((Vec::new(), 0)) };
    static DENEME: Cell<u32> = const { Cell::new(0) };
}
static SON_SONUC: AtomicI32 = AtomicI32::new(i32::MIN);

/// Testler icin: son kenarlik denemesinin HRESULT'u (hic denenmediyse i32::MIN).
#[no_mangle]
pub extern "system" fn RightMaxxKenarlikSonucu() -> i32 {
    SON_SONUC.load(Ordering::SeqCst)
}

pub fn menuleri_kaydet(l: Vec<usize>, renk: u32) {
    MENULER.with(|m| *m.borrow_mut() = (l, renk));
}

/// WM_INITMENUPOPUP geldiginde menu penceresi henuz yoktur; menu dongusunun islettigi
/// kisa bir zamanlayiciyla pencere olusur olusmaz kenarligi boyar.
pub fn menu_aciliyor(hmenu: usize) {
    if MENULER.with(|m| m.borrow().0.contains(&hmenu)) {
        DENEME.with(|d| d.set(0));
        unsafe { SetTimer(null_mut(), 0, 10, zaman) };
    }
}

extern "system" fn zaman(_: *mut c_void, _: u32, kimlik: usize, _: u32) {
    let _ = std::panic::catch_unwind(|| unsafe {
        let n = DENEME.with(|d| {
            d.set(d.get() + 1);
            d.get()
        });
        if boya() || n > 20 {
            KillTimer(null_mut(), kimlik);
        }
    });
}

/// dwmapi calisma aninda yuklenir: Rust'in GNU baglayicisinda kitapligi bulunmaz.
unsafe fn kenarlik(h: *mut c_void, bgr: u32) -> HRESULT {
    const DWMWA_BORDER_COLOR: u32 = 34;
    type Islev = extern "system" fn(*mut c_void, u32, *const c_void, u32) -> HRESULT;
    let f = GetProcAddress(LoadLibraryW(genis("dwmapi.dll").as_ptr()), c"DwmSetWindowAttribute".as_ptr() as *const u8);
    if f.is_null() {
        return E_NOTIMPL;
    }
    std::mem::transmute::<*mut c_void, Islev>(f)(h, DWMWA_BORDER_COLOR, &bgr as *const u32 as *const c_void, 4)
}

/// Bu is parcaciginin menu pencerelerinden yalniz bize ait olanlari boyar.
unsafe fn boya() -> bool {
    const MN_GETHMENU: u32 = 0x1E1;
    let (menuler, renk) = MENULER.with(|m| m.borrow().clone());
    let bgr = (renk & 0xFF) << 16 | (renk & 0xFF00) | renk >> 16;
    let (sinif, ben, mut h, mut oldu) = (genis("#32768"), GetCurrentThreadId(), null_mut(), false);
    loop {
        h = FindWindowExW(null_mut(), h, sinif.as_ptr(), null_mut());
        if h.is_null() {
            return oldu;
        }
        if GetWindowThreadProcessId(h, null_mut()) == ben && menuler.contains(&(SendMessageW(h, MN_GETHMENU, 0, 0) as usize)) {
            SON_SONUC.store(kenarlik(h, bgr), Ordering::SeqCst);
            oldu = true;
        }
    }
}
