//! Gerekli Win32/COM tanimlari (harici crate kullanmadan).
use std::ffi::c_void;

pub type HRESULT = i32;
pub const S_OK: HRESULT = 0;
pub const E_NOTIMPL: HRESULT = 0x8000_4001u32 as i32;
pub const E_NOINTERFACE: HRESULT = 0x8000_4002u32 as i32;
pub const E_POINTER: HRESULT = 0x8000_4003u32 as i32;
pub const E_FAIL: HRESULT = 0x8000_4005u32 as i32;
pub const E_INVALIDARG: HRESULT = 0x8007_0057u32 as i32;
pub const CLASS_E_NOAGGREGATION: HRESULT = 0x8004_0110u32 as i32;
pub const CLASS_E_CLASSNOTAVAILABLE: HRESULT = 0x8004_0111u32 as i32;

#[repr(C)]
#[derive(Clone, Copy, PartialEq)]
pub struct GUID(pub u32, pub u16, pub u16, pub [u8; 8]);

const OLE: [u8; 8] = [0xC0, 0, 0, 0, 0, 0, 0, 0x46];
pub const IID_IUNKNOWN: GUID = GUID(0, 0, 0, OLE);
pub const IID_ICLASSFACTORY: GUID = GUID(1, 0, 0, OLE);
pub const IID_ISHELLEXTINIT: GUID = GUID(0x000214E8, 0, 0, OLE);
pub const IID_ICONTEXTMENU: GUID = GUID(0x000214E4, 0, 0, OLE);
pub const IID_ICONTEXTMENU2: GUID = GUID(0x000214F4, 0, 0, OLE);
pub const IID_ICONTEXTMENU3: GUID = GUID(0xBCFCE0A0, 0xEC17, 0x11D0, [0x8D, 0x10, 0x00, 0xA0, 0xC9, 0x0F, 0x27, 0x19]);

#[repr(C)]
pub struct FORMATETC {
    pub cf: u16,
    pub ptd: *const c_void,
    pub aspect: u32,
    pub lindex: i32,
    pub tymed: u32,
}
#[repr(C)]
pub struct STGMEDIUM {
    pub tymed: u32,
    pub veri: *mut c_void,
    pub punk: *mut c_void,
}
#[repr(C)]
pub struct DataObjectVtbl {
    pub qi: *const c_void,
    pub addref: *const c_void,
    pub release: *const c_void,
    pub get_data: extern "system" fn(*mut c_void, *const FORMATETC, *mut STGMEDIUM) -> HRESULT,
}
#[repr(C)]
pub struct CMINVOKECOMMANDINFO {
    pub cbSize: u32,
    pub fMask: u32,
    pub hwnd: *mut c_void,
    pub lpVerb: *const u8,
    pub lpParameters: *const u8,
    pub lpDirectory: *const u8,
    pub nShow: i32,
    pub dwHotKey: u32,
    pub hIcon: *mut c_void,
}

pub const MIIM_STATE: u32 = 0x1;
pub const MIIM_ID: u32 = 0x2;
pub const MIIM_SUBMENU: u32 = 0x4;
pub const MIIM_STRING: u32 = 0x40;
pub const MIIM_BITMAP: u32 = 0x80;
pub const MIIM_FTYPE: u32 = 0x100;

#[repr(C)]
pub struct MENUITEMINFOW {
    pub cbSize: u32,
    pub fMask: u32,
    pub fType: u32,
    pub fState: u32,
    pub wID: u32,
    pub hSubMenu: *mut c_void,
    pub hbmpChecked: *mut c_void,
    pub hbmpUnchecked: *mut c_void,
    pub dwItemData: usize,
    pub dwTypeData: *mut u16,
    pub cch: u32,
    pub hbmpItem: *mut c_void,
}

