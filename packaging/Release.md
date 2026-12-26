Adds Discover filters, sorting and metadata badges, independent Library watched filters and local SRT loading to Stremio 5 for Windows x64.

Download **StremioFeaturePatch-0.1.0-win-x64.exe**, choose **Check setup**, then **Apply patch**. Quit Stremio from the system tray and reopen it from a patched shortcut. Run the same EXE and choose **Restore shortcuts** to revert. Installed files remain in `%LOCALAPPDATA%\StremioFilters`.

The EXE and matching Windows ZIP include Node.js 24.24.0 and its license. GitHub's automatic source archives require a separate Node.js installation. SHA-256 checksums are attached.

This unofficial installer is unsigned. Windows may show a publisher warning. The patch launches a local helper and enables WebView debugging on 127.0.0.1:19247. Local programs can access the WebView while debugging is enabled. Keep the port local.
