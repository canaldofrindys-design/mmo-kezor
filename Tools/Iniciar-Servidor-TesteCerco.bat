@echo off
rem Duplo clique: liga o servidor Kezor com o relogio no sabado desta semana as 20:58 (2 min antes da batalha do cerco), so para teste.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Iniciar-Servidor.ps1" -TesteCerco
