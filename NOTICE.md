# WpfLinks

Copyright (c) 2026 rtxvrr

This Source Code Form is subject to the terms of the Mozilla Public
License, v. 2.0. If a copy of the MPL was not distributed with this
file, You can obtain one at https://mozilla.org/MPL/2.0/.

The copyright notice covers original contributions to WpfLinks. The
license text and third-party components retain their own notices.

## Source and dependencies

The corresponding source for a released package is the matching
`v<version>` tag at https://github.com/rtxvrr/WpfLinks. Distribute this
notice with the package. For private builds, give recipients the exact
source tree as well. Check access to the matching source before distribution.

The library uses the Windows Desktop shared framework supplied by .NET.
It has no third-party NuGet dependencies. The test executable uses
[xUnit.net](https://github.com/xunit/xunit) and
[Microsoft.Testing.Platform](https://github.com/microsoft/testfx).
Their dependencies and hashes are recorded in the test project's
`packages.lock.json`. Test binaries, SDKs and CI actions are build tools
and are excluded from the library package.
