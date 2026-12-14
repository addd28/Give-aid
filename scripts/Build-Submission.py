"""Build a review-only ZIP with verified demo backup/uploads and a SHA-256 manifest.

Run from any directory with --database-artifact pointing to the finalized demo
artifact folder. Does not connect to SQL, install packages, publish or submit.
"""
from __future__ import annotations
import argparse
from datetime import datetime, timezone
import hashlib
import json
import os
from pathlib import Path
import shutil
import zipfile

ROOT = Path(__file__).resolve().parent.parent
EXCLUDED = {"bin", "obj", "node_modules", "dist", "artifacts", ".git", ".vs", "coverage", "TestResults", "test-results", "playwright-report", "__pycache__"}
DIRECTORIES = ("backend", "frontend", "tests", "docs", "database", "scripts", "prompts", ".config")
ROOT_FILES = ("README.md", "AGENTS.md", "GiveAid.slnx", "global.json", ".editorconfig", ".gitignore")

def digest(path: Path) -> str:
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest().upper()

def allowed(path: Path) -> bool:
    name = path.name.lower()
    if any(p in EXCLUDED for p in path.relative_to(ROOT).parts):
        return False
    if name.startswith(".env") and not name.endswith(".example"):
        return False
    return not (name in {"secrets.json", "appsettings.local.json", "appsettings.development.local.json", "launchsettings.local.json"}
                or name.endswith((".bak", ".trn", ".mdf", ".ldf", ".log", ".user", ".suo", ".pyc")))

