; Installer 32-bit supaya jalan di Windows x64 dan ARM64
Unicode true
Target x86-unicode
!include MUI2.nsh
!include WinVer.nsh
!include x64.nsh
!define APP "Cloud Gaming"
!define EXE "CloudGaming.exe"
!define REG "Software\Microsoft\Windows\CurrentVersion\Uninstall\CloudGaming"
Name "${APP}"
OutFile "build\CloudGaming-Setup.exe"
InstallDir "$PROGRAMFILES64\${APP}"
RequestExecutionLevel admin
SetCompressor /SOLID lzma
VIProductVersion ${VER}.0
VIAddVersionKey ProductName "${APP}"
VIAddVersionKey FileDescription "${APP} Setup"
VIAddVersionKey FileVersion "${VER}"
VIAddVersionKey LegalCopyright "Copyright (c) 2026 Alvian William Yudhistira. MIT License"
!define MUI_ICON "CloudGaming.ico"
!define MUI_UNICON "CloudGaming.ico"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN
!define MUI_FINISHPAGE_RUN_FUNCTION Buka
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "Indonesian"
Function .onInit
  ${IfNot} ${AtLeastWin10}
  ${OrIfNot} ${RunningX64}
  ${AndIfNot} ${IsNativeARM64}
    MessageBox MB_ICONSTOP "Cloud Gaming butuh Windows 10 atau 11 versi 64-bit." /SD IDOK
    Abort
  ${EndIf}
FunctionEnd
!macro HapusLama N
  ReadRegStr $0 HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\CloudGaming${N}" UninstallString
  ${If} $0 != ""
    ExecWait '$0 /S'
  ${EndIf}
!macroend
Function Buka
  ; Lewat explorer supaya aplikasi tidak ikut berjalan sebagai Administrator
  Exec '"$WINDIR\explorer.exe" "$INSTDIR\${EXE}"'
FunctionEnd
Section
  SetShellVarContext all
  SetRegView 64
  ; Pembaruan: file tidak bisa ditimpa selama aplikasinya terbuka
  ${If} ${FileExists} "$INSTDIR\${EXE}"
    cek:
    ClearErrors
    FileOpen $1 "$INSTDIR\${EXE}" a
    ${If} ${Errors}
      MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "Tutup dulu aplikasi Cloud Gaming, lalu klik Retry." /SD IDCANCEL IDRETRY cek
      Abort
    ${EndIf}
    FileClose $1
  ${EndIf}
  ; Versi 1 berupa dua aplikasi terpisah
  !insertmacro HapusLama Host
  !insertmacro HapusLama Client
  SetOutPath $INSTDIR
  File "build\${EXE}"
  File "CloudGaming.ico"
  File /oname=LICENSE.txt "LICENSE"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\${APP}.lnk" "$INSTDIR\${EXE}" "" "$INSTDIR\CloudGaming.ico"
  CreateShortcut "$DESKTOP\${APP}.lnk" "$INSTDIR\${EXE}" "" "$INSTDIR\CloudGaming.ico"
  SetRegView 64
  WriteRegStr HKLM "${REG}" DisplayName "${APP}"
  WriteRegStr HKLM "${REG}" DisplayVersion "${VER}"
  WriteRegStr HKLM "${REG}" Publisher "Bernka"
  WriteRegStr HKLM "${REG}" DisplayIcon "$INSTDIR\CloudGaming.ico"
  WriteRegStr HKLM "${REG}" UninstallString '"$INSTDIR\Uninstall.exe"'
  WriteRegStr HKLM "${REG}" QuietUninstallString '"$INSTDIR\Uninstall.exe" /S'
  WriteRegDWORD HKLM "${REG}" NoModify 1
  WriteRegDWORD HKLM "${REG}" NoRepair 1
SectionEnd
Section Uninstall
  SetShellVarContext all
  Delete "$SMPROGRAMS\${APP}.lnk"
  Delete "$DESKTOP\${APP}.lnk"
  Delete "$INSTDIR\${EXE}"
  Delete "$INSTDIR\CloudGaming.ico"
  Delete "$INSTDIR\LICENSE.txt"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  SetRegView 64
  DeleteRegKey HKLM "${REG}"
SectionEnd
