"""Inspect ISO BMFF track metadata without an external video executable."""
import json
import struct
import sys
from pathlib import Path


def boxes(data, start=0, end=None):
    end = len(data) if end is None else end
    while start + 8 <= end:
        size, kind = struct.unpack_from(">I4s", data, start)
        header = 8
        if size == 1:
            size = struct.unpack_from(">Q", data, start + 8)[0]
            header = 16
        if size == 0:
            size = end - start
        if size < header or start + size > end:
            raise ValueError(f"Invalid box at {start}")
        yield kind.decode("latin1"), start + header, start + size
        start += size


def descendants(data, start, end):
    for kind, child_start, child_end in boxes(data, start, end):
        yield kind, child_start, child_end
        if kind in ("moov", "trak", "mdia", "minf", "stbl", "edts"):
            yield from descendants(data, child_start, child_end)


def inspect(path):
    data = path.read_bytes()
    output = {"path": str(path), "bytes": len(data), "tracks": []}
    for kind, start, end in boxes(data):
        if kind != "moov":
            continue
        for kind, start, end in boxes(data, start, end):
            if kind != "trak":
                continue
            track = {}
            for kind, pos, stop in descendants(data, start, end):
                if kind == "hdlr":
                    track["handler"] = data[pos + 8:pos + 12].decode("ascii")
                elif kind == "mdhd":
                    if data[pos] == 0:
                        timescale, duration = struct.unpack_from(">II", data, pos + 12)
                    else:
                        timescale = struct.unpack_from(">I", data, pos + 20)[0]
                        duration = struct.unpack_from(">Q", data, pos + 24)[0]
                    track.update(timescale=timescale, duration=duration / timescale)
                elif kind == "stsd":
                    track["codec"] = data[pos + 12:pos + 16].decode("latin1")
                elif kind == "stss":
                    track["keyframes"] = struct.unpack_from(">I", data, pos + 4)[0]
                elif kind == "stsz":
                    size, count = struct.unpack_from(">II", data, pos + 4)
                    sizes = [size] * count if size else list(struct.unpack_from(">" + "I" * count, data, pos + 12))
                    track.update(samples=count, mediaBytes=sum(sizes), firstSizes=sizes[:8])
            if track.get("duration"):
                track["averageMbps"] = track.get("mediaBytes", 0) * 8 / track["duration"] / 1000000
            output["tracks"].append(track)
    return output


if __name__ == "__main__":
    for name in sys.argv[1:]:
        print(json.dumps(inspect(Path(name)), indent=2))
