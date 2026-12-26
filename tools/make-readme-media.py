"""Builds the README media from the app's own offscreen renders (demo data only).

    Quotalis.exe --demo --snapshot=<dir>       # renders every state to PNG
    python tools/make-readme-media.py <dir>           # needs Pillow (pip install pillow)

Writes to docs/assets/:
  - the screenshots, copied under stable names (no editing, no mockups)
  - hero.gif: 1270 x 840, about 27 s: the notch, the capsule, Gemini starred, a live activity, Claude, Codex and
    Gemini usage, hovering and pinning a day, the usage strip, the Today slide Git's project list and the split view, each with a one-line caption, joined by short
    crossfades (the live app morphs with springs instead; see docs/RECORDING.md to record that)
  - hero.png: the expanded usage view on the same stage
The stage and captions follow the Risograph design language (cream stock, Instrument Serif in navy ink); captions
are drawn by tools/banner/caption.html in a headless Chrome or Edge. The banner comes from
tools/banner/render.ps1 (no app renders needed); the social preview is described in docs/RECORDING.md.
"""

import shutil
import subprocess
import sys
import tempfile
import urllib.parse
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
ASSETS = ROOT / "docs" / "assets"
STAGE = (239, 231, 214)  # Risograph cream stock
CAPTION = (29, 32, 64)  # navy ink, only for the fallback caption font
CAPTION_PAGE = ROOT / "tools" / "banner" / "caption.html"
CAPTION_HEIGHT = 84
BROWSERS = [Path("C:/Program Files/Google/Chrome/Application/chrome.exe"),
            Path("C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe"),
            Path("C:/Program Files/Microsoft/Edge/Application/msedge.exe")]

# Snapshot name -> asset name.
SCREENSHOTS = {
    "01-compact": "compact",
    "50-compact-claude": "compact-featured-claude",
    "50-compact-gemini": "compact-featured-gemini",
    "50-compact-git": "compact-featured-git",
    "04-activity-claude": "activity-claude",
    "10-expanded-usage": "expanded-usage",
    "11-usage-tooltip": "usage-tooltip",
    "12-usage-strip": "usage-strip",
    "10-expanded-git": "expanded-git",
    "13-split": "split-view",
    "20-notch": "notch",
    "60-privacy-compact-mic": "privacy-compact",
    "30-settings-modules": "settings-modules",
    "30-settings-general": "settings-general",
    "30-settings-position": "settings-position",
    "30-settings-position-end": "settings-auto-hide",
}
# Never copy 30-settings-about: it prints the data folder, which contains the Windows user name.

# The hero animation: (snapshot, seconds on screen, caption).
SEQUENCE = [
    ("20-notch", 1.2, "Out of the way, as a notch"),
    ("01-compact", 1.4, "Your Claude, Codex and Gemini limits, at rest"),
    ("51-compact-favorites-turn-1", 1.4, "Star Gemini and it takes its turn"),
    ("04-activity-claude", 1.3, "Claude Code at work"),
    ("10-expanded-usage", 3.0, "Claude, Codex and Gemini: plan limits and today's tokens"),
    ("80-walk-01-hover", 0.8, "Hover a day for every tool's share"),
    ("80-walk-02-hover", 0.8, "Hover a day for every tool's share"),
    ("80-walk-03-pin", 2.6, "Click to keep it: tokens and API cost per tool"),
    ("12-usage-strip", 2.0, "Or keep the usage strip on screen"),
    ("52-compact-usage-turn-3", 1.5, "Today: every tool's tokens, together"),
    ("10-expanded-git", 3.0, "Every project, coloured by where it stands"),
    ("13-split", 2.6, "Or Usage and GitHub, side by side"),
    ("50-compact-git", 1.2, "Git, at rest"),
    ("01-compact", 1.0, "Quotalis"),
]
FADE_FRAMES = 2
FADE_SECONDS = 0.24
CANVAS = (1270, 840)
TOP = 22  # where the capsule's top edge sits, like the island under the screen edge


def capsule_box(image):
    """Bounding box of the opaque capsule, without its soft shadow."""
    alpha = image.getchannel("A").point(lambda a: 255 if a > 230 else 0)
    return alpha.getbbox()


