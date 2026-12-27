@echo off
setlocal EnableExtensions
rem ===========================================================================
rem  Muscle Focus - build everything with one command:   build.bat
rem
rem  Output (in the "dist" folder next to this file):
rem    dist\windows\MuscleFocus.exe   single-file Windows app, no .NET needed
rem    dist\MuscleFocus.apk           Android app (debug-signed, for testing)
rem
rem  Options:  build.bat windows   only the exe
rem            build.bat android   only the apk
rem            build.bat test      run the unit tests too (add after, e.g. "build.bat all test")
rem
rem  First Android build downloads ~1 GB (Android workload, JDK 17, Android SDK 34)
rem  into %USERPROFILE%\muscle-focus-android and ACCEPTS THE ANDROID SDK LICENCES
rem  on your behalf. If you do not agree, run "build.bat windows" only.
rem  Android needs the .NET 8 SDK installed: https://dotnet.microsoft.com/download/dotnet/8.0
rem ===========================================================================

cd /d "%~dp0"
set "DIST=%~dp0dist"
set "ANDROID_HOME_DIR=%USERPROFILE%\muscle-focus-android"
set "DO_WIN=1" & set "DO_ANDROID=1" & set "DO_TEST=0"
if /i "%~1"=="windows" set "DO_ANDROID=0"
if /i "%~1"=="android" set "DO_WIN=0"
if /i "%~1"=="test" set "DO_TEST=1"
if /i "%~2"=="test" set "DO_TEST=1"

set "WIN_OK=skipped" & set "APK_OK=skipped" & set "TEST_OK=skipped"

where dotnet >nul 2>&1 || ( echo ERROR: dotnet not found. Install the .NET 8 SDK first. & exit /b 1 )

if "%DO_TEST%"=="1" (
  echo.
  echo === Running tests ===
  dotnet test -c Release --nologo
  if errorlevel 1 ( set "TEST_OK=FAILED" ) else ( set "TEST_OK=passed" )
)

if "%DO_WIN%"=="1" (
  echo.
  echo === Building Windows exe ===
  if exist "%DIST%\windows" rmdir /s /q "%DIST%\windows"
  dotnet publish src\ExerciseApp.Desktop -c Release -r win-x64 --self-contained ^
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true ^
    -o "%DIST%\windows" --nologo
  if errorlevel 1 ( set "WIN_OK=FAILED" ) else ( set "WIN_OK=dist\windows\MuscleFocus.exe" )
)

if "%DO_ANDROID%"=="1" (
  echo.
  echo === Building Android apk ===
  dotnet --list-sdks | findstr /b "8." >nul
  if errorlevel 1 (
    echo The .NET 8 SDK was not found - the Android build needs it. See the top of this file.
    set "APK_OK=FAILED ^(.NET 8 SDK missing^)"
    goto :android_done
  )
  rem Pin this folder to the 8.x SDK so a newer SDK does not pick a different Android workload.
  if not exist "%DIST%" mkdir "%DIST%"
  if not exist global.json ( dotnet new globaljson --sdk-version 8.0.100 --roll-forward latestFeature >nul 2>&1 & set "MADE_GLOBAL=1" )
  dotnet workload install android --nologo
  if errorlevel 1 ( set "APK_OK=FAILED ^(workload install^)" & goto :android_done )
  dotnet build src\ExerciseApp.Android -f net8.0-android -t:InstallAndroidDependencies ^
    -p:AndroidSdkDirectory="%ANDROID_HOME_DIR%\sdk" -p:JavaSdkDirectory="%ANDROID_HOME_DIR%\jdk" ^
    -p:AcceptAndroidSDKLicenses=True --nologo
  if errorlevel 1 ( set "APK_OK=FAILED ^(Android SDK install^)" & goto :android_done )
  dotnet publish src\ExerciseApp.Android -c Release ^
    -p:AndroidSdkDirectory="%ANDROID_HOME_DIR%\sdk" -p:JavaSdkDirectory="%ANDROID_HOME_DIR%\jdk" --nologo
  if errorlevel 1 ( set "APK_OK=FAILED ^(publish^)" & goto :android_done )
  copy /y "src\ExerciseApp.Android\bin\Release\net8.0-android\publish\com.musclefocus.app-Signed.apk" "%DIST%\MuscleFocus.apk" >nul
  if errorlevel 1 ( set "APK_OK=FAILED ^(apk not found^)" ) else ( set "APK_OK=dist\MuscleFocus.apk" )
)
:android_done
rem remove the temporary global.json, only if this script created it
if "%MADE_GLOBAL%"=="1" del global.json

echo.
echo ============================ Summary ============================
echo   Tests  : %TEST_OK%
echo   Windows: %WIN_OK%
echo   Android: %APK_OK%
echo =================================================================
echo Copy dist\MuscleFocus.apk to your phone and open it ^(allow "install unknown apps"^).
if "%WIN_OK%"=="FAILED" exit /b 1
if "%TEST_OK%"=="FAILED" exit /b 1
if "%APK_OK:~0,6%"=="FAILED" exit /b 1
exit /b 0
