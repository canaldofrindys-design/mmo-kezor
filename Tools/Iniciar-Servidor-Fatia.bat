@echo off
rem VERTICAL SLICE - NOT FOR PRODUCTION (prototypes/kezor-vertical-slice/PLAN.md)
rem Duplo clique: liga o servidor Kezor neste PC no MODO FATIA (runa x5, heroi novo nivel 15 com arma +6).
set KEZOR_SLICE=1
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Iniciar-Servidor.ps1"
