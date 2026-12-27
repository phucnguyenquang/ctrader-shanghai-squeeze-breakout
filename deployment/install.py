"""Validate built cBot metadata/presets and install .algo + editable source without starting any instance."""
from datetime import datetime, timezone
import argparse
import hashlib
import json
from pathlib import Path
import shutil


def sha256(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__, allow_abbrev=False)
    parser.add_argument("--codex-no-backup", action="store_true",
                        help="Skip the pre-install copy for an authorized Codex installation.")
    args = parser.parse_args()
    root = Path(__file__).resolve().parents[1]
    build = root / "ShanghaiSqueezeBreakout" / "bin" / "Release" / "net6.0"
    package = build / "ShanghaiSqueezeBreakout.algo"
    meta_path = build / "ShanghaiSqueezeBreakout.algo.metadata"

    assert package.is_file() and package.stat().st_size > 1000, f"Missing built package: {package}"
    assert meta_path.is_file(), f"Missing metadata file: {meta_path}"

    metadata = json.loads(meta_path.read_text(encoding="utf-8"))[0]
    param_items = {p["PropertyName"]: p for p in metadata["Parameters"]}
    params = {k: v["DefaultValue"] for k, v in param_items.items()}

    assert metadata["FriendlyName"] == "ShanghaiSqueezeBreakout", metadata["FriendlyName"]
    assert metadata["DefaultSymbolName"] == "XAUUSD", metadata["DefaultSymbolName"]
    assert metadata["DefaultTimeFrame"] == "M5", metadata["DefaultTimeFrame"]
    assert params["BotLabel"] == "SSQ_XAU_FTMO"

    preset_files = sorted((root / "presets").glob("*.cbotset"))
    assert len(preset_files) >= 4, "Expected at least four .cbotset presets"
    for preset_path in preset_files:
        preset = json.loads(preset_path.read_text(encoding="utf-8"))
        preset_keys = set(preset.get("Parameters", {}).keys())
        unknown = sorted(preset_keys - set(params.keys()))
        missing = sorted(set(params.keys()) - preset_keys)
        assert not unknown, f"Unknown parameters in {preset_path.name}: {unknown}"
        assert not missing, f"Missing parameters in {preset_path.name}: {missing}"

    robots_dir = Path.home() / "cAlgo" / "Sources" / "Robots"
    assert robots_dir.is_dir(), f"Expected existing cTrader Robots folder: {robots_dir}"

    dest_algo = robots_dir / package.name
    dest_source_dir = robots_dir / "ShanghaiSqueezeBreakout"

    if not args.codex_no_backup and (dest_algo.exists() or dest_source_dir.exists()):
        stamp = datetime.now(timezone.utc).strftime("%Y%m%dT%H%M%SZ")
        backup_dir = root / "deployment" / "backups" / stamp
        backup_dir.mkdir(parents=True, exist_ok=True)
        if dest_algo.exists():
            shutil.copy2(dest_algo, backup_dir / dest_algo.name)
        if dest_source_dir.exists():
            shutil.copytree(dest_source_dir, backup_dir / dest_source_dir.name)

    dest_source_dir.mkdir(parents=True, exist_ok=True)
    inner_bot_dir = dest_source_dir / "ShanghaiSqueezeBreakout"
    inner_bot_dir.mkdir(parents=True, exist_ok=True)
    presets_dest_dir = dest_source_dir / "presets"
    presets_dest_dir.mkdir(parents=True, exist_ok=True)

    for name in ("ShanghaiSqueezeBreakout.cs", "ShanghaiSqueezeBreakout.csproj"):
        shutil.copy2(root / "ShanghaiSqueezeBreakout" / name, inner_bot_dir / name)

    for name in ("ShanghaiSqueezeBreakout.sln", "README.md", "STRATEGY.md"):
        if (root / name).is_file():
            shutil.copy2(root / name, dest_source_dir / name)

    for preset_path in preset_files:
        shutil.copy2(preset_path, presets_dest_dir / preset_path.name)

    shutil.copy2(package, dest_algo)
    shutil.copy2(package, root / "deployment" / package.name)

    algo_sha = sha256(package)
    assert algo_sha == sha256(dest_algo), "SHA-256 mismatch on installed .algo"
    assert algo_sha == sha256(root / "deployment" / package.name), "SHA-256 mismatch on deployment/.algo"

    for name in ("ShanghaiSqueezeBreakout.cs", "ShanghaiSqueezeBreakout.csproj"):
        assert sha256(root / "ShanghaiSqueezeBreakout" / name) == sha256(inner_bot_dir / name)

    record = {
        "installedAtUtc": datetime.now(timezone.utc).isoformat(),
        "name": metadata["FriendlyName"],
        "version": "1.1.0",
        "packagePath": str(dest_algo),
        "sourcePath": str(dest_source_dir),
        "packageBytes": dest_algo.stat().st_size,
        "sha256": algo_sha,
        "defaultSymbol": metadata["DefaultSymbolName"],
        "defaultTimeFrame": metadata["DefaultTimeFrame"],
        "parameterCount": len(params),
        "presetsValidated": [p.name for p in preset_files],
        "instanceStarted": False,
        "verification": "Metadata, preset keys, and SHA-256 hashes verified; no cTrader instance started",
    }

    (root / "deployment" / "installation.json").write_text(
        json.dumps(record, indent=2) + "\n", encoding="utf-8"
    )
    print(json.dumps(record, indent=2))


if __name__ == "__main__":
    main()
