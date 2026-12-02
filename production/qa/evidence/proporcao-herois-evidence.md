# Evidência: proporção dos heróis no jogo (revertida em 2026-12-01)

A proporção aplicada ao montar o herói (`HeroShape`, PR #20) piorou o encaixe dos sets e foi tirada.

O que o Alex viu na Unity: peças do set "todo mal encaixado".

Causa, conferida no Blender com os FBX que o jogo carrega (`GuardiaoRunicoBase` + set Cavaleiro):
- o corpo exportado é uma malha contínua só (braços e pernas dentro do `Body`), então ele não afinava, mas luvas, calças e botas
  afinavam: o braço e a perna passavam a atravessar a peça;
- o eixo do braço no corpo exportado está em x = 0,229 (não 0,31 do `kezor_anim.BONES`) e o da perna em 0,107: o afinamento
  puxava as luvas para fora;
- as ombreiras abertas 3 cm descolavam do ombro.

Capturas (mesma pose de repouso, sem material): `/mnt/project-files/kezor/herois/cavaleiro_sem_proporcao.png` (encaixa) e
`cavaleiro_com_proporcao.png` (ombreira solta, braço passando da luva).
