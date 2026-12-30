@echo off
rem Builds SkybreakJolt.dll from this folder and the official Jolt Physics source.
rem   git clone --depth 1 --branch v5.7.0 https://github.com/jrouwe/JoltPhysics.git
rem   build.bat C:\path\to\JoltPhysics
if "%~1"=="" (echo Usage: build.bat ^<JoltPhysics folder^> & exit /b 1)
cmake -S "%~dp0." -B "%TEMP%\SkybreakJolt" -G "Visual Studio 17 2022" -A x64 -DJOLT_DIR="%~1" || exit /b 1
cmake --build "%TEMP%\SkybreakJolt" --config Release || exit /b 1
for /r "%TEMP%\SkybreakJolt" %%f in (SkybreakJolt.dll) do if exist "%%f" copy /y "%%f" "%~dp0..\..\..\Assets\Plugins\SkybreakJolt\x86_64\" 
