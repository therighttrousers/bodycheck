@echo off
rem Builds the game and runs it, from the title screen. Double-click it.
cd /d "%~dp0"
dotnet build game\BodyCheck.csproj || (pause & exit /b 1)
start "" Godot\Godot.exe --path game -- %*