def place(image, caption=None, canvas_size=CANVAS, top=TOP):
    """The render on the cream stage, capsule centered and its top at `top`, with an optional caption."""
    left, upper, right, lower = capsule_box(image)
    # A capsule taller than the stage (the three-column usage view with a day open) is scaled to fit above the caption.
    room = canvas_size[1] - top - (80 if caption else 24)
    if lower - upper > room:
        scale = room / (lower - upper)
        image = image.resize((round(image.width * scale), round(image.height * scale)), Image.LANCZOS)
        left, upper, right, lower = capsule_box(image)
    canvas = Image.new("RGBA", canvas_size, STAGE + (255,))
    x = canvas_size[0] // 2 - (left + right) // 2
    canvas.alpha_composite(image, (x, top - upper))
    if caption:
        strip = caption_strip(caption, canvas_size[0])
        if strip:
            canvas.alpha_composite(strip, (0, canvas_size[1] - CAPTION_HEIGHT - 6))
        else:
            draw = ImageDraw.Draw(canvas)
            face = font(["georgiai.ttf", "segoeui.ttf"], 28)
            width = draw.textlength(caption, font=face)
            draw.text(((canvas_size[0] - width) / 2, canvas_size[1] - 60), caption, font=face, fill=CAPTION)
    return canvas.convert("RGB")


_strips = {}


def caption_strip(text, width):
    """The caption rendered by caption.html (Instrument Serif needs a browser); None without Chrome or Edge."""
    if text in _strips:
        return _strips[text]
    browser = next((b for b in BROWSERS if b.exists()), None)
    strip = None
    if browser:
        with tempfile.TemporaryDirectory() as tmp:
            out = Path(tmp) / "caption.png"
            url = CAPTION_PAGE.resolve().as_uri() + "?" + urllib.parse.urlencode({"t": text, "w": width})
            subprocess.run([str(browser), "--headless=new", "--disable-gpu", "--hide-scrollbars",
                            f"--user-data-dir={Path(tempfile.gettempdir()) / 'quotalis-banner-profile'}",
                            f"--window-size={width},{CAPTION_HEIGHT}", "--virtual-time-budget=6000",
                            f"--screenshot={out}", url], check=False, timeout=90,
                           stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
            if out.exists():
                strip = Image.open(out).convert("RGBA").crop((0, 0, width, CAPTION_HEIGHT))
    _strips[text] = strip
    return strip


def hero_gif(snaps, out):
    frames, durations = [], []
    stills = [(place(Image.open(snaps / f"{name}.png").convert("RGBA"), caption), seconds) for name, seconds, caption in SEQUENCE]
    for i, (still, seconds) in enumerate(stills):
        frames.append(still)
        durations.append(int(seconds * 1000))
        if i + 1 < len(stills):
            nxt = stills[i + 1][0]
            for step in range(1, FADE_FRAMES + 1):
                frames.append(Image.blend(still, nxt, step / (FADE_FRAMES + 1)))
                durations.append(int(FADE_SECONDS * 1000 / FADE_FRAMES))

    # One shared palette, taken from every state, keeps the file small and the colors stable between frames.
    sample = Image.new("RGB", (CANVAS[0], CANVAS[1] * len(stills)))
    for i, (still, _) in enumerate(stills):
        sample.paste(still, (0, CANVAS[1] * i))
    # Small coloured text (project names, statuses) covers few pixels, so it gets its own share of the palette;
    # otherwise its colours drift, and on the GitHub page they carry meaning.
    vivid = [p for still, _ in stills for p in still.getdata() if max(p) > 150 and max(p) - min(p) > 0.5 * max(p)]
    accents = Image.new("RGB", (len(vivid), 1))
    accents.putdata(vivid)
    colors = []
    for part, count in ((sample, 171), (accents, 80)):
        part = part.quantize(colors=count, method=Image.Quantize.MAXCOVERAGE if part is accents else Image.Quantize.MEDIANCUT)
        colors += part.getpalette()[:count * 3]
    # Exact shades the page is known by: hot pink for uncommitted, and the contribution graph's three whites.
    colors += [255, 105, 180, 255, 255, 255, 191, 191, 191, 128, 128, 128]
    palette = Image.new("P", (1, 1))
    palette.putpalette(colors + [0] * (768 - len(colors)))
    quantized = [f.quantize(palette=palette, dither=Image.Dither.NONE) for f in frames]
    quantized[0].save(out, save_all=True, append_images=quantized[1:], duration=durations, loop=0, optimize=True, disposal=1)


def font(names, size):
    for name in names:
        path = Path("C:/Windows/Fonts") / name
        if path.exists():
            return ImageFont.truetype(str(path), size)
    return ImageFont.load_default()


def main():
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    snaps = Path(sys.argv[1])
    ASSETS.mkdir(parents=True, exist_ok=True)
    for snapshot, asset in SCREENSHOTS.items():
        source = snaps / f"{snapshot}.png"
        if source.exists():
            shutil.copyfile(source, ASSETS / f"{asset}.png")
        else:
            print(f"skipped {asset}.png: {source.name} was not rendered")

    hero_gif(snaps, ASSETS / "hero.gif")
    place(Image.open(snaps / "10-expanded-usage.png").convert("RGBA")).save(ASSETS / "hero.png", optimize=True)
    for name in ("hero.gif", "hero.png"):
        print(f"{name}: {(ASSETS / name).stat().st_size / 1024:.0f} KB")


if __name__ == "__main__":
    main()
