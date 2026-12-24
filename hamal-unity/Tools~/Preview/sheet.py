"""python3 sheet.py ad ad ...  → out/all.png (iki sütun)"""
import sys
from PIL import Image
k = sys.argv[1:]; o = Image.new('RGB', (1800, 507 * ((len(k) + 1) // 2)))
for i, n in enumerate(k): o.paste(Image.open(f'out/{n}.png').convert('RGB').resize((900, 506)), (i % 2 * 900, i // 2 * 507))
o.save('out/all.png')
