@echo off
rem Duplo clique: liga o servidor Kezor com dois canais (Canal 1 na porta 55901 e Canal 2 na 55902) neste PC.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Iniciar-Servidor.ps1" -DoisCanais
