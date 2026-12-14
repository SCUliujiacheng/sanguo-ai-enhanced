"""Verify the shipped player flags, not just the Unity editor configuration."""
import json
import re
import subprocess
import sys
from zipfile import ZipFile

import UnityPy

def read_settings(apk):
    with ZipFile(apk) as archive:
        env = UnityPy.load(archive.read("assets/bin/Data/globalgamemanagers"))
    (settings,) = [obj for obj in env.objects if obj.type.name == "PlayerSettings"]
    # The player file can append settings beyond the fields in the public type database.
    # Only compare the two splash flags and the build version stored in the known layout.
    fields = settings.read_typetree(check_read=False)
    return {key: fields[key] for key in
            ("bundleVersion", "m_ShowUnitySplashScreen", "m_ShowUnitySplashLogo")}

def check_android_manifest(apk, aapt):
    tree = subprocess.check_output(
        [aapt, "dump", "xmltree", apk, "AndroidManifest.xml"], encoding="utf-8"
    )
    # Check the final merged, binary manifest. Android Boolean true is 0xffffffff.
    flags = re.findall(
        r'android:name\([^)]*\)="unity\.splash-enable"[^\n]*\n'
        r'\s*A: android:value\([^)]*\)=\(type 0x12\)(0x[0-9a-fA-F]+)', tree
    )
    if len(flags) != 1 or int(flags[0], 16) != 0:
        sys.exit(f"Expected one disabled Android splash flag, got {flags}")
    print("Android manifest unity.splash-enable = false")


if __name__ == "__main__":
    check_android_manifest(sys.argv[1], sys.argv[2])
    result = read_settings(sys.argv[1])
    print(json.dumps(result, ensure_ascii=False))
    if result != {"bundleVersion": "1.10.3", "m_ShowUnitySplashScreen": False,
                  "m_ShowUnitySplashLogo": False}:
        sys.exit("Unexpected version or splash setting in APK")
