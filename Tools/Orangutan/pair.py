"""Open a local-only test pair. Choose Host A first, then Join B in the other window."""
from pathlib import Path
import argparse
import plistlib
import subprocess
import sys
import tempfile


def executable(folder):
    if sys.platform == "darwin":
        app = folder / "Orangutan.app" / "Contents"
        with (app / "Info.plist").open("rb") as info:
            return app / "MacOS" / plistlib.load(info)["CFBundleExecutable"]
    return folder / "Orangutan.exe"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("player_folder", type=Path, help="Extracted and trusted playtest folder")
    parser.add_argument("--port", type=int, default=7777, help="Loopback port for both windows")
    args = parser.parse_args()
    folder = args.player_folder.resolve()
    exe = executable(folder)
    if not exe.is_file():
        parser.error("Point to the folder containing Orangutan.exe or Orangutan.app.")
    logs = Path(tempfile.mkdtemp(prefix="orangutan-pair-"))
    print("Choose Host A in one window, then Join B in the other. Logs:", logs)
    for role in ("HostA", "GuestB"):
        subprocess.Popen([str(exe), "-osLocal", "-osPort", str(args.port), "-screen-fullscreen", "0", "-screen-width", "960",
                          "-screen-height", "640", "-logFile", str(logs / (role + ".log"))], cwd=folder)


if __name__ == "__main__":
    main()
