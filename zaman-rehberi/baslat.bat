@echo off
chcp 65001 >nul
title Zaman Rehberi
cd /d "%~dp0"
where node >nul 2>nul
if errorlevel 1 (
  echo.
  echo  Node.js bulunamadi. https://nodejs.org adresinden LTS surumunu kurup tekrar dene.
  echo.
  pause
  exit /b 1
)
node -e "const [a,b]=process.versions.node.split('.').map(Number);process.exit(a>22||(a===22&&b>=13)?0:1)"
if errorlevel 1 (
  echo.
  echo  Node.js surumun eski. En az 22.13 gerekiyor: https://nodejs.org
  echo.
  pause
  exit /b 1
)
node server.js --ac
pause