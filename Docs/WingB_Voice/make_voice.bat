@echo off
cd /d "%~dp0"
py -m pip install --user --quiet edge-tts
py make_voice.py
pause
