"""Build Cinderhop for local testing on macOS, without switching the open Editor."""
import argparse
import fcntl
import os
from pathlib import Path
import shutil
import subprocess
import sys

PROJECT = Path(__file__).resolve().parents[1]
OUTPUT = PROJECT / "Builds"
VERSION = (PROJECT / "ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0].split()[1]


def editor(platform):
    module = "AndroidPlayer" if platform == "android" else "iOSSupport"
    var = f"UNITY_{platform.upper()}"
    override = os.getenv(var) or os.getenv("UNITY")
    candidates = [Path(override).expanduser().absolute()] if override else [
        root / VERSION / "Unity.app/Contents/MacOS/Unity" for root in (
            Path("/Applications/Unity/Hub/Editor"), Path.home() / "Library/Unity/Editors")
    ]
    for exe in candidates:
        if not exe.is_file() or not os.access(exe, os.X_OK) or len(exe.parents) < 4:
            continue
        if (exe.parents[3] / "PlaybackEngines" / module).is_dir():
            return exe
    sys.exit(f"找不到 Unity {VERSION} 和 {module}。请安装对应模块，或用 {var} 指定 Unity 可执行文件。")


def run_logged(cmd, log, **env):
    print(f"日志  {log}")
    with log.open("w") as stream:
        result = subprocess.run(cmd, stdout=stream, stderr=subprocess.STDOUT,
                                env={**os.environ, **env})
    if result.returncode:
        lines = log.read_text(errors="replace").splitlines()
        errors = [s for s in lines if "error " in s.lower() or "error:" in s.lower()
                  or "Exception:" in s or "FAILURE:" in s]
        print("\n".join(s[:500] for s in errors[-8:] + lines[-12:]), file=sys.stderr)
        sys.exit(f"构建失败，详见 {log}")


def unity_build(platform, work, out):
    exe = editor(platform)
    src = work / "Unity"
    src.mkdir(exist_ok=True)
    # Mirror only the three input directories. Keep the per-platform Library cache.
    for name in ("Assets", "Packages", "ProjectSettings"):
        subprocess.run(["/usr/bin/rsync", "-ac", "--delete", str(PROJECT / name) + "/",
                        str(src / name) + "/"], check=True)
    # The manifest pins two bundled packages to absolute Unity Hub paths.
    hub = Path("/Applications/Unity/Hub/Editor") / VERSION / "Unity.app/Contents"
    if not hub.exists():
        for name in ("manifest.json", "packages-lock.json"):
            file = src / "Packages" / name
            if file.exists():
                file.write_text(file.read_text().replace(str(hub), str(exe.parents[1])))
    ios = platform == "ios"
    method = ("BlazeRush.Core.BlazeRushAutoBootstrap.BuildIOSFromCLI" if ios
              else "BlazeRush.Editor.AndroidBuild.BuildApk")
    args = [exe, "-batchmode", "-quit", "-projectPath", src, "-buildTarget",
            "iOS" if ios else "Android", "-executeMethod", method, "-logFile", "-"]
    print(f"Unity  {exe}")
    run_logged(args, out / "unity.log", BLAZE_IOS_OUTPUT=str(out / "Xcode"))
    if not ios:
        apk = src / "Builds/Android/BlazeRush.apk"
        if not apk.is_file() or not apk.stat().st_size:
            sys.exit("Unity 未生成 APK")
        subprocess.run(["/usr/bin/unzip", "-tq", apk], check=True)
        apk.replace(out / apk.name)
        print(f"APK  {out / apk.name}")


def update_xcode(export):
    dest = PROJECT.parent / "BlazeRushUnity_iOSBuild_v3"
    project = Path("Unity-iPhone.xcodeproj")
    pbx = project / "project.pbxproj"
    cpp = "Il2CppOutputProject/Source/il2cppOutput"
    if not all((export / name).is_file() for name in
               (pbx, "Data/globalgamemanagers", "Libraries/lib_burst_generated.a",
                f"{cpp}/Assembly-CSharp.cpp")):
        sys.exit(f"Unity 导出的 Xcode 工程不完整，请检查 {export}")

    if not dest.exists():
        shutil.copytree(export, dest, symlinks=True)
    elif not (dest / pbx).is_file():
        sys.exit(f"目录已存在但缺少 {pbx}，未覆盖 {dest}")
    else:
        # Keep the local Xcode project, signing settings, icons and extra Raw files.
        # Remove obsolete generated C++ units so IL2CPP cannot compile them twice.
        for name in ("Data", "Libraries", cpp):
            args = ["/usr/bin/rsync", "-ac"]
            if name == cpp:
                args.append("--delete")
            subprocess.run([*args, str(export / name) + "/", str(dest / name) + "/"],
                           check=True)
    print(f"Xcode  {dest / project}")
    print("在 Xcode 里选择设备，按 ⌘R 运行。")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("platform", choices=("ios", "android"))
    platform = parser.parse_args().platform
    out = OUTPUT / ("iOS" if platform == "ios" else "Android")
    work = OUTPUT / ".work" / platform
    out.mkdir(parents=True, exist_ok=True)
    work.mkdir(parents=True, exist_ok=True)
    with (work / "build.lock").open("a") as lock:
        try:
            fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except BlockingIOError:
            sys.exit(f"{platform} 正在构建中")
        unity_build(platform, work, out)
        if platform == "ios":
            update_xcode(out / "Xcode")


if __name__ == "__main__":
    try:
        main()
    except (OSError, subprocess.CalledProcessError) as error:
        sys.exit(str(error))
