"""Build the Caldas desktop test package from this checkout and the 0.9.0 archive."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import zipfile

ROOT = Path(__file__).resolve().parents[1]
ENGINE_VERSION = "0.9.4"
REFERENCE = "c748557fd805ee45d5ee331cae6b08790b490f0882333018be9ce4759eaa437e"


def build_engine():
    env = os.environ.copy()
    target = Path(env.get("CARGO_TARGET_DIR", ROOT / "target")).resolve()
    flags = ["-C", "target-cpu=x86-64-v3"]
    for folder, alias in [(Path.home(), "user"),
                          (env.get("CARGO_HOME", Path.home() / ".cargo"), "cargo"),
                          (env.get("RUSTUP_HOME", Path.home() / ".rustup"), "rustup"),
                          (ROOT, "vodka")]:
        flags.append(f"--remap-path-prefix={folder}=/{alias}")
    env.pop("RUSTFLAGS", None)
    env.update(CARGO_ENCODED_RUSTFLAGS="\x1f".join(flags), CARGO_TARGET_DIR=str(target),
               CARGO_PROFILE_RELEASE_LTO="fat", CARGO_PROFILE_RELEASE_CODEGEN_UNITS="1",
               VODKA_BUILD_ID=f"caldas-{ENGINE_VERSION}", LARP_OPUS_SRC="../../third-party/opus-1.5.2")
    subprocess.run(["cargo", "build", "--release", "--locked", "-p", "larp", "--bin", "vodka"],
                   env=env, cwd=ROOT, check=True)
    return target / "release" / "vodka.exe"


def build_launcher(dest):
    subprocess.run(["dotnet", "publish", "caldas-launcher/Caldas.csproj", "-c", "Release",
                    "-o", str(dest)], cwd=ROOT, check=True)
    return dest / "Caldas.exe"


def desktop_notices(dest):
    assets = json.loads((ROOT / "caldas-launcher/obj/project.assets.json").read_text(encoding="utf-8-sig"))
    wanted = {"microsoft.netcore.app.runtime.win-x64": "NET",
              "microsoft.windowsdesktop.app.runtime.win-x64": "WindowsDesktop"}
    for framework in assets["project"]["frameworks"].values():
        for dep in framework.get("downloadDependencies", []):
            pkg = dep["name"].lower()
            if pkg not in wanted:
                continue
            version = dep["version"].strip("[]").split(",")[0]
            paths = [Path(folder) / pkg / version for folder in assets["packageFolders"]]
            source = next(p for p in paths if p.is_dir())
            prefix = wanted.pop(pkg)
            for name in ("LICENSE", "LICENSE.TXT", "THIRD-PARTY-NOTICES.TXT"):
                if (source / name).is_file():
                    target = name if name.endswith(".TXT") else name + ".TXT"
                    shutil.copyfile(source / name, dest / (prefix + "-" + target))
    if wanted or not all((dest / (name+"-LICENSE.TXT")).is_file() for name in ("NET", "WindowsDesktop")):
        raise ValueError("Restore the self-contained Windows launcher before packaging")


def package(dest, reference, engine, launcher):
    binary = engine.read_bytes()
    if f"VODKA-BUILD-ID:caldas-{ENGINE_VERSION};".encode() not in binary:
        raise ValueError("Unexpected engine build ID")
    desktop = launcher.read_bytes()
    for data in (binary, desktop):
        lowered = data.lower()
        for encoding in ("utf-8", "utf-16le"):
            if any(path.encode(encoding) in lowered for path in ("c:\\users\\", "c:/users/")):
                raise ValueError("Build from a neutral path outside the user profile")
    if not desktop.startswith(b"MZ"):
        raise ValueError("Expected the Windows launcher")
    runtime = dest / "runtime"
    runtime.mkdir(parents=True)
    shutil.copyfile(engine, runtime / "vodka.exe")
    shutil.copyfile(launcher, dest / "Caldas.exe")
    for src, name in [("LICENSE", "LICENSE"), ("UPSTREAM.md", "UPSTREAM.md"),
                      ("CHANGELOG.md", "UPSTREAM-CHANGELOG.md"),
                      ("caldas-launcher/README.md", "Launcher.md")]:
        shutil.copyfile(ROOT / src, dest / name)
    for n in reference.namelist():
        if n.startswith("shader-replace/"):
            reference.extract(n, runtime)
        elif n.startswith("licenses/"):
            reference.extract(n, dest)
    for lib in ("opus-1.5.2", "libdeflate-1.27"):
        shutil.copyfile(ROOT / "third-party" / lib / "COPYING", dest / "licenses" / (lib + ".txt"))
    desktop_notices(dest / "licenses")
    count = sum(p.is_file() for p in (runtime / "shader-replace").rglob("*"))
    if count != 183:
        raise ValueError(f"Unexpected shader file count {count}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--reference", type=Path, required=True, help="Official v0.9.0 vodka-win64.zip")
    parser.add_argument("--out", type=Path, required=True, help="New directory for the extracted package")
    parser.add_argument("--engine", type=Path, help="Reuse a locally built Caldas engine")
    parser.add_argument("--launcher", type=Path, help="Reuse a locally published Caldas.exe")
    args = parser.parse_args()
    out = args.out.resolve()
    archive = out.with_name(out.name + "-win64.zip")
    if out.exists() or archive.exists():
        parser.error("Choose an unused output name")
    out.parent.mkdir(parents=True, exist_ok=True)
    with args.reference.open("rb") as stream, tempfile.TemporaryDirectory(dir=out.parent) as tmp:
        if hashlib.sha256(stream.read()).hexdigest() != REFERENCE:
            parser.error("Wrong reference archive or checksum mismatch")
        with zipfile.ZipFile(stream) as ref:
            scratch = Path(tmp)
            stage = scratch / "package"
            package(stage, ref, args.engine or build_engine(),
                    args.launcher or build_launcher(scratch / "publish"))
            with zipfile.ZipFile(scratch / archive.name, "x", zipfile.ZIP_DEFLATED) as z:
                for f in sorted(stage.rglob("*")):
                    if f.is_file():
                        z.write(f, (Path(out.name) / f.relative_to(stage)).as_posix())
            with zipfile.ZipFile(scratch / archive.name) as z:
                if z.testzip() is not None:
                    raise ValueError("Archive verification failed")
            stage.rename(out)
            (scratch / archive.name).rename(archive)
    print(archive)


if __name__ == "__main__":
    main()
