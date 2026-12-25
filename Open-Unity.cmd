@echo off
set "RIESGUS_UNITY_CLI=%LOCALAPPDATA%\Unity\bin\unity.exe"
if not exist "%RIESGUS_UNITY_CLI%" set "RIESGUS_UNITY_CLI=C:\Program Files\Unity Hub\resources\cli\unity.exe"
"%RIESGUS_UNITY_CLI%" open "%~dp0RiskAI"
