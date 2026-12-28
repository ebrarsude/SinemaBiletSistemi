; SinePerde - Inno Setup kurulum betiği
; Önce kurulum-olustur.ps1 çalıştırılır: proje "yayin" klasörüne yayımlanır, sonra bu betik derlenir.
; Program kullanıcının kendi klasörüne kurulur (yönetici izni gerekmez); böylece veritabanı dosyası
; (sinema.db) programın yanına sorunsuz yazılabilir.

#define UygulamaAdi "SinePerde"
#define UygulamaSurumu "1.0"
#define Yayinci "Ebrar Sude Yıldırım"
#define ExeAdi "SinemaBiletSistemi.exe"

[Setup]
AppId={{6B7F4C2A-3E1D-4F8B-9A57-2C51D0E3A9B4}
AppName={#UygulamaAdi}
AppVersion={#UygulamaSurumu}
AppPublisher={#Yayinci}
AppComments=Sinema bilet satış ve koltuk takip otomasyonu (NTP dönem projesi)
DefaultDirName={localappdata}\Programs\{#UygulamaAdi}
DefaultGroupName={#UygulamaAdi}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=cikti
OutputBaseFilename=SinePerde_Kurulum
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\{#ExeAdi}
UninstallDisplayName={#UygulamaAdi}

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "masaustu"; Description: "Masaüstüne kısayol oluştur"; GroupDescription: "Ek kısayollar:"

[Files]
; Yayımlanan bütün dosyalar. Gerçek film afişleri (telif hakkı) ve gizli ayar dosyası kuruluma eklenmez.
Source: "yayin\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "Afisler\*,*.pdb,appsettings.json,sinema.db*"
; Örnek ayar dosyası: Gemini API anahtarı yazılıp adı appsettings.json yapılırsa asistan Gemini ile çalışır
Source: "..\appsettings.example.json"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#UygulamaAdi}"; Filename: "{app}\{#ExeAdi}"
Name: "{group}\{#UygulamaAdi} Kaldır"; Filename: "{uninstallexe}"
Name: "{userdesktop}\{#UygulamaAdi}"; Filename: "{app}\{#ExeAdi}"; Tasks: masaustu

[Run]
Filename: "{app}\{#ExeAdi}"; Description: "{#UygulamaAdi} uygulamasını başlat"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; Program kaldırılınca oluşturulan veritabanı da silinir
Type: files; Name: "{app}\sinema.db*"
