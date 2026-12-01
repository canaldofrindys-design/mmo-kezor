@echo off
rem Duplo clique: roda 2 x 100 bots deste PC contra o servidor (VPS) por 10 min e guarda o resultado.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Soak-2x100.ps1"
