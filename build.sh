#!/bin/bash
# ./build.sh        -> build/CloudGaming.exe dan installer (rilis)      ./build.sh TEST -> build untuk uji dengan layanan tiruan
set -e; cd "$(dirname "$0")"; mkdir -p build; D=; [ "$1" = TEST ] && D=-define:TEST
V=$(grep -oP 'Version = "\K[0-9.]+' Update.cs); VC=${V//./,},0
n=CloudGaming; L=asInvoker; rm -f build/*.exe
cat > build/$n.manifest <<M
<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<assembly xmlns="urn:schemas-microsoft-com:asm.v1" manifestVersion="1.0">
<dependency><dependentAssembly><assemblyIdentity type="win32" name="Microsoft.Windows.Common-Controls" version="6.0.0.0" processorArchitecture="*" publicKeyToken="6595b64144ccf1df" language="*"/></dependentAssembly></dependency>
<trustInfo xmlns="urn:schemas-microsoft-com:asm.v3"><security><requestedPrivileges><requestedExecutionLevel level="$L" uiAccess="false"/></requestedPrivileges></security></trustInfo>
<compatibility xmlns="urn:schemas-microsoft-com:compatibility.v1"><application><supportedOS Id="{8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}"/></application></compatibility>
<application xmlns="urn:schemas-microsoft-com:asm.v3"><windowsSettings><dpiAware xmlns="http://schemas.microsoft.com/SMI/2005/WindowsSettings">true</dpiAware></windowsSettings></application>
</assembly>
M
printf '1 ICON "CloudGaming.ico"\n1 24 "build/CloudGaming.manifest"\n1 VERSIONINFO\nFILEVERSION '$VC'\nPRODUCTVERSION '$VC'\nBEGIN\nBLOCK "StringFileInfo"\nBEGIN\nBLOCK "040904B0"\nBEGIN\nVALUE "FileDescription","Cloud Gaming"\nVALUE "ProductName","Cloud Gaming"\nVALUE "LegalCopyright","Copyright (c) 2026 Alvian William Yudhistira. MIT License"\nVALUE "FileVersion","'$V'"\nEND\nEND\nBLOCK "VarFileInfo"\nBEGIN\nVALUE "Translation",0x409,0x4B0\nEND\nEND\n' > build/$n.rc
x86_64-w64-mingw32-windres --preprocessor=gcc --preprocessor-arg=-E --preprocessor-arg=-xc-header --preprocessor-arg=-DRC_INVOKED -O res build/$n.rc build/$n.res
mcs -nologo -nowarn:0649 -target:winexe -platform:anycpu -optimize+ -sdk:4.5 $D -win32res:build/$n.res -out:build/$n.exe \
  -r:System.Windows.Forms,System.Drawing,System.Web.Extensions,System.Core,System.Management,System.ServiceProcess,System.Security Common.cs Host.cs Client.cs FKeys.cs Update.cs App.cs
[ -n "$D" ] || { makensis -V2 -DVER=$V installer.nsi; mv build/CloudGaming-Setup.exe build/CloudGaming-Setup-$V.exe
  echo "SHA-256: $(sha256sum build/CloudGaming-Setup-$V.exe | cut -d' ' -f1)" > build/sha256.txt; }
