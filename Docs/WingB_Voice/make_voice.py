"""Makes Wing B's voice clips from lines.txt with Microsoft's free "Aria (US)" voice (through the edge-tts package, no key needed).
Run it by double-clicking make_voice.bat. It skips clips that are already made, unless their text has changed.
Then in Unity: Bloom Lab > 1e. Link Wing B Voice Clips."""
import asyncio
import pathlib
import sys

import edge_tts

VOICE = "en-US-AriaNeural"
HERE = pathlib.Path(__file__).resolve().parent
OUT = HERE.parent.parent / "Assets/_Greenhouse/WingB_Pollination/Audio/Voice"
MADE = HERE / "made.txt"            # the text each clip was made from


def read(path):
    if not path.exists():
        return {}
    rows = (line.split("\t", 1) for line in path.read_text(encoding="utf-8").splitlines() if "\t" in line)
    return {name: text for name, text in rows}


async def main():
    OUT.mkdir(parents=True, exist_ok=True)
    lines, made, failed = read(HERE / "lines.txt"), read(MADE), []
    for name, text in lines.items():
        clip = OUT / f"{name}.mp3"
        if clip.exists() and clip.stat().st_size > 0 and made.get(name) == text:
            continue
        part = HERE / "part.mp3"
        try:
            await edge_tts.Communicate(text, VOICE).save(str(part))
            part.replace(clip)
            made[name] = text
            print("made", clip.name)
        except Exception as error:
            part.unlink(missing_ok=True)
            failed.append(name)
            print("FAILED", name, error)
    MADE.write_text("".join(f"{n}\t{t}\n" for n, t in made.items() if n in lines), encoding="utf-8")
    print(f"\n{len(lines) - len(failed)} of {len(lines)} clips are ready in {OUT}")
    return 1 if failed else 0


sys.exit(asyncio.run(main()))
