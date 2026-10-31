"""Read authored lines and existing Kokoro WAV lengths for editorial planning."""
import argparse
import hashlib
import json
import re
import struct
import wave
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
CACHE = Path.home() / "AppData/LocalLow/DefaultCompany/Game-based learning/TTS/Kokoro-v1"
BAKED = ROOT / "Assets/StreamingAssets/TTS/Prebaked"


def dotnet_string(value):
    data = value.encode("utf-8")
    n = len(data)
    prefix = bytearray()
    while n >= 128:
        prefix.append((n & 127) | 128)
        n >>= 7
    prefix.append(n)
    return bytes(prefix) + data


def key(text, speaker_id, speed):
    data = dotnet_string("kokoro-int8-v1.0-en-2")
    data += struct.pack("<if", speaker_id, speed) + dotnet_string(text)
    return hashlib.sha256(data).hexdigest().upper()


def resolve(text, speaker, voices):
    voice = voices.get("Alex" if speaker == "You" else speaker, dict(speakerId=3, speed=1.0))
    k = key(text, voice["speakerId"], voice["speed"])
    for base in (CACHE, BAKED):
        path = base / (k + ".wav")
        if path.exists():
            with wave.open(str(path), "rb") as audio:
                return dict(seconds=audio.getnframes() / audio.getframerate(), wav=str(path), key=k)
    return dict(seconds=None, key=k)


def audit():
    voices = {v["speaker"]: v for v in json.loads((ROOT / "Assets/Resources/Audio/KokoroVoices.json").read_text())["voices"]}
    nodes = {
        "Start_Introduction", "Room_Mechatronics_ScoringExplanation", "Room_Mechatronics_Topic_4_Control_PID",
        "Room_Mechatronics_Close", "ConceptRoom_Result", "HR_FinalReview", "Room_Mechatronics_Topic_5_Signals",
        "Room_Mechatronics_Open", "ConceptRoom_MultipleChoiceFeedback", "ConceptRoom_MiniGameFeedback",
    }
    rows = []
    for path in (ROOT / "Assets/Yarn").rglob("*.yarn"):
        node = ""
        in_body = False
        for number, raw in enumerate(path.read_text(encoding="utf-8-sig").splitlines(), 1):
            line = raw.strip()
            if line.startswith("title:"):
                node = line[6:].strip()
                in_body = False
            elif line == "---":
                in_body = True
            elif line == "===":
                in_body = False
            elif node in nodes and in_body and line and not line.startswith(("<<", "//", "->")):
                line = re.sub(r"\s+#.*$", "", line)
                speaker, text = line.split(":", 1) if ":" in line and len(line.split(":", 1)[0]) < 12 else ("", line)
                text = text.strip()
                rows.append(dict(node=node, speaker=speaker, text=text, source=str(path.relative_to(ROOT)), line=number,
                                 **resolve(text, speaker, voices)))
    return rows


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", type=Path)
    args = parser.parse_args()
    result = audit()
    if args.out:
        args.out.parent.mkdir(parents=True, exist_ok=True)
        args.out.write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    for row in result:
        sec = "missing" if row["seconds"] is None else f"{row['seconds']:.3f}s"
        print(f"{row['node']} | {row['speaker']} | {sec} | {row['text']}")
