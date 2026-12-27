# Contributing to WpfLinks

## Pick a task

Check [the register](docs/tasks.md) for the next unused integer. Reserve
it with a short English title, target version and a sentence describing
observable behavior. Use at least three digits. Never recycle numbers,
even for cancelled tasks or after a release.

Start `release/v0.1.0` from `master` for version 0.1.0. Start each task
from its release branch. For example, the branch for task 001 is
`001-set-up-the-solution`. Every commit for that task has the subject
`001: Set up the solution`. Put distinctions between changes in the body.
Use lowercase hyphen-separated words from the exact title in the branch.
Keep the number and title unchanged throughout review.

The owner makes project commits using the existing verified personal
GitHub identity. Verify both `git var GIT_AUTHOR_IDENT` and
`git var GIT_COMMITTER_IDENT` locally. Never impersonate the owner or
change global Git settings. Contributors can report steps to reproduce
a bug or propose a change for review.

## Check the change

On Windows, install the exact SDK in `global.json`. In PowerShell 7 at the repository root run

```powershell
dotnet restore WpfLinks.slnx --locked-mode
dotnet build WpfLinks.slnx -c Release --no-restore
dotnet test --solution WpfLinks.slnx -c Release --no-build
./eng/Test-Api.ps1
./eng/Test-Upgrade.ps1
dotnet run --project samples/WpfLinks.Demo -c Release --no-build -- --check
$env:SOURCE_DATE_EPOCH = git log -1 --format=%ct
dotnet pack src/WpfLinks/WpfLinks.csproj -c Release --no-build -o artifacts
Get-FileHash artifacts/WpfLinks.1.0.0.nupkg
./eng/Verify-Package.ps1
./eng/Test-Documentation.ps1
./eng/Test-Consumers.ps1
```

Keep full history for the compatibility checks. The first client calls the
v0.1.0 API. The upgrade fixture builds Framework 3.5, Framework 4.8 and .NET 10
clients from the last 0.2 snapshot, swaps the library under each unchanged
binary and checks XAML, rendering and editing. The 3.5 upgrade client uses
CLR 4. Windows CI separately exercises the packaged client on CLR 2 when
available.

Review changes to the supported surface against `tests/WpfLinks.Tests/WpfLinks.api.txt`.
The test reads all six assemblies. A bracketed prefix indicates a target-specific
signature. Set `$env:WPFLINKS_SNAPSHOT = '1'` during a local test run to write
a candidate under `artifacts`. Compare that file before copying approved
additions. Keep existing members and defaults compatible throughout 1.x.
The separate v0.1.0 check must continue to pass.

The consumer script copies the test project to a package-specific
directory under `artifacts` and creates a local feed. It builds for three
Framework versions and the Core and Windows targets through .NET 10.
It reports which desktop runtimes are available locally. Windows CI
adds the other Framework versions and archived runtime packages with
`-Set Windows`. The `-Set Next` pass needs SDK 11.0.101. Details are in
the [compatibility matrix](docs/compatibility.md). To select a different
package folder, pass `-Directory` to both scripts.

The documentation check compiles the README examples and the two-list sample
against the local package. Use `./eng/Record-Examples.ps1` to regenerate the
two patch bay GIFs from the demo's offscreen WPF visual tree. This optional
step needs FFmpeg and ffprobe. It reads no desktop pixels.

Run packaging in a fresh PowerShell session at the clean commit you want
to distribute. The SDK uses `SOURCE_DATE_EPOCH` for the ZIP entry times.
Without that value, identical assemblies can yield different package
hashes. Use a fresh output directory for each comparison.

For byte-for-byte reproduction, extract the official Windows x64 SDK
archive for the pinned version to an empty directory. Put that directory
first on PATH and set `DOTNET_ROOT` to it in the build shell only. Check
`dotnet --info` against the workflow log. A different compiler host
runtime changes portable PDB metadata and the identifier in the DLL.
The workflow isolates the SDK from the runner's installed runtimes.
Use current serviced runtimes for deployed applications.

For input changes, try ordinary clicks, editing, Shift-drag, Escape and
capture loss in the demo. Resize and scroll while links are present.
Keep instructions reproducible. State the tested environment and limits.
Use specific English prose, descriptive headings and original examples
in documentation, articles and change descriptions. Explain non-obvious
constraints in comments. Remove filler and claims without evidence.

1. Stage named paths. Inspect `git diff --cached --check`,
   `git diff --cached --stat` and the full `git diff --cached`. Check new
   files, generated output, credentials and personal information.
2. Separately inspect the remote URL and visibility, commit metadata,
   patches and all reachable outgoing blobs. On the first push review
   `git log --all --root -p` and `git rev-list --objects --all`. On later
   pushes fetch first and examine every intended ref against the remote.
   A deleted secret is still in history. Stop on any doubt.
3. After review and a passing Windows build, fast-forward the release
   branch to the task. If tasks diverged, integrate on the task branch
   with the same subject and retest. Never rewrite a release branch.
   CI builds, tests and packs on pushes and pull requests with read-only
   permissions. It never publishes packages.

## Cut a release

Check version metadata and lock files. Run the checks in a clean checkout
and confirm Windows CI on the exact candidate. Keep `master` at the previous
stable release until these checks pass. Create an annotated tag such as
`v0.1.0` on the tested release tip. On `master`, run
`git merge --ff-only release/v0.1.0`. The tag, retained release branch and master must
identify the same commit at release time. Never move a tag or delete or
rewrite the completed release branch. Branch the next release from master.
Rebuild an old version by checking out its tag and running the commands
above with that tag's SDK. Keep package publication and public access
separate owner decisions.

Retain the MPL notice in source, include the license and source location
with binaries, and record third-party terms in [NOTICE.md](NOTICE.md).
Review dependency and hash changes before updating lock files.