#[repr(C)]
pub struct BITMAPINFOHEADER {
    pub biSize: u32,
    pub biWidth: i32,
    pub biHeight: i32,
    pub biPlanes: u16,
    pub biBitCount: u16,
    pub biCompression: u32,
    pub biSizeImage: u32,
    pub biXPelsPerMeter: i32,
    pub biYPelsPerMeter: i32,
    pub biClrUsed: u32,
    pub biClrImportant: u32,
    pub renk: u32,
}
#[repr(C)]
pub struct RECT(pub i32, pub i32, pub i32, pub i32);

#[link(name = "user32")]
extern "system" {
    pub fn CreatePopupMenu() -> *mut c_void;
    pub fn DestroyMenu(h: *mut c_void) -> i32;
    pub fn InsertMenuItemW(h: *mut c_void, konum: u32, konumla: i32, m: *const MENUITEMINFOW) -> i32;
    pub fn AllowSetForegroundWindow(pid: u32) -> i32;
    pub fn GetDpiForSystem() -> u32;
    pub fn SetTimer(h: *mut c_void, kimlik: usize, ms: u32, f: extern "system" fn(*mut c_void, u32, usize, u32)) -> usize;
    pub fn KillTimer(h: *mut c_void, kimlik: usize) -> i32;
    pub fn FindWindowExW(ust: *mut c_void, sonra: *mut c_void, sinif: *const u16, ad: *const u16) -> *mut c_void;
    pub fn GetWindowThreadProcessId(h: *mut c_void, pid: *mut u32) -> u32;
    pub fn SendMessageW(h: *mut c_void, m: u32, w: usize, l: isize) -> isize;
    pub fn DrawTextW(dc: *mut c_void, s: *const u16, n: i32, r: *mut RECT, f: u32) -> i32;
}
#[link(name = "gdi32")]
extern "system" {
    pub fn CreateCompatibleDC(dc: *mut c_void) -> *mut c_void;
    pub fn DeleteDC(dc: *mut c_void) -> i32;
    pub fn SelectObject(dc: *mut c_void, o: *mut c_void) -> *mut c_void;
    pub fn DeleteObject(o: *mut c_void) -> i32;
    pub fn SetTextColor(dc: *mut c_void, c: u32) -> u32;
    pub fn SetBkMode(dc: *mut c_void, m: i32) -> i32;
    pub fn GdiFlush() -> i32;
    pub fn CreateDIBSection(dc: *mut c_void, b: *const BITMAPINFOHEADER, u: u32, bits: *mut *mut c_void, s: *mut c_void, o: u32) -> *mut c_void;
    pub fn CreateFontW(h: i32, w: i32, e: i32, o: i32, kalin: i32, i: u32, u: u32, s: u32, cs: u32, op: u32, cp: u32, q: u32, pf: u32, ad: *const u16) -> *mut c_void;
}
#[link(name = "kernel32")]
extern "system" {
    pub fn GetModuleFileNameW(h: *mut c_void, b: *mut u16, n: u32) -> u32;
    pub fn GetFileAttributesW(p: *const u16) -> u32;
    pub fn GetTickCount64() -> u64;
    pub fn GetUserDefaultUILanguage() -> u16;
    pub fn GetCurrentThreadId() -> u32;
    pub fn LoadLibraryW(ad: *const u16) -> *mut c_void;
    pub fn GetProcAddress(h: *mut c_void, ad: *const u8) -> *mut c_void;
}
#[link(name = "shell32")]
extern "system" {
    pub fn DragQueryFileW(h: *mut c_void, i: u32, b: *mut u16, n: u32) -> u32;
    pub fn SHGetPathFromIDListEx(pidl: *const c_void, b: *mut u16, n: u32, o: u32) -> i32;
}
#[link(name = "ole32")]
extern "system" {
    pub fn ReleaseStgMedium(m: *mut STGMEDIUM);
}
#[link(name = "advapi32")]
extern "system" {
    pub fn RegGetValueW(k: *mut c_void, yol: *const u16, ad: *const u16, f: u32, t: *mut u32, veri: *mut c_void, n: *mut u32) -> i32;
}
