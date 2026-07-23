@echo off
setlocal EnableExtensions DisableDelayedExpansion

set "SCRIPT_DIR=%~dp0"
set "GAME_DIR="
set "TMP_DIR="
set "EXITCODE=1"

set "PATCHER_URL=https://github.com/mint-hk/Scav.ExtremeSettings/releases/download/v0.2.0/Scav.ExtremeSettings-0.2.0.zip"
set "BEPINEX_URL=https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.3/BepInEx_win_x64_5.4.23.3.zip"

echo Scav.ExtremeSettings installer
echo.
echo This installs the BepInEx patcher and default configuration for Casualties Unknown.
echo An existing user configuration will not be overwritten.
echo.

call :make_temp
if errorlevel 1 goto :fail

call :resolve_game_dir
if errorlevel 1 goto :fail

call :assert_game_dir
if errorlevel 1 goto :fail

call :ensure_bepinex
if errorlevel 1 goto :fail

call :obtain_package
if errorlevel 1 goto :fail

call :install_package
if errorlevel 1 goto :fail

set "EXITCODE=0"
goto :finish

:make_temp
set "TMP_DIR=%TEMP%\Scav.ExtremeSettings-installer-%RANDOM%-%RANDOM%-%RANDOM%"
if exist "%TMP_DIR%" (
    echo [ExtremeSettings Installer] Could not create a unique temporary folder.
    exit /b 1
)
mkdir "%TMP_DIR%" >nul 2>nul
if errorlevel 1 (
    echo [ExtremeSettings Installer] Could not create temporary folder:
    echo   "%TMP_DIR%"
    exit /b 1
)
exit /b 0

:resolve_game_dir
for %%D in (
    "C:\Program Files (x86)\Steam\steamapps\common\Casualties Unknown Demo"
    "C:\Program Files\Steam\steamapps\common\Casualties Unknown Demo"
    "D:\SteamLibrary\steamapps\common\Casualties Unknown Demo"
    "E:\SteamLibrary\steamapps\common\Casualties Unknown Demo"
) do (
    if exist "%%~D\CasualtiesUnknown_Data\Managed\Assembly-CSharp.dll" (
        set "GAME_DIR=%%~D"
        exit /b 0
    )
)

echo [ExtremeSettings Installer] Could not find the game automatically.
set /p "GAME_DIR=Enter the full Casualties Unknown game path: "
set "GAME_DIR=%GAME_DIR:"=%"
if not defined GAME_DIR (
    echo [ExtremeSettings Installer] No game path was entered.
    exit /b 1
)
exit /b 0

:assert_game_dir
if not exist "%GAME_DIR%\CasualtiesUnknown_Data\Managed\Assembly-CSharp.dll" (
    echo [ExtremeSettings Installer] Invalid game directory:
    echo   "%GAME_DIR%"
    echo [ExtremeSettings Installer] Expected CasualtiesUnknown_Data\Managed\Assembly-CSharp.dll.
    echo [ExtremeSettings Installer] Enter the folder containing CasualtiesUnknown.exe, not the Data folder.
    exit /b 1
)
echo [ExtremeSettings Installer] Game directory: "%GAME_DIR%"
exit /b 0

:ensure_bepinex
if exist "%GAME_DIR%\BepInEx\core\BepInEx.dll" exit /b 0

echo [ExtremeSettings Installer] BepInEx 5.4.23.3 x64 was not found.
echo [ExtremeSettings Installer] Downloading and installing it automatically...

set "BEPINEX_ZIP=%TMP_DIR%\bepinex.zip"
set "BEPINEX_EXTRACT=%TMP_DIR%\bepinex"
powershell -NoProfile -ExecutionPolicy Bypass -Command "$ErrorActionPreference = 'Stop'; [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12; Invoke-WebRequest -UseBasicParsing -Uri $env:BEPINEX_URL -OutFile $env:BEPINEX_ZIP"
if errorlevel 1 (
    echo [ExtremeSettings Installer] Failed to download BepInEx.
    echo [ExtremeSettings Installer] Check your internet connection and try again.
    exit /b 1
)

mkdir "%BEPINEX_EXTRACT%" >nul 2>nul
if errorlevel 1 (
    echo [ExtremeSettings Installer] Could not create the BepInEx extraction folder.
    exit /b 1
)
powershell -NoProfile -ExecutionPolicy Bypass -Command "$ErrorActionPreference = 'Stop'; Expand-Archive -Force -LiteralPath $env:BEPINEX_ZIP -DestinationPath $env:BEPINEX_EXTRACT"
if errorlevel 1 (
    echo [ExtremeSettings Installer] Failed to extract BepInEx.
    exit /b 1
)

xcopy "%BEPINEX_EXTRACT%\*" "%GAME_DIR%\" /E /I /Y >nul
if errorlevel 1 (
    echo [ExtremeSettings Installer] Failed to copy BepInEx into the game directory.
    exit /b 1
)
if not exist "%GAME_DIR%\BepInEx\core\BepInEx.dll" (
    echo [ExtremeSettings Installer] BepInEx installation did not create BepInEx\core\BepInEx.dll.
    exit /b 1
)
echo [ExtremeSettings Installer] BepInEx installed.
exit /b 0

