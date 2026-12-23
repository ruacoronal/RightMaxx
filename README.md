# RightMaxx

[Türkçe](BENIOKU.md)

Adds a single **RightMaxx** submenu to the right-click menu: 645 commands that change with what you select. Windows' own items are left alone.

![The RightMaxx menu: Turkish in light theme, English in dark theme](onizleme.png)

## Install

Download `RightMaxx-Setup.exe` from the [latest release](../../releases/latest) and run it. You need 64-bit Windows 10/11 (ARM is not supported).
It asks for no administrator rights and installs into `%USERPROFILE%\RightMaxx`. Install updates the same way; an edited menu is backed up.

The file is not digitally signed, so Windows may show "Windows protected your PC" the first time you open it.

**Remove:** Windows Settings > Apps > Installed apps > RightMaxx. Your backups and edited menu are kept.

**Silent install:** `RightMaxx-Setup.exe /sessiz [/hedef=folder]`; to remove, `/kaldir /sessiz`.

### Build from source

You need [Rust](https://rustup.rs) (tested with the `x86_64-pc-windows-gnu` toolchain). The C# compiler comes with Windows.

```powershell
powershell -ExecutionPolicy Bypass -File .\derle.ps1
.\cikti\RightMaxx-Setup.exe
```

## Usage

- **Language:** Turkish if Windows is in Turkish, otherwise English. You can also choose under RightMaxx > Dil / Language.
- **Colour:** the tiles and the menu border use the Windows accent colour. For a colour per category, change `@renk windows` to `@renk kategori` in `menu.txt`.
- **Add your own command:** RightMaxx > Edit this menu. It applies as soon as you save.
- **Recently used:** the last four commands that fit the selection stay at the top. Delete `veri\son.txt` to reset the list.
- **Development:** translations are in `dil`, tests in `test`.

If the short Windows 11 right-click menu is on, RightMaxx appears under "Show more options".

Some commands only appear when the program they need is installed (ffmpeg, Ghostscript, 7-Zip, Git, Office, Node, Docker...).
Office conversions open Word, Excel or PowerPoint invisibly, so they can take 10-60 seconds.

Conversions never overwrite the original; the new file goes next to it. Text files are changed in place, and earlier versions are kept in
`RightMaxx\veri\yedek`. Moves and renames can be undone.

## License

[MIT](LICENSE)

## Commands

### Image

- **Convert**
  - PNG
  - JPG
  - WebP
  - JPEG XL
  - AVIF
  - BMP
  - GIF
  - TIFF
  - ICO (multi-size icon)
- **Resize**
  - Enlarge 2x
  - 75%
  - 50%
  - 25%
  - Max 3840 px
  - Max 1920 px
  - Max 1280 px
  - Max 800 px
  - Thumbnail (256 px)
  - Custom...
- **Social media size**
  - Square post (1080x1080)
  - Portrait post (1080x1350)
  - Story / Reels (1080x1920)
  - YouTube thumbnail (1280x720)
  - Share image (1200x630)
  - Cover photo (1500x500)
  - Pad to square with blurred background
  - Make 9:16 with blurred background
  - Make 16:9 with blurred background
- **Rotate and flip**
  - Right 90°
  - Left 90°
  - 180°
  - Flip horizontally
  - Flip vertically
- **Crop**
  - Square (centre)
  - 16:9
  - 9:16 (story)
  - 4:5 (post)
  - Trim empty borders
  - Pad to square (white background)
  - Split into 3 (side by side)
  - Split into 4 (2x2)
  - Split into 9 (3x3)
- **Effect**
  - Auto fix (colour and light)
  - Make it look scanned
  - Sharpen
  - Boost colours
  - Black and white
  - Sepia
  - Invert colours
  - Increase brightness
  - Increase contrast
  - Blur
  - Warm tones
  - Cool tones
  - Darken edges (vignette)
  - Pixelate
  - Round corners
  - Add border
  - Polaroid frame
  - Add shadow
  - Make white background transparent
- Compress (quality 80)
- Compress more (quality 60)
- Shrink to target size (KB)...
- Shrink PNG (256 colours)

*Combine and create*

- Add text watermark...
- Add logo...
- Join side by side
- Join top to bottom
- Make a collage (grid)
- Make one PDF
- GIF animation from images
- Create favicon set (16-512 px)

*Read and inspect*

- Copy text in image (OCR)
- Save text in image as .txt (OCR)
- Copy dominant colours
- Create colour palette image
- Read QR code
- Show difference between two images
- Remove EXIF/location data
- Image details
- Set as desktop background

### Video

- **Convert**
  - MP4 (H.264, plays everywhere)
  - MP4 (graphics card, fast)
  - MP4 (H.265, small file)
  - WebM
  - MKV (no re-encoding)
  - GIF
  - GIF: chosen range...
  - Animated WebP
- **Compress**
  - Light
  - Medium
  - Strong
  - Under 16 MB (WhatsApp)
  - Under 25 MB (email)
  - Target size (MB)...
- **Resolution**
  - 1080p
  - 720p
  - 480p
  - Vertical 9:16 (centre crop)
  - Vertical 9:16 (blurred background)
  - Crop black bars
  - Make 30 fps
  - Smooth to 60 fps (slow)
- **Speed**
  - 0.5x
  - 1.5x
  - 2x
  - 4x
- **Rotate**
  - Right 90°
  - Left 90°
  - 180°
- **Improve picture**
  - Stabilise
  - Reduce noise
  - Brighten
  - Boost colours
  - Sharpen
  - Black and white

*Trim and join*

- Trim (start - end)...
- Join
- Split into equal parts...
- **Split by seconds**
  - 30-second parts
  - 60-second parts
  - Custom...
- Play in reverse
- Make boomerang
- Loop...
- Add text...
- Add logo...

*Audio*

- Extract audio: MP3
- Extract audio: WAV
- Mute
- Normalise volume
- Replace audio...

*Frames and subtitles*

- Save cover frame (JPG)
- Save last frame (JPG)
- Save a frame from each scene
- Save a frame every second
- Contact sheet (4x4)
- Burn in subtitles (.srt with same name)
- Add subtitles as a track (.srt)
- Extract subtitles as .srt
- Remove tags and location data
- Video details

### Audio

- MP3 (320 kbps)
- MP3 (128 kbps, small)
- WAV
- FLAC
- M4A (AAC)
- OGG
- Opus
- Make ringtone (30 s, .m4r)

*Edit*

- Trim (start - end)...
- Join
- Split into equal parts...
- Split at silences
- **Clean up and enhance**
  - Reduce noise
  - Make speech clearer
  - Boost bass
  - Boost treble
  - Reduce vocals (karaoke)
- **Speed and pitch**
  - 0.75x
  - 1.25x
  - 1.5x
  - 2x
  - Raise pitch by 2 semitones
  - Lower pitch by 2 semitones
  - Play backwards
- Normalise volume
- Increase volume (+6 dB)
- Trim silence at start/end
- Convert to mono
- Add fade in/out

*Tags and artwork*

- Write tags (title, artist)...
- Rename from tags
- Extract cover art
- Remove tags
- Waveform image
- Spectrum image
- Make waveform video
- Audio details

### PDF

- Join
- Split into pages
- Extract page range...
- Delete pages...
- Split every N pages...
- **Page layout**
  - Rotate right
  - Rotate left
  - Turn upside down
  - Reverse page order
  - Odd pages only
  - Even pages only
  - Make all pages A4
  - 2 pages per sheet
  - 4 pages per sheet
- Add page numbers
- Add text watermark...

*Shrink*

- Compress (balanced)
- Compress (smallest)
- Convert to greyscale

*Convert*

- PNG pages
- JPG pages
- Convert to text (.txt)
- Make one long image
- Read scanned PDF (OCR)

*Password*

- Set password...
- Remove password (you must know it)...
- PDF details

### Office

- Make PDF
- Extract text (.txt)
- Extract images
- Merge documents

*Convert*

- Convert to new format (.docx, .xlsx, .pptx)
- Make HTML page
- Save sheets as CSV
- Save slides as PNG

*Information*

- Document details
- Remove author and company data

### Text

- **Encoding and line endings**
  - Convert to UTF-8
  - Convert to UTF-8 (BOM)
  - Convert to Windows-1254
  - Line endings: Windows (CRLF)
  - Line endings: Unix (LF)
  - Tab → 4 spaces
- **Line tools**
  - Sort A-Z
  - Sort Z-A
  - Remove duplicate lines
  - Remove blank lines
  - Remove trailing spaces
  - Reverse lines
  - Add line numbers
  - Shuffle
  - Add to start of each line...
  - Add to end of each line...
- **Letters and characters**
  - UPPER CASE
  - lower case
  - Title Case
  - Simplify Turkish characters
  - Remove extra spaces
  - URL-encode lines
  - URL-decode
  - Escape for HTML
  - Unescape HTML
- **Extract from text**
  - Email addresses
  - Web addresses
  - Phone numbers
  - IP addresses
  - Error lines
  - Most common words
- Find and replace...
- Replace with regex...
- Search in text...
- Statistics (lines/words/letters)

*File*

- Merge into one file
- Split by line count...
- Show difference between two files

*Data formats*

- JSON: prettify
- JSON: minify
- JSON: validate
- JSON → CSV
- CSV → JSON
- JSON → YAML
- CSV → Markdown table
- CSV: make it open correctly in Excel
- CSV: column summary
- XML: prettify
- Markdown → HTML
- Decode Base64

### Archive

- Extract here
- Extract to its own folder
- Extract to...
- Extract with password...
- Extract and recycle the archive
- List contents
- Test for damage

### Run

- Run in terminal

### Open here

- Terminal
- Terminal (administrator)
- PowerShell
- Command Prompt
- Git Bash
- WSL

*Open in editor*

- Open with VS Code
- Open with Notepad++
- Compare in VS Code
- Open with Notepad
- Open in browser
- View as hex

*Location*

- Open in new window
- Show file location
- Go to shortcut target
- Search here with Everything

*Program*

- Run as administrator
- Run as another user
- Run with arguments...

### Copy

- Full path
- Full path (quoted)
- File name
- Name without extension
- Path of parent folder

*Path formats*

- Path: forward slashes (C:/...)
- Path: WSL (/mnt/c/...)
- Path: escaped (C:\\...)
- Path: file:/// address
- Markdown link
- HTML link

*Contents*

- File contents (text)
- The image itself
- Base64
- Data URI

*As a list*

- List of name + size + date
- As JSON array
- Folder tree
- List of names in folder

### Create new

- Folder with today's date
- Numbered folder series...
- Folders from a list (clipboard)
- Year/month folders (12 months)
- Nested folder path...

*From clipboard*

- File from clipboard text
- PNG from clipboard image
- Shortcut from clipboard address
- QR code from clipboard text
- Wi-Fi sharing QR code...

*File*

- Empty file...
- Text (.txt)
- Markdown (.md)
- HTML page
- JSON
- CSV
- Python script
- PowerShell script
- Shell script (.sh)
- Batch file (.bat)
- .gitignore
- README.md
- **Other files**
  - XML
  - YAML
  - CSS
  - JavaScript
  - TypeScript
  - SQL
  - SVG
  - .env
  - .editorconfig
  - Dockerfile
  - compose.yml
  - MIT licence

*Project skeleton*

- Project skeleton: web
- Project skeleton: Python
- Project skeleton: Node.js
- Project skeleton: browser extension

### Clipboard and generate

- **Clipboard text**
  - Convert to plain text
  - UPPER CASE
  - lower case
  - Title Case
  - Simplify Turkish characters
  - Make web-friendly (slug)
  - Clean up spaces
  - Remove extra spaces
  - Make single line
  - Make quoted list ('a', 'b')
  - Sort lines A-Z
  - Remove duplicate lines
- **Clipboard code**
  - Prettify JSON
  - Prettify XML
  - URL-encode
  - URL-decode
  - Encode Base64
  - Decode Base64
  - Escape for HTML
  - Unescape HTML
- Remove tracking from links
- Add up the numbers
- Count characters and words
- Read text in clipboard image (OCR)
- Clear clipboard

*Generate and copy*

- Strong password (20 characters)
- Strong password (choose length)...
- UUID
- Today's date
- Date and time (ISO)
- Unix time
- Lorem ipsum...

### Move and organise

- Move selection to a new folder...
- Put each file in its own folder
- Move up to parent folder

*Move and copy*

- Move to...
- Copy to...
- Move to Desktop
- Copy to Desktop
- Move to Documents
- Move to Downloads

*Backup and links*

- Duplicate
- Make dated backup
- Back up folder (changes only)...
- Copy folder structure (no files)
- Shortcut on Desktop
- Create symbolic link...
- Create hard link...
- Create folder link (junction)...

*Tidy up folder*

- Sort contents by type
- Sort contents by extension
- Sort contents by month
- Sort contents by first letter
- Sort contents by size
- Split into equal folders...
- Separate old files...
- Bring files in subfolders here
- Delete empty subfolders
- Recycle duplicate files...
- Undo last move/rename

### Rename

- Find and replace...
- Replace with regex...
- Add to start...
- Add to end...
- Number in sequence...
- Change extension...
- Rename from clipboard list

*Letter case and spacing*

- lower case
- UPPER CASE
- Title Case
- Space → underscore
- Space → hyphen
- Underscore/hyphen → space
- Remove characters from start...
- Remove characters from end...
- Pad numbers equally (1 → 01)
- Simplify Turkish characters
- Web-friendly name (slug)
- Remove endings like "Copy", "(1)"

*Automatic name*

- Add modified date to start
- By photo date taken
- Add folder name to start
- Number by date
- Add resolution to end
- Name by content hash
- Random name
- Undo last rename

### Compress

- Make ZIP
- Make 7z (smallest)
- Make TAR.GZ
- Make separate ZIP for each item
- 7z with password...
- Split archive (MB)...
- Dated backup ZIP

### Security and hashes

- Copy SHA-256
- Copy MD5
- Copy SHA-1
- Copy SHA-512
- Show all hashes
- Compare with hash in clipboard
- Create .sha256 file
- Verify hash file
- Are the two files identical?

*Encrypt and delete*

- Encrypt (AES-256)...
- Decrypt...
- Delete beyond recovery...

*Check*

- Scan with Defender
- Unblock downloaded file
- Show digital signature
- Find real file type
- Show text inside file
- Block its internet access
- Remove my internet block
- Look up hash on VirusTotal (sends only the hash)

### Attributes and permissions

- Hide / show
- Read-only on / off
- Remove read-only, including folder contents

*Date*

- Set date to now
- Set date manually...
- Created = modified

*Permissions*

- Show permissions
- Take ownership (administrator)
- Reset permissions (administrator)

### Analyse

- Total size
- Subfolder sizes
- 50 largest files
- Breakdown by extension
- 50 most recently changed files
- Unchanged for a year
- Breakdown by month
- Find duplicate files
- Find similar images
- Empty files and folders
- Long paths (240+ characters)
- Broken shortcuts

*Track changes*

- Save folder state
- What changed since then?

*Compare and search*

- Compare two folders
- Who is using this file?
- Count lines of code
- TODO / FIXME notes
- Search text inside...

*Write list to file*

- File list: CSV
- File list: HTML
- Folder tree: TXT

### Git

- Status
- Diff (changes)
- History (last 50)
- History of this file
- Who wrote each line? (blame)
- **More history**
  - Branch graph
  - Today's commits
  - Contributors
  - Search history for code...
  - Merged branches
  - Repository size

*Save and sync*

- Pull
- Push
- Fetch
- Commit everything...
- New branch...
- Switch branch...
- Create tag...
- List branches
- Stash changes
- Restore stash (pop)
- Undo last commit (keeps files)
- Add to .gitignore
- Open remote in browser
- Open in GitHub Desktop
- Save changes as .patch
- Make ZIP of source

### Developer

- Initialise Git repository
- Git clone from clipboard address

*npm*

- npm install
- npm start
- npm run dev
- npm run build
- npm test
- npm outdated
- npm audit
- New Vite project
- List npm scripts

*Python*

- Create Python virtual environment (.venv)
- pip install -r requirements.txt
- pip freeze > requirements.txt
- pytest

*Rust and .NET*

- cargo run
- cargo build --release
- cargo test
- dotnet run
- dotnet build
- dotnet test

*Docker*

- docker compose up
- docker compose down
- docker compose logs
- docker ps

*Folder*

- Who is using this port?...
- Create .env.example (values removed)
- Serve this folder locally (this computer only)
- Share this folder on the network (HTTP)
- Recycle node_modules folders
- Recycle build output (bin, obj, dist...)

### System

- **Appearance**
  - Show / hide hidden files
  - Show / hide extensions
  - Dark / light theme
  - Show / hide desktop icons
- **Tools**
  - Task Manager
  - Device Manager
  - Services
  - Disk Management
  - Event Viewer
  - Registry Editor
  - System Information
  - Resource Monitor
  - Environment Variables
  - Control Panel
  - All Settings (God Mode)
  - Calculator
  - Screen snip
  - Task Scheduler
  - Firewall
  - Performance Monitor
  - DirectX Diagnostics
  - Volume Mixer
  - Uninstall Programs
  - Remote Desktop
  - On-Screen Keyboard
  - Magnifier
  - Character Map
  - Hosts file (administrator)
- **Folders**
  - Startup
  - AppData (Roaming)
  - AppData (Local)
  - Program Files
  - Fonts
  - Installed apps
  - Send To menu
  - Recent items
  - Downloads
- **Settings**
  - Display
  - Audio
  - Network
    - Open ports and connections
    - Ping...
    - Trace route (tracert)...
  - Bluetooth
  - Apps
  - Startup apps
  - Storage
  - Power
  - Windows Update
  - Personalisation
  - Accent colour
  - Notifications
  - Printers
  - Mouse
  - Keyboard and typing
  - Language and region
  - Default apps
  - Clipboard
  - VPN
  - About
- **Network**
  - Copy local IP
  - Copy public IP (asks ipify.org)
  - Network summary
  - Flush DNS cache
  - Saved Wi-Fi networks
- **Maintenance**
  - Empty Recycle Bin...
  - Clean temporary files (older than 7 days)...
  - Disk usage summary
  - Computer summary
  - Top memory users
  - Installed programs
  - Programs that run at startup
  - Battery report
  - List updates (winget)
  - Update all programs...
  - Check system files (SFC)...
  - Repair Windows (DISM)...
  - Check drive C:...
  - Restart Explorer...
- **Power**
  - Lock
  - Turn off screen
  - Sleep
  - Keep awake for 2 hours
  - Keep awake (minutes)...
  - Shut down after (minutes)...
  - Cancel scheduled shutdown
  - Restart...
  - Restart to BIOS/UEFI...
  - Advanced startup...
  - Shut down...

### Dil / Language

- Automatic (Windows language)
- Türkçe
- English

- Edit this menu
