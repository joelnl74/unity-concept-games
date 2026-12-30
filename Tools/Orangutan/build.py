"""Native playtest builder. Python 3.10+, standard library only."""
import argparse
import os
from pathlib import Path
import platform
import re
import subprocess
import sys
import tempfile
import zipfile

ROOT = Path(__file__).resolve().parents[2]
TARGETS = {"Windows": "win64", "macOS": "osxuniversal"}
PROFILES = "Assets/OrangutanPlaytest/BuildProfiles/Orangutan-{}.asset"
WORKFLOW = "orangutan-playtest.yml"


def require(ok, hint):
    if not ok:
        raise RuntimeError(hint)


def run(*args, **kwargs):
    return subprocess.run([str(a) for a in args], check=True, **kwargs)


def commit(root):
    value = run("git", "rev-parse", "HEAD", cwd=root, capture_output=True, text=True).stdout.strip()
    require(re.fullmatch(r"[a-f0-9]{40,64}", value), "Unexpected git revision")
    return value


def request(target):
    run("gh", "workflow", "run", WORKFLOW, "--ref", "main", "-f", f"platform={target}", cwd=ROOT)


def native():
    return {"Windows": "Windows", "Darwin": "macOS"}.get(platform.system())


def preflight(root, target, editor):
    version_file = root / "ProjectSettings/ProjectVersion.txt"
    for path in (version_file, root / "Packages/manifest.json",
                 root / PROFILES.format(target),
                 root / "Assets/OrangutanPlaytest/Editor/PlaytestBuild.cs",
                 root / "Assets/OrangutanPlaytest/Runtime/PlaytestPanel.cs"):
        require(path.is_file(), f"Missing {path}. Install the project files at the Unity root.")
    editor_version = re.search(r"^m_EditorVersion:\s*(\S+)", version_file.read_text(), re.M)
    require(editor_version, "Missing project Editor version")
    require(target in TARGETS and target == native(), "Use the matching native runner or --request Both.")
    require(editor.is_file(), f"Set UNITY_EXE to the Unity {editor_version[1]} executable.")
    return editor_version[1]


def network_mode(folder):
    path = folder / "playtest-mode.txt"
    mode = path.read_text(encoding="utf-8-sig").strip() if path.is_file() else ""
    require(mode in {"relay", "local-only"}, "Missing or unknown playtest network mode")
    return mode


