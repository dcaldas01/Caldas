# Building Caldas 1.0.0

This release contains a modified GPL-3.0-or-later engine and launcher based on VIctory Suspect 2.4.0, upstream source revision 1a128554. The internal engine API stays at 2.4.0 to retain the same graphics controls, TOML settings and device features. The version shown to players, the Windows file versions and the release tag use Caldas numbering.

## Environment

Use Windows x64, PowerShell 7.5+, the x64 MSVC developer environment, the Windows SDK with RC and DXC, Git, Rust 1.98.1 for x86_64-pc-windows-msvc, Python 3 and Node.js. The Tauri window uses WebView2. Keep the directory structure intact, including shared/payload. These files supply the optional menu under its own licences.

## Build from the release tag

1. In the engine directory, run `cargo build --locked --profile dist --target x86_64-pc-windows-msvc -p suspect`. The Windows release uses `-C target-cpu=x86-64-v3`, an embedded resource icon and the Rust Opus decoder. Set `DXC` and `RC` to the SDK compiler paths if needed. The installed filename is `victory-suspect.exe` for driver and settings compatibility. The build does not use a PGO training trace.
2. In launcher/src-tauri, run `cargo build --locked --release --features tauri/custom-protocol --bin victory-suspect-launcher`. Copy the resulting program as `Caldas.exe`. The release uses CFLAGS=-DNDEBUG, CARGO_PROFILE_RELEASE_LTO=false and CARGO_PROFILE_RELEASE_CODEGEN_UNITS=16. The UI assets are embedded. The executable uses the package address and digests in engine-release.json.
3. For a build you compiled locally, use the versions panel to add your own folder or zip, with a matching build-info.json. For a packaged engine use scripts/build-engine.ps1 in a clean Git checkout, then scripts/package-engine.ps1 with -Artifact, -RuntimeDlls, -NvidiaFiles and a new -OutDirectory. The third-party DLLs and licences are in the released engine archive. The script checks the required file hashes. Keep the archive contents at its root.
4. For a new release, set project to caldas in build-info.json. Use the independent release version and the engine_api feature level. Put the exact final engine ZIP size, SHA-256, executable SHA-256, shader generation and GitHub asset URL in launcher/src-tauri/engine-release.json **before** compiling the launcher. Use your own repository, verification key and signed manifests for a separate fork. Private signing material is never part of the source distribution.

## Verification

Run the launcher tests with `cargo test --locked --release --lib` in a disposable profile. The GPU tests require D3D12/D3D12Core.dll next to the test program. Run `Caldas.exe --get-engine --out installed.json` in a fresh writable folder to install the pinned engine. The download can be replaced by an identical archive beside the executable. After choosing the game folder, `Caldas.exe --plan --out plan.json` verifies the launch plan without starting gameplay. The report can contain personal paths. Keep it private. The `--check-updates` command verifies the selected channel without installing an update.
