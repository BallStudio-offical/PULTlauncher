@echo off
chcp 65001 >nul
cd /d "%~dp0"
echo [PULT] Подготовка окружения...
where py >nul 2>nul
if errorlevel 1 (
  echo Не найден Python. Установи Python 3.11+ с python.org и включи Add Python to PATH.
  pause
  exit /b 1
)
if not exist .venv\Scripts\python.exe py -3 -m venv .venv
call .venv\Scripts\activate.bat
python -m pip install --upgrade pip
python -m pip install -r requirements.txt
if errorlevel 1 (
  echo Не удалось установить зависимости.
  pause
  exit /b 1
)
echo Готово! Теперь запусти start.bat
pause
