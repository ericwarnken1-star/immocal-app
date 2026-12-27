; ImmoCal-Setup.exe – installiert nur für den angemeldeten Benutzer, braucht kein Administrator-Passwort
Unicode true
!include MUI2.nsh
!include LogicLib.nsh
!ifndef VERSION
  !define VERSION 1.0.0
!endif
!define REG "Software\Microsoft\Windows\CurrentVersion\Uninstall\ImmoCal"

Name "ImmoCal"
OutFile "${AUSGABE}"
InstallDir "$LOCALAPPDATA\Programs\ImmoCal"
RequestExecutionLevel user
SetCompressor /SOLID lzma
ManifestDPIAware true
BrandingText "immocal.org"
VIProductVersion "${VERSION}.0"
VIAddVersionKey /LANG=1031 ProductName "ImmoCal"
VIAddVersionKey /LANG=1031 FileDescription "ImmoCal installieren"
VIAddVersionKey /LANG=1031 FileVersion "${VERSION}"
VIAddVersionKey /LANG=1031 ProductVersion "${VERSION}"
VIAddVersionKey /LANG=1031 CompanyName "ImmoCal"
VIAddVersionKey /LANG=1031 LegalCopyright "ImmoCal"

!define MUI_ICON immocal.ico
!define MUI_UNICON immocal.ico
!define MUI_FINISHPAGE_TITLE "ImmoCal ist installiert"
!define MUI_FINISHPAGE_TEXT "Sie finden ImmoCal ab jetzt im Startmenü und auf dem Desktop."
!define MUI_FINISHPAGE_RUN "$INSTDIR\ImmoCal.exe"
!define MUI_FINISHPAGE_RUN_TEXT "ImmoCal jetzt öffnen"
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "German"

; Läuft ImmoCal noch, erst höflich schließen (warnt vor laufender Arbeit), dann abbrechen statt abwürgen
!macro SCHLIESSEN un
Function ${un}Schliessen
  StrCpy $1 0
  ${Do}
    System::Call 'kernel32::OpenMutexW(i 0x100000, i 0, w "org.immocal.app") p.r0'
    ${If} $0 P= 0
      Return
    ${EndIf}
    System::Call 'kernel32::CloseHandle(p r0)'
    ${If} $1 = 0
      nsExec::Exec 'taskkill /IM ImmoCal.exe'
      Pop $0
    ${EndIf}
    ${If} $1 >= 20
      MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "ImmoCal ist noch geöffnet. Bitte schließen Sie das Programm und klicken Sie auf „Wiederholen“." /SD IDCANCEL IDRETRY nochmal
      SetErrorLevel 2
      Quit
      nochmal:
      StrCpy $1 -1
    ${EndIf}
    IntOp $1 $1 + 1
    Sleep 500
  ${Loop}
FunctionEnd
!macroend
!insertmacro SCHLIESSEN ""
!insertmacro SCHLIESSEN "un."

Function .onInit
  ReadRegDWORD $0 HKLM "SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" Release
  ${If} $0 < 461808
    MessageBox MB_OK|MB_ICONSTOP "ImmoCal braucht Windows 10 (ab Version 1803) oder Windows 11.$\n$\nIm Browser läuft ImmoCal auch auf diesem Computer: immocal.org" /SD IDOK
    SetErrorLevel 3
    Quit
  ${EndIf}
FunctionEnd

Section
  SetShellVarContext current
  Call Schliessen
  SetOutPath "$INSTDIR"
  File "${PROGRAMM}\ImmoCal.exe"
  File "${PROGRAMM}\ImmoCal.exe.config"
  File "${PROGRAMM}\Microsoft.Web.WebView2.Core.dll"
  File "${PROGRAMM}\Microsoft.Web.WebView2.WinForms.dll"
  SetOutPath "$INSTDIR\runtimes\win-arm64\native"
  File "${PROGRAMM}\runtimes\win-arm64\native\WebView2Loader.dll"
  SetOutPath "$INSTDIR\runtimes\win-x64\native"
  File "${PROGRAMM}\runtimes\win-x64\native\WebView2Loader.dll"
  SetOutPath "$INSTDIR\runtimes\win-x86\native"
  File "${PROGRAMM}\runtimes\win-x86\native\WebView2Loader.dll"
  SetOutPath "$INSTDIR"
  WriteUninstaller "$INSTDIR\Deinstallieren.exe"
  CreateShortcut "$SMPROGRAMS\ImmoCal.lnk" "$INSTDIR\ImmoCal.exe"
  CreateShortcut "$DESKTOP\ImmoCal.lnk" "$INSTDIR\ImmoCal.exe"
  WriteRegStr HKCU "${REG}" DisplayName "ImmoCal"
  WriteRegStr HKCU "${REG}" DisplayVersion "${VERSION}"
  WriteRegStr HKCU "${REG}" DisplayIcon "$INSTDIR\ImmoCal.exe"
  WriteRegStr HKCU "${REG}" Publisher "ImmoCal"
  WriteRegStr HKCU "${REG}" URLInfoAbout "https://immocal.org"
  WriteRegStr HKCU "${REG}" InstallLocation "$INSTDIR"
  WriteRegStr HKCU "${REG}" UninstallString '"$INSTDIR\Deinstallieren.exe"'
  WriteRegStr HKCU "${REG}" QuietUninstallString '"$INSTDIR\Deinstallieren.exe" /S'
  WriteRegDWORD HKCU "${REG}" NoModify 1
  WriteRegDWORD HKCU "${REG}" NoRepair 1
  SectionGetSize 0 $0
  WriteRegDWORD HKCU "${REG}" EstimatedSize $0
SectionEnd

Section Uninstall
  SetShellVarContext current
  Call un.Schliessen
  Delete "$SMPROGRAMS\ImmoCal.lnk"
  Delete "$DESKTOP\ImmoCal.lnk"
  Delete "$INSTDIR\ImmoCal.exe"
  Delete "$INSTDIR\ImmoCal.exe.config"
  Delete "$INSTDIR\Microsoft.Web.WebView2.Core.dll"
  Delete "$INSTDIR\Microsoft.Web.WebView2.WinForms.dll"
  RMDir /r "$INSTDIR\runtimes"
  Delete "$INSTDIR\Deinstallieren.exe"
  RMDir "$INSTDIR"
  DeleteRegKey HKCU "${REG}"
  MessageBox MB_YESNO|MB_ICONQUESTION|MB_DEFBUTTON2 "Auch die Anmeldung und Einstellungen auf diesem Computer löschen?$\n$\nIhre Daten im ImmoCal-Konto bleiben in jedem Fall erhalten." /SD IDNO IDNO fertig
  RMDir /r "$LOCALAPPDATA\ImmoCal"
  fertig:
SectionEnd