def package(folder, target, out, label, verified_mac=False):
    """Package only the native player, excluding build symbols and developer-only output."""
    player = folder / ("Orangutan.exe" if target == "Windows" else "Orangutan.app")
    stamp = folder / "playtest-id.txt"
    require(stamp.is_file() and stamp.read_text(encoding="utf-8-sig").strip() == label,
            "Build did not produce the expected ID")
    if target == "Windows":
        require(player.is_file() and (folder / "Orangutan_Data").is_dir()
                and (folder / "UnityPlayer.dll").is_file(), "Incomplete Windows player")
    else:
        require((player / "Contents/Info.plist").is_file() and (player / "Contents/MacOS").is_dir(),
                "Incomplete macOS app bundle")
        if verified_mac:
            run("codesign", "--verify", "--deep", "--strict", player)
            run("xcrun", "stapler", "validate", player)
            run("spctl", "--assess", "--type", "execute", player)
    mode = network_mode(folder)
    guide = folder / "PLAY.txt"
    guide.write_text(
        f"Orangutan Sandbox | {target} | build {label} | {mode}\n"
        "Extract everything. Both players must use the same build.\n"
        + ( "Launch Orangutan. Host a friend, then Copy invite. Send it privately.\n"
        "Guest pastes the entire invite and chooses Join with invite.\n"
        "When both connect, send a wave each way. Leave before closing the app.\n"
        "If the host exits, start a new room. Do not post invite codes in reports.\n"
        "A wave verifies transport only. Check the team's release notes for playable features.\n" if mode == "relay" else
        "This build has no cloud connection. Use Solo or launch with -osLocal for loopback.\n"),
        encoding="utf-8")
    out.parent.mkdir(parents=True, exist_ok=True)
    require(not out.exists(), f"Refusing to overwrite {out}")
    if target == "macOS":
        # ditto preserves executables, bundle resources, signatures and symlinks.
        run("/usr/bin/ditto", "-c", "-k", "--sequesterRsrc", "--keepParent", player, out)
        with zipfile.ZipFile(out, "a") as archive:
            for f in (stamp, guide, folder / "playtest-mode.txt"):
                archive.write(f, f.name)
    else:
        with zipfile.ZipFile(out, "x", zipfile.ZIP_DEFLATED, compresslevel=3) as archive:
            for f in sorted(folder.rglob("*")):
                rel = f.relative_to(folder)
                if any("DoNotShip" in x or "BackUpThisFolder" in x for x in rel.parts):
                    continue
                if f.is_file() and f.suffix.lower() not in {".pdb", ".mdb"}:
                    archive.write(f, rel.as_posix())
    with zipfile.ZipFile(out) as archive:
        require(archive.testzip() is None, "Corrupt player archive")
        require("PLAY.txt" in archive.namelist() and "playtest-id.txt" in archive.namelist(),
                "Incomplete handoff")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--request", choices=["Both", *TARGETS], help="Dispatch main via GitHub CLI")
    parser.add_argument("--target", choices=list(TARGETS), default=native())
    parser.add_argument("--check", action="store_true", help="Validate runner setup without starting Unity")
    args = parser.parse_args()
    if args.request:
        request(args.request)
        return
    target = args.target
    editor = Path(os.environ.get("UNITY_EXE", "")).expanduser().resolve()
    version = preflight(ROOT, target, editor)
    print(f"Expected Unity {version} on {target}", flush=True)
    ci = os.environ.get("GITHUB_ACTIONS") == "true"
    revision = "local"
    if ci:
        require(os.getenv("GITHUB_REF") == "refs/heads/main", "Only main can publish playtests")
        sha = commit(ROOT)
        require(sha == os.environ.get("GITHUB_SHA"), "Checkout differs from dispatched commit")
        revision = sha[:12]
    if args.check:
        return
    output_root = ROOT / "Builds" / "Playtests"
    output_root.mkdir(parents=True, exist_ok=True)
    workspace = Path(tempfile.mkdtemp(prefix=target + "-", dir=output_root))
    log = workspace / "Unity.log"
    player_dir = workspace / "Player"
    env = dict(os.environ, OS_EXPECTED_UNITY=version, OS_PLAYTEST_OUTPUT=str(player_dir), OS_PLAYTEST_REVISION=revision)
    print(f"Unity log: {log}", flush=True)
    run(editor, "-batchmode", "-quit", "-projectPath", ROOT, "-buildTarget", TARGETS[target], "-standaloneBuildSubtarget", "Player",
        "-executeMethod", "Orangutan.Playtest.Editor.PlaytestBuild.BuildBatch",
        "-logFile", log, cwd=ROOT, env=env, timeout=5400)
    mode = network_mode(player_dir)
    verified = False
    if target == "macOS":
        signer = os.getenv("OS_MAC_SIGN_TOOL")
        if signer:
            require(Path(signer).is_absolute() and Path(signer).is_file(), "Invalid OS_MAC_SIGN_TOOL")
            run(signer, player_dir / "Orangutan.app")
            verified = True
        elif os.getenv("OS_REQUIRE_MAC_NOTARY", "").lower() == "true":
            raise RuntimeError("Signing is required. Set OS_MAC_SIGN_TOOL on the Mac runner.")
    suffix = "-internal" if target == "macOS" and not verified else ""
    attempt = f"-{os.environ['GITHUB_RUN_ID']}.{os.environ['GITHUB_RUN_ATTEMPT']}" if ci else ""
    out = workspace / f"Orangutan-{target}-{revision}{attempt}-{mode}{suffix}.zip"
    package(player_dir, target, out, revision, verified)
    print(out)
    if ci:
        with open(os.environ["GITHUB_OUTPUT"], "a", encoding="utf-8") as stream:
            print("mode=" + mode, file=stream)
            print("archive=" + out.relative_to(ROOT).as_posix(), file=stream)


if __name__ == "__main__":
    try:
        main()
    except (RuntimeError, OSError, subprocess.SubprocessError, zipfile.BadZipFile) as error:
        print("Build stopped:", error, file=sys.stderr)
        sys.exit(1)
