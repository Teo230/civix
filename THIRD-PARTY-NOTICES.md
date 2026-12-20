# Third-party notices for Civix

The AGPL-3.0-only designation covers original Civix code. Third-party components retain their own copyright and license terms. Keep these notices, the referenced license files and all applicable notices from the runtime and base image when redistributing a build.

## Web assets

| Component | Origin and license | Distributed files |
| --- | --- | --- |
| Tabler Core 1.8.4 | [Tabler](https://github.com/tabler/tabler), MIT | tabler.min.css and [tabler-LICENSE.txt](src/Civix.UI/wwwroot/tabler-LICENSE.txt) |
| Material Symbols 0.51.0 | [Google](https://github.com/google/material-design-icons) via [marella/material-symbols](https://github.com/marella/material-symbols), Apache-2.0 | outlined.css, material-symbols-outlined.woff2 and [material-symbols-LICENSE.txt](src/Civix.UI/wwwroot/material-symbols-LICENSE.txt) |

The two license files are also served under `/_content/Civix.UI/`. Tabler is built on Bootstrap 5. Retain the CSS banner and copyright notices. The npm lock file also resolves @popperjs/core 2.11.8 (MIT). Its JavaScript is not copied into the current Civix distribution.

## Framework, templates and container

Civix uses ASP.NET Core, including Blazor framework assets and adapted template files. The SDK resolves Microsoft.AspNetCore.App.Internal.Assets (MIT) for the selected .NET 10 patch. See the [ASP.NET Core repository](https://github.com/dotnet/aspnetcore) and [runtime notices](https://github.com/dotnet/runtime/blob/main/THIRD-PARTY-NOTICES.TXT).

The Dockerfile builds with the Microsoft .NET SDK and runs on the ASP.NET Core 10 image. The SDK build stage is separate from the runtime. Microsoft's distribution terms, the operating system packages and their notices remain applicable independently. Retain the notices shipped under /usr/share/dotnet and the package copyright files in the runtime image. Review the resolved image digest and its components for each release.

## MIT notices

The MIT License (MIT)

Copyright (c) 2018-2026 The Tabler Authors

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in
all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
THE SOFTWARE.

The MIT License (MIT)

Copyright (c) 2011-2025 The Bootstrap Authors

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in
all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
THE SOFTWARE.

The MIT License (MIT)

Copyright (c) .NET Foundation and Contributors

All rights reserved.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
