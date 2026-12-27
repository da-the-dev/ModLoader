"""Makes the zip that players download: pack.py <build folder> <zip to make>"""

import sys
import zipfile
from pathlib import Path


def main() -> None:
    build = Path(sys.argv[1])
    with zipfile.ZipFile(sys.argv[2], "w", zipfile.ZIP_DEFLATED) as release:
        release.write(build / "ModLoader.Mod.dll", "Plugins/ModLoader.Mod.dll")
        release.write(build / "ModLoader.Core.dll", "UserLibs/ModLoader.Core.dll")
        for name in ["Install ModLoader.bat", "Uninstall ModLoader.bat"]:
            # Windows needs its own line endings, whatever machine packs the zip.
            lines = (Path("installer") / name).read_bytes().splitlines()
            release.writestr(name, b"\r\n".join(lines) + b"\r\n", zipfile.ZIP_DEFLATED)


if __name__ == "__main__":
    main()