def source_files():
    for name in ROOT_FILES:
        path = ROOT / name
        if path.is_file():
            yield path
    for directory in DIRECTORIES:
        for parent, dirs, files in os.walk(ROOT / directory, followlinks=False):
            dirs[:] = [d for d in dirs if d not in EXCLUDED and not (Path(parent) / d).is_symlink()]
            for name in files:
                path = Path(parent) / name
                if path.is_file() and not path.is_symlink() and allowed(path):
                    yield path

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--database-artifact", required=True, type=Path)
    args = parser.parse_args()
    database = args.database_artifact.resolve()
    if not database.is_relative_to(ROOT / "artifacts" / "submission"):
        raise SystemExit("Demo artifact must be inside artifacts/submission.")
    evidence = json.loads((database / "backup-verification-final.json").read_text(encoding="utf-8-sig"))
    backup = Path(evidence["BackupFile"])
    if backup.parent != database or digest(backup) != evidence["Sha256"]:
        raise SystemExit("Backup path/hash mismatch.")
    if not all(evidence.get(k) for k in ("CopyOnly", "Checksum", "VerifyOnly", "FullRestore", "CheckDb", "IllustrativeOnly", "DemoUserLoginVerified")):
        raise SystemExit("Required SQL/demo verification is incomplete.")
    stamp = datetime.now(timezone.utc).strftime("%Y%m%d_%H%M%S_%f")
    output = ROOT / "artifacts" / "submission" / ("STAGING_GIVE-AID_" + stamp)
    stage = output / "staging" / "GiveAid"
    stage.mkdir(parents=True, exist_ok=False)
    for source in source_files():
        dest = stage / source.relative_to(ROOT)
        dest.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(source, dest)
    # Application configuration in source must not carry live secret values.
    for path in (stage / "backend").rglob("appsettings*.json"):
        if path.name == "appsettings.Example.json":
            continue
        config = json.loads(path.read_text(encoding="utf-8-sig"))
        if config.get("ConnectionStrings", {}).get("GiveAid") or config.get("Jwt", {}).get("SigningKey"):
            raise SystemExit(f"Refusing configured secret in {path.name}")
    (stage / "database" / "backup").mkdir(parents=True)
    shutil.copy2(backup, stage / "database" / "backup" / "GiveAid_Demo.bak")
    uploads = stage / "database" / "uploads"
    uploads.mkdir()
    for entry in evidence["UploadedFiles"]:
        source = database / "uploads" / entry["FileName"]
        if source.parent != database / "uploads" or digest(source) != entry["Sha256"] or source.stat().st_size != entry["Length"]:
            raise SystemExit("Upload bytes/hash mismatch.")
        shutil.copy2(source, uploads / source.name)
    handoff = stage / "submission"
    handoff.mkdir()
    shutil.copy2(database / "DEMO_ACCESS.local.md", handoff / "DEMO_ACCESS.local.md")
    (handoff / "STAGING.md").write_text(
        "# STAGING — review required\n\n"
        "All demo accounts, organizations, amounts and results are illustrative.\n"
        "Admin/User access and expiring guest lookup: DEMO_ACCESS.local.md.\n"
        "Batch/Group/student IDs/mentor/feedback/signatures are not supplied.\n"
        "Browser desktop/mobile QA and real application screenshots remain pending\n"
        "unless a later verified evidence index explicitly records them.\n"
        "Use README and docs/SETUP.md; restore only into a NEW database and include uploads.\n"
        "This package is not submitted automatically.\n", encoding="utf-8")
    selected = {
        "backend-build.log": ROOT / "artifacts/phase08/backend-build-corrected.log",
        "backend-tests.log": ROOT / "artifacts/phase07-browser/phase08-20261104-backend-tests.log",
        "frontend-tests.log": ROOT / "artifacts/phase08/frontend-tests.log",
        "frontend-lint.log": ROOT / "artifacts/phase08/frontend-lint.log",
        "frontend-build.log": ROOT / "artifacts/phase08/frontend-build.log",
        "model-drift.log": ROOT / "artifacts/phase08/model-drift.log",
        "schema-consistency.json": ROOT / "artifacts/phase08/schema-consistency.json",
        "demo-workflow.json": ROOT / "artifacts/phase08/demo-workflow.json",
        "guest-cleanup-result.json": ROOT / "artifacts/phase07-browser/post-guest-qa/guest-cleanup-result-20261104.json",
        "backup-verification.json": database / "backup-verification-final.json",
        "package-tool-restore.log": ROOT / "artifacts/phase08/package-tool-restore.log",
        "package-dotnet-restore.log": ROOT / "artifacts/phase08/package-dotnet-restore.log",
        "package-backend-build.log": ROOT / "artifacts/phase08/package-backend-build.log",
        "package-npm-ci.log": ROOT / "artifacts/phase08/package-npm-ci.log",
        "package-frontend-tests.log": ROOT / "artifacts/phase08/package-frontend-tests.log",
        "package-frontend-lint.log": ROOT / "artifacts/phase08/package-frontend-lint.log",
        "package-frontend-build.log": ROOT / "artifacts/phase08/package-frontend-build.log",
        "extracted-verification.json": ROOT / "artifacts/phase08/extracted-verification.json",
    }
    evidence_dir = stage / "evidence"
    evidence_dir.mkdir()
    for name, source in selected.items():
        if not source.is_file():
            raise SystemExit(f"Missing required evidence: {name}")
        shutil.copy2(source, evidence_dir / name)
    screenshot_dir = ROOT / "artifacts/phase08/screenshots"
    if screenshot_dir.exists():
        for source in screenshot_dir.iterdir():
            if source.is_file() and source.suffix.lower() in {".png", ".md", ".json"}:
                (evidence_dir / "screenshots").mkdir(exist_ok=True)
                shutil.copy2(source, evidence_dir / "screenshots" / source.name)
    manifest = [{"Path": p.relative_to(stage).as_posix(), "Length": p.stat().st_size, "Sha256": digest(p)}
                for p in sorted(stage.rglob("*")) if p.is_file()]
    (stage / "MANIFEST.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding="utf-8")
    archive = output / (output.name + ".zip")
    with zipfile.ZipFile(archive, "x", compression=zipfile.ZIP_DEFLATED, compresslevel=6) as zip_file:
        for path in sorted(stage.rglob("*")):
            if path.is_file():
                zip_file.write(path, "GiveAid/" + path.relative_to(stage).as_posix())
    with zipfile.ZipFile(archive) as zip_file:
        if zip_file.testzip():
            raise SystemExit("ZIP CRC check failed.")
        if any(".." in Path(n).parts or not n.startswith("GiveAid/") for n in zip_file.namelist()):
            raise SystemExit("Unexpected ZIP path.")
        verification = output / "verification"
        zip_file.extractall(verification)
    extracted = verification / "GiveAid"
    for entry in manifest:
        if digest(extracted / entry["Path"]) != entry["Sha256"]:
            raise SystemExit("Extracted file hash mismatch.")
    receipt = {"Archive": str(archive), "Sha256": digest(archive), "ExtractedRoot": str(extracted),
               "ManifestFiles": len(manifest), "CrcAndExtractedHashes": True, "Status": "STAGING",
               "DependencyInstallAndRuntime": "Not run by this builder; separate verification required"}
    (output / "package-receipt.json").write_text(json.dumps(receipt, indent=2), encoding="utf-8")
    print(json.dumps(receipt, indent=2))

if __name__ == "__main__":
    main()
