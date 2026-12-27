@echo off
rem Removes ModLoader from IRON NEST. MelonLoader and other mods stay.
rem You can pass the game folder as an argument if the script can't find it.
setlocal EnableExtensions DisableDelayedExpansion

set "MOD=ModLoader"
set "MOD_FOLDER=Plugins"

set "SOURCE=%~dp0"
set "EXE=Iron Nest Heavy Turret Simulator.exe"
set "COMMON=steamapps\common\Iron Nest Heavy Turret Simulator"
set "MOD_FILE=%MOD_FOLDER%\%MOD%.Mod.dll"
set "CORE_FILE=UserLibs\%MOD%.Core.dll"

echo Removing %MOD%
echo.

call :find_game "%~1"
if not defined GAME goto failed
echo Game folder: "%GAME%"

rem Only the start of the name, because some tasklist versions cut long names short.
tasklist /FO CSV 2>nul | findstr /I /C:"%EXE:~0,25%" >nul
if not errorlevel 1 goto game_running

if exist "%GAME%\%MOD_FILE%" goto remove
if exist "%GAME%\%MOD_FILE%.disabled" goto remove
if exist "%GAME%\%CORE_FILE%" goto remove
echo %MOD% is not installed here. Nothing was changed.
goto done

:remove
if exist "%GAME%\%MOD_FILE%" del "%GAME%\%MOD_FILE%"
if exist "%GAME%\%MOD_FILE%.disabled" del "%GAME%\%MOD_FILE%.disabled"
if exist "%GAME%\%CORE_FILE%" del "%GAME%\%CORE_FILE%"
if exist "%GAME%\%MOD_FILE%" goto remove_failed
if exist "%GAME%\%CORE_FILE%" goto remove_failed

rem Only ModLoader renames other mods, so only its removal has to offer to undo that.
if not "%MOD%"=="ModLoader" goto settings
if not exist "%GAME%\Mods\*.disabled" if not exist "%GAME%\Plugins\*.disabled" goto settings
echo.
echo These mods are turned off:
dir /b "%GAME%\Mods\*.disabled" "%GAME%\Plugins\*.disabled" 2>nul
set "ANSWER=n"
set /p "ANSWER=Turn them back on? Without ModLoader there is no switch for them. [y/N] "
if /I not "%ANSWER%"=="y" goto settings
for %%F in ("%GAME%\Mods\*.disabled" "%GAME%\Plugins\*.disabled") do if not exist "%%~dpnF" ren "%%F" "%%~nF"

:settings
if not exist "%GAME%\UserData\%MOD%\" goto removed
echo.
set "ANSWER=n"
set /p "ANSWER=Also delete the %MOD% settings in UserData\%MOD%? [y/N] "
if /I "%ANSWER%"=="y" rmdir /S /Q "%GAME%\UserData\%MOD%"

:removed
echo.
echo %MOD% is removed. MelonLoader and your other mods were left alone.
goto done

:game_running
echo The game is running. Close it and run this again.
goto failed

:remove_failed
echo Some files could not be removed. Close the game and Vortex, then run this again.
goto failed

:done
echo.
if not defined IRONNEST_NOPAUSE pause
exit /b 0

:failed
echo.
if not defined IRONNEST_NOPAUSE pause
exit /b 1

rem Sets GAME: the argument, this folder, the Steam libraries, then ask.
:find_game
set "GAME="
if not "%~1"=="" goto try_argument
call :try "%SOURCE%."
set "STEAM="
for /f "tokens=2,*" %%A in ('reg query "HKCU\Software\Valve\Steam" /v SteamPath 2^>nul') do if /I "%%A"=="REG_SZ" set "STEAM=%%B"
if not defined STEAM set "STEAM=%ProgramFiles(x86)%\Steam"
set "STEAM=%STEAM:/=\%"
call :try "%STEAM%\%COMMON%"
set "LIBRARIES=%STEAM%\steamapps\libraryfolders.vdf"
if exist "%LIBRARIES%" for /f usebackq^ tokens^=2^,4^ delims^=^" %%A in ("%LIBRARIES%") do if "%%A"=="path" call :try_library "%%B"
if defined GAME exit /b 0
echo The game was not found. In Steam, right-click the game, then Manage, then Browse local files.
echo Paste that folder's path here and press Enter.
set "TYPED="
set /p "TYPED=Game folder: "
if not defined TYPED exit /b 1
set "TYPED=%TYPED:"=%"
call :try "%TYPED%"
if defined GAME exit /b 0
echo "%EXE%" is not in that folder.
exit /b 1

:try_argument
call :try "%~1"
if defined GAME exit /b 0
echo "%EXE%" is not in "%~1".
exit /b 1

:try_library
set "LIBRARY=%~1"
set "LIBRARY=%LIBRARY:\\=\%"
call :try "%LIBRARY%\%COMMON%"
exit /b 0

:try
if defined GAME exit /b 0
if exist "%~f1\%EXE%" set "GAME=%~f1"
exit /b 0
