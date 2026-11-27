# WPods source

This directory contains unmodified application source and localization files from [FPNDev/WPods](https://github.com/FPNDev/wpods), revision `c250800c522607b3ae3057e16110b7584b1395aa` (version 0.4.4).

WPods is copyright its original contributors and is distributed under GPL-3.0. The original license and third-party notices are included alongside this file. Its audio and Bluetooth implementations remain in the separate `WindowsDock.PodsHost` executable. The dock communicates with that executable through redirected standard streams.

`scripts/Prepare-PodsHost.ps1` produces the adapted source in the build intermediates. It replaces browser panes with the stream adapter, suppresses standalone windows and the tray icon, forwards notifications to the dock, and resolves optional audio assets from the installed bridge directory. No original source files here are modified by that preparation.

The bridge service, signed USB/IP driver and optional native audio models are installed separately using the upstream installer. They are not silently installed, copied into the dock process, or loaded when the AirPods integration is disabled.
