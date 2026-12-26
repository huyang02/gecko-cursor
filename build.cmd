@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist .build mkdir .build
"%CSC%" /nologo /optimize+ /out:.build\Preview.exe src\Cricket.cs src\Clay.cs src\Gecko.cs src\Motion.cs src\Preview.cs || goto fail
.build\Preview.exe frames || goto fail
"%CSC%" /nologo /optimize+ /target:winexe /out:Mochi3D.exe /win32icon:.build\mochi.ico src\Cricket.cs src\Clay.cs src\Gecko.cs src\Desktop.cs src\App.cs src\Motion.cs || goto fail
start "" /wait Mochi3D.exe --test
if errorlevel 1 goto fail
where node >nul 2>nul
if errorlevel 1 (
    echo No Node.js found. Skipping GIF export.
) else (
    node src\preview.js || goto fail
)
echo Mochi3D.exe built and tested.
popd
exit /b 0

:fail
echo Build or test failed.
popd
exit /b 1
