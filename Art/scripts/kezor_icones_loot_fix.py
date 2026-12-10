# Kezor — Direção 2.0: fecha os ícones de poções, runas e materiais renderizados por kezor_icones_loot.py (fora do Blender).
# Recorta pela silhueta, encaixa com folga em 96 px por casa da mochila (1 × 1, escudos 2 × 2), desenha o contorno escuro de 2 px dos outros
# ícones do Blender e grava Art/icons/items/item_<id>.png. O "Gerar ícones" do Unity usa esses PNGs no atlas.
#
# Uso (Python 3 com Pillow):
#   python3 Art/scripts/kezor_icones_loot_fix.py <pasta com os PNGs de 384 px> <pasta Art/icons/items>
import sys, os
from PIL import Image, ImageFilter

# id do item (ItemDatabase) → modelo de chão (kezor_loot.py); igual a Models.LootModelPath
ICONS = {
    2000: 'Pocao_Vida', 2001: 'Pocao_Vida', 2003: 'Pocao_Vida', 2002: 'Pocao_Mana', 2004: 'Pocao_Mana',
    1000: 'Runa_Aurora', 1001: 'Runa_Eclipse', 1002: 'Runa_Vital', 1003: 'Runa_Vortice',
    1010: 'Mat_PenaBrasa', 1011: 'Mat_Insignia', 1012: 'Mat_RunaMuralha', 1013: 'Mat_PedraVida',
    1100: 'Mat_CouroCurtido', 1101: 'Mat_MinerioFerroNegro', 1102: 'Mat_FioVeu', 1103: 'Mat_CinzaArdente',
    1104: 'Mat_EssenciaSombria', 1110: 'Mat_LingoteAcoRunico', 1111: 'Mat_TecidoEncantado',
    # escudos das faixas altas (kezor_escudos.py): 2 × 2 casas
    # joias (kezor_joias.py): anéis e amuletos 1 × 1
    600: 'Joia_AnelBasalto', 601: 'Joia_AnelPulsoVivo', 602: 'Joia_AnelMareArcana', 603: 'Joia_AnelBrasaAfiada',
    604: 'Joia_AmuletoLume', 605: 'Joia_AmuletoCinzaRunica', 606: 'Joia_AnelGeadaRubra', 607: 'Joia_AmuletoColosso',
    608: 'Joia_AnelOssario', 609: 'Joia_AmuletoMiragemSal', 610: 'Joia_SeloReiPartido',
    122: ('Escudo_PavesOssos', 2), 123: ('Escudo_SalRubro', 2), 124: ('Escudo_BaluarteRachado', 2), 125: ('Escudo_PantanoLugubre', 2),
}
SIZE, PAD, OUTLINE = 96, 6, (18, 14, 12)


def icon(src, cells=1):
    size, pad = SIZE * cells, PAD * cells
    im = Image.open(src).convert('RGBA')
    box = im.getchannel('A').point(lambda a: 255 if a > 8 else 0).getbbox()
    if box:
        im = im.crop(box)
    k = (size - 2 * pad) / max(im.size)
    im = im.resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS)
    out = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    out.paste(im, ((size - im.width) // 2, (size - im.height) // 2), im)
    a = out.getchannel('A').point(lambda v: 255 if v > 40 else 0)
    ring = a.filter(ImageFilter.MaxFilter(5))   # 2 px de contorno
    under = Image.new('RGBA', (size, size), OUTLINE + (0,))
    under.putalpha(ring.point(lambda v: 230 if v else 0))
    under.alpha_composite(out)
    return under


def main(src_dir, dst_dir):
    os.makedirs(dst_dir, exist_ok=True)
    cache = {}
    done = 0
    for item_id, spec in ICONS.items():
        model, cells = (spec, 1) if isinstance(spec, str) else spec
        src = os.path.join(src_dir, model + '.png')
        if not os.path.exists(src):
            continue   # cada lote de renders fica numa pasta: grava só o que estiver nesta
        if model not in cache:
            cache[model] = icon(src, cells)
        cache[model].save(os.path.join(dst_dir, 'item_%d.png' % item_id))
        done += 1
    print('ícones gravados:', done)


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2])
