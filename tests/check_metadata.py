"""Fail the build if plugin loading and package/build metadata disagree."""
import argparse
import json
from pathlib import Path
import re
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
CORE_PREFIX = "asboldyrev-ValheimModCore-"


def require(condition, message):
    if not condition:
        raise SystemExit(message)


def validate(root, core_root):
    manifest = json.loads((root / "manifest.json").read_text(encoding="utf-8"))
    plugin = (root / "src/HudPlugin.cs").read_text(encoding="utf-8")
    project = ET.parse(root / "src/ValheimHUD.csproj").getroot()

    plugin_version = re.findall(r'public\s+const\s+string\s+Version\s*=\s*"([^"]+)"\s*;', plugin)
    core_requirement = re.findall(r'\[\s*BepInDependency\s*\(\s*ModCore\.Guid\s*,\s*"([^"]+)"\s*\)\s*\]', plugin)
    core_dependencies = [d[len(CORE_PREFIX):] for d in manifest["dependencies"] if d.startswith(CORE_PREFIX)]

    version = manifest["version_number"]
    require(plugin_version == [version], f"HUD version mismatch: plugin={plugin_version}, manifest={version}")
    require(project.findtext("PropertyGroup/Version") == version, "HUD project version must match manifest")
    require(len(core_dependencies) == 1, "Manifest must declare exactly one ValheimModCore dependency")
    require(core_requirement == core_dependencies,
            f"Core version mismatch: BepInEx requires {core_requirement}, manifest requires {core_dependencies}")

    pinned_core = json.loads((core_root / "manifest.json").read_text(encoding="utf-8"))
    require(pinned_core["name"] == "ValheimModCore" and pinned_core["version_number"] == core_dependencies[0],
            f"Pinned build Core {pinned_core['version_number']} differs from required Core {core_dependencies[0]}")
    print(f"Metadata OK: ValheimHUD {version}, ValheimModCore {core_dependencies[0]}.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--core-root", type=Path, required=True)
    args = parser.parse_args()
    validate(ROOT, args.core_root)
