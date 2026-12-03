# HTML to IPA Converter (Native Windows)

Aplikasi desktop Windows native (`.exe`) untuk mengemas file HTML atau Web Project (HTML/CSS/JS) menjadi arsip `.ipa` iOS.

## Fitur
- **Native Windows `.exe`**: Dibangun dengan C# WinForms (.NET Framework 4.x), tanpa perlu instalasi runtime tambahan di Windows 10/11.
- **Single HTML atau Web Folder**: Mendukung konversi satu file `.html` (otomatis menjadi `www/index.html`) atau seluruh folder web project.
- **Generator `Info.plist`**: Mengatur App Name, Bundle Identifier, Version, Build, Orientasi layar, dan mode Fullscreen.
- **Generator App Icon iOS**: Otomatis mengubah 1 gambar (`.png`/`.jpg`) menjadi ukuran ikon iOS (`120x120`, `180x180`, `152x152`, `167x167`, `1024x1024`).
- **Base iOS Runner Template (`.ipa`)**: Mendukung injeksi HTML ke dalam template `WKWebView` `.ipa` sehingga menghasilkan aplikasi ARM64 yang benar-benar bisa di-sideload ke iPhone/iPad (melalui **Sideloadly**, **AltStore**, **SideStore**, atau **TrollStore**).
- **Integrasi `zsign.exe` (Opsional)**: Bisa langsung menandatangani `.ipa` di Windows jika Anda memiliki `zsign.exe`, sertifikat `.p12`, dan `.mobileprovision`.

## Catatan Penting Tentang iOS Binary
Windows tidak memiliki iOS SDK/Xcode dari Apple untuk mengompilasi binary Mach-O ARM64 dari nol. Karena itu:
- Jika Anda ingin `.ipa` **bisa langsung di-install & dijalankan di iPhone/iPad**, pilih **Template `.ipa`** yang berisi binary `WKWebView` runner (Anda bisa membuatnya gratis sekali saja lewat GitHub Actions menggunakan workflow yang sudah disertakan di `.github/workflows/build-ios-template.yml`).
- Jika tanpa template `.ipa`, aplikasi tetap membuat struktur paket `.ipa` standar (`Payload/<App>.app/` + `Info.plist` + `www/` + icons).

## Cara Build dari Source
Jalankan:
```bat
build.bat
```
Hasil executable ada di `build\HtmlToIpa.exe`.
