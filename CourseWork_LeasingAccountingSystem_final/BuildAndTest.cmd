@echo off
cd /d "%~dp0"
dotnet --version
if errorlevel 1 goto failed
dotnet run --project ModelTests\ModelTests.csproj
if errorlevel 1 goto failed
dotnet build CourseWork_LeasingAccountingSystem.slnx
if errorlevel 1 goto failed
echo Tests and build finished successfully.
pause
exit /b 0
:failed
echo Tests or build failed. See the messages above.
pause
exit /b 1