:obtain_package
set "PATCHER_SOURCE=%SCRIPT_DIR%BepInEx\patchers\Scav.ExtremeSettings.Patcher.dll"
set "CONFIG_SOURCE=%SCRIPT_DIR%BepInEx\config\Scav.ExtremeSettings.json"
if exist "%PATCHER_SOURCE%" if exist "%CONFIG_SOURCE%" (
    echo [ExtremeSettings Installer] Using patcher and config from the extracted release.
    exit /b 0
)

echo [ExtremeSettings Installer] Release files were not found next to this installer.
echo [ExtremeSettings Installer] Downloading Scav.ExtremeSettings 0.2.0...
set "RELEASE_ZIP=%TMP_DIR%\Scav.ExtremeSettings.zip"
set "RELEASE_EXTRACT=%TMP_DIR%\release"
powershell -NoProfile -ExecutionPolicy Bypass -Command "$ErrorActionPreference = 'Stop'; [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12; Invoke-WebRequest -UseBasicParsing -Uri $env:PATCHER_URL -OutFile $env:RELEASE_ZIP"
if errorlevel 1 (
    echo [ExtremeSettings Installer] Failed to download the release package.
    echo [ExtremeSettings Installer] Check your internet connection and try again.
    exit /b 1
)

mkdir "%RELEASE_EXTRACT%" >nul 2>nul
if errorlevel 1 (
    echo [ExtremeSettings Installer] Could not create the release extraction folder.
    exit /b 1
)
powershell -NoProfile -ExecutionPolicy Bypass -Command "$ErrorActionPreference = 'Stop'; Expand-Archive -Force -LiteralPath $env:RELEASE_ZIP -DestinationPath $env:RELEASE_EXTRACT"
if errorlevel 1 (
    echo [ExtremeSettings Installer] Failed to extract the release package.
    exit /b 1
)

set "PATCHER_SOURCE=%RELEASE_EXTRACT%\BepInEx\patchers\Scav.ExtremeSettings.Patcher.dll"
set "CONFIG_SOURCE=%RELEASE_EXTRACT%\BepInEx\config\Scav.ExtremeSettings.json"
if not exist "%PATCHER_SOURCE%" (
    echo [ExtremeSettings Installer] Downloaded package is missing BepInEx\patchers\Scav.ExtremeSettings.Patcher.dll.
    exit /b 1
)
if not exist "%CONFIG_SOURCE%" (
    echo [ExtremeSettings Installer] Downloaded package is missing BepInEx\config\Scav.ExtremeSettings.json.
    exit /b 1
)
exit /b 0

:install_package
set "PATCHER_DEST=%GAME_DIR%\BepInEx\patchers\Scav.ExtremeSettings.Patcher.dll"
if not exist "%GAME_DIR%\BepInEx\patchers" mkdir "%GAME_DIR%\BepInEx\patchers" >nul 2>nul
if errorlevel 1 (
    echo [ExtremeSettings Installer] Could not create BepInEx\patchers.
    exit /b 1
)
if not exist "%GAME_DIR%\BepInEx\config" mkdir "%GAME_DIR%\BepInEx\config" >nul 2>nul
if errorlevel 1 (
    echo [ExtremeSettings Installer] Could not create BepInEx\config.
    exit /b 1
)

if /I "%PATCHER_SOURCE%"=="%PATCHER_DEST%" (
    echo [ExtremeSettings Installer] Patcher is already in the game directory.
) else (
    copy /y "%PATCHER_SOURCE%" "%PATCHER_DEST%" >nul
    if errorlevel 1 (
        echo [ExtremeSettings Installer] Could not install the patcher DLL.
        exit /b 1
    )
)

if exist "%GAME_DIR%\BepInEx\config\Scav.ExtremeSettings.json" (
    echo [ExtremeSettings Installer] Keeping existing user config.
) else (
    copy /y "%CONFIG_SOURCE%" "%GAME_DIR%\BepInEx\config\Scav.ExtremeSettings.json" >nul
    if errorlevel 1 (
        echo [ExtremeSettings Installer] Could not install the default config.
        exit /b 1
    )
)

if exist "%GAME_DIR%\BepInEx\plugins\Scav.ExtremeSettings.dll" (
    echo [ExtremeSettings Installer] Removing superseded runtime DLL.
    del /q "%GAME_DIR%\BepInEx\plugins\Scav.ExtremeSettings.dll" >nul 2>nul
    if exist "%GAME_DIR%\BepInEx\plugins\Scav.ExtremeSettings.dll" (
        echo [ExtremeSettings Installer] Could not remove the superseded runtime DLL.
        echo [ExtremeSettings Installer] Close the game and run this installer again.
        exit /b 1
    )
)

echo [ExtremeSettings Installer] Installed Scav.ExtremeSettings.Patcher.dll.
exit /b 0

:fail
set "EXITCODE=1"

:finish
if defined TMP_DIR if exist "%TMP_DIR%" rmdir /s /q "%TMP_DIR%" >nul 2>nul
if defined TMP_DIR if exist "%TMP_DIR%" echo [ExtremeSettings Installer] Warning: could not fully clean up "%TMP_DIR%".

echo.
if "%EXITCODE%"=="0" (
    echo Install finished successfully.
) else (
    echo Install failed. See the messages above for the next step.
)
pause
exit /b %EXITCODE%
