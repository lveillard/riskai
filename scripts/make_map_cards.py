"""Turn the overhead renders of RiskArtReview into the setup-screen map cards.

Capture first, once per map: -executeMethod RiskAI.Editor.RiskArtReview.Capture
--riskai-art-output DIR --riskai-map MAP --riskai-art-terrain --riskai-art-card
Then: python scripts/make_map_cards.py DIR  (requires Pillow)
"""
from pathlib import Path
import sys

from PIL import Image

CARDS = Path(__file__).resolve().parents[1] / 'RiskAI/Assets/RiskAI/Resources/UI/Maps'
MAPS = ('Europe', 'Classic', 'Riverlands', 'NewWorld')

if __name__ == '__main__':
    source = Path(sys.argv[1])
    for name in MAPS:
        shot = next(source.glob(f'*-{name.lower()}-map-card.png'))
        image = Image.open(shot).convert('RGB')
        top = (image.height - image.width // 2) // 2
        image = image.crop((0, top, image.width, top + image.width // 2)).resize((1024, 512), Image.LANCZOS)
        image.save(CARDS / f'{name}.png', optimize=True)
        print(name, shot.name)
