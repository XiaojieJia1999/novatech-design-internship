import argparse
import asyncio
import base64
import json
from pathlib import Path
import re
import sys

from mcp import ClientSession, StdioServerParameters
from mcp.client.stdio import stdio_client


SERVER = StdioServerParameters(
    command="uvx",
    args=["--python", ">=3.11", "coplay-mcp-server@latest"],
)


def _split_top_level(text: str, separator: str) -> list[str]:
    parts: list[str] = []
    start = 0
    depth = 0
    quote: str | None = None
    escape = False

    for index, char in enumerate(text):
        if escape:
            escape = False
            continue

        if char == "\\" and quote:
            escape = True
            continue

        if quote:
            if char == quote:
                quote = None
            continue

        if char in ("'", '"'):
            quote = char
            continue

        if char in "[{(":
            depth += 1
            continue

        if char in "]})":
            depth -= 1
            continue

        if char == separator and depth == 0:
            parts.append(text[start:index].strip())
            start = index + 1

    parts.append(text[start:].strip())
    return parts


def _parse_relaxed_value(value: str):
    value = value.strip()
    if not value:
        return ""

    try:
        return json.loads(value)
    except json.JSONDecodeError:
        pass

    lower_value = value.lower()
    if lower_value == "true":
        return True
    if lower_value == "false":
        return False
    if lower_value == "null":
        return None

    if re.fullmatch(r"[-+]?\d+", value):
        return int(value)
    if re.fullmatch(r"[-+]?(?:\d+\.\d*|\.\d+)(?:[eE][-+]?\d+)?", value):
        return float(value)

    if (value.startswith('"') and value.endswith('"')) or (
        value.startswith("'") and value.endswith("'")
    ):
        return value[1:-1]

    return value.replace("\\\\", "\\")


def _parse_relaxed_json_object(arguments_json: str) -> dict:
    text = arguments_json.strip()
    if not (text.startswith("{") and text.endswith("}")):
        raise ValueError("relaxed arguments must be an object, e.g. {key:value}")

    body = text[1:-1].strip()
    if not body:
        return {}

    arguments = {}
    for item in _split_top_level(body, ","):
        if not item:
            continue

        key_value = _split_top_level(item, ":")
        if len(key_value) < 2:
            raise ValueError(f"missing ':' in argument item: {item}")

        key = key_value[0].strip().strip("\"'")
        value = ":".join(key_value[1:]).strip()
        if not key:
            raise ValueError(f"empty key in argument item: {item}")

        arguments[key] = _parse_relaxed_value(value)

    return arguments


def parse_arguments(arguments_json: str) -> dict:
    if arguments_json == "-":
        arguments_json = sys.stdin.read()
    elif arguments_json.startswith("@"):
        with open(arguments_json[1:], "r", encoding="utf-8") as handle:
            arguments_json = handle.read()

    if not arguments_json:
        return {}

    try:
        return json.loads(arguments_json)
    except json.JSONDecodeError as json_error:
        try:
            return _parse_relaxed_json_object(arguments_json)
        except ValueError as relaxed_error:
            raise ValueError(
                f"Invalid JSON arguments: {json_error}. "
                f"Relaxed parsing also failed: {relaxed_error}"
            ) from json_error


async def list_tools() -> int:
    async with stdio_client(SERVER) as (read, write):
        async with ClientSession(read, write) as session:
            await session.initialize()
            tools = await session.list_tools()
            payload = [
                {
                    "name": tool.name,
                    "description": tool.description,
                    "inputSchema": getattr(tool, "inputSchema", tool.input_schema),
                }
                for tool in tools.tools
            ]
            print(json.dumps(payload, ensure_ascii=False, indent=2))
    return 0


async def call_tool(name: str, arguments_json: str) -> int:
    try:
        arguments = parse_arguments(arguments_json)
    except ValueError as exc:
        print(str(exc), file=sys.stderr)
        return 2

    async with stdio_client(SERVER) as (read, write):
        async with ClientSession(read, write) as session:
            await session.initialize()
            result = await session.call_tool(name, arguments)
            for content in result.content:
                if getattr(content, "type", None) == "image":
                    mime_type = getattr(content, "mimeType", None) or getattr(
                        content, "mime_type", "image/png"
                    )
                    suffix = ".jpg" if mime_type == "image/jpeg" else ".png"
                    output_path = Path("Temp") / f"coplay_{name}{suffix}"
                    output_path.parent.mkdir(parents=True, exist_ok=True)
                    output_path.write_bytes(base64.b64decode(content.data))
                    print(f"Saved image to {output_path.resolve()}")
                    return 0
            print(result.model_dump_json(indent=2))
    return 0


async def main() -> int:
    parser = argparse.ArgumentParser(description="Call the Coplay MCP server over stdio.")
    subparsers = parser.add_subparsers(dest="command", required=True)
    subparsers.add_parser("list-tools")

    call_parser = subparsers.add_parser("call")
    call_parser.add_argument("name")
    call_parser.add_argument("arguments", nargs="?", default="{}")

    args = parser.parse_args()
    if args.command == "list-tools":
        return await list_tools()
    if args.command == "call":
        return await call_tool(args.name, args.arguments)
    return 2


if __name__ == "__main__":
    raise SystemExit(asyncio.run(main()))
