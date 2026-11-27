# AirPods in the dock

The AirPods widget uses the WPods 0.4.4 device and audio implementation at revision `c250800c522607b3ae3057e16110b7584b1395aa`. Its GPL source, original license and third-party notices are in `third_party/WPods`. The adapted implementation runs in a separate headless executable. The dock renders the controls with its existing native theme.

Open Widgets > AirPods, Bluetooth > AirPods controls, or search for AirPods. The widget can also be pinned or favorited. Setup provides a verified download of the upstream bridge installer, or accepts an existing bridge folder.

## Features

| Upstream capability | Dock access |
| --- | --- |
| Connect, disconnect, reconnect, cancel and multiple saved pairs | Device picker and connection actions |
| Left, right, case and Max battery, charging and wear state | Device page, with unknown readings left unknown |
| Nearby offers, including several pairs and their batteries | Taskbar-centered native notification with Connect and Not now |
| Low battery messages | Native notifications, independently switchable |
| Ear and head detection, automatic pause | Device page, using the upstream media pause implementation |
| Off, Transparency, Adaptive and Noise Cancellation | Device page, gated by reported capabilities |
| One-bud cancellation, allow Off, personalized volume and conversation awareness | Device switches and media ducking level |
| Double-press speed, hold duration, stem mode cycling and tone volume | Device page, with at least two stem modes retained |
| Hearing Aid and Media Assist for calls and media | Device page, using enrolled iPhone/iPad hearing settings |
| Pro 3 heart rate | Device page, when the connected hardware reports support |
| Automatic, left and right mic selection | Microphone page |
| Standard, Voice Isolation and Wide Spectrum | Microphone page, with at least one mode retained |
| All upstream suppression models and voice enhancements | Model pickers showing model weight, latency and thread count |
| Stereo mic, optional HD voice and Hands-Free controls | Microphone page and the upstream Bluetooth bridge |
| Low audio and microphone latency | Optional per-pair switches |
| Input/output monitoring and per-source volume | Mixer page, with remembered sources, master enable and device filters |
| Global hotkeys and configurable sounds | Shortcuts page, with recording, clearing and conflict status |
| Sign-in launch and background operation | Existing dock startup registration and an opt-in AirPods monitor |
| Upstream language catalog | Setup language picker and upstream translated control labels |
| Adapter retry, pending restart and bridge updates | Setup page, with explicit actions and status |
| Source, licenses and original attribution | Included source and notices, plus the Setup source link |

The existing dock theme replaces WPods' separate light/dark window and tray UI. There is no browser engine or second tray app in this integration. General dock setup descriptions remain in the dock's language.

## Resource use

Monitoring is off by default. Opening the widget starts the backend if the bridge is available. Leaving all AirPods views stops it after 15 seconds unless background monitoring is enabled. Background monitoring is needed for ear detection, nearby offers and hotkeys while the widget is closed.

Audio models load on microphone capture, not when opening the widget. New profiles use the light GTCRN Standard model, the light DFN3 Voice Isolation model and unprocessed Raw for Wide Spectrum. Existing choices are preserved. Mixer playback and low latency streams are optional. Heavy models remain available but their cost appears in the model picker. The dock and its headless backend share the package's self-contained runtime files rather than shipping a second runtime copy. Native audio libraries and models stay in the separately installed bridge directory.

The headless user process measured about 19 MB of private memory with official native assets, without a browser or processing model loaded. That measurement excludes the separately installed Bluetooth bridge service. Once installed, the service keeps providing Windows' virtual Bluetooth adapter even when the dock's user process has stopped.

## Hardware and setup

The advanced features require WPods' service and signed USB/IP driver. Installing that bridge requires administrator rights, can reconnect Bluetooth devices and may require a Windows restart. Setup remains interactive. Disable WPods' separate sign-in launch when using the dock and keep its tray process closed. Its service can continue running.

Bridge updates use the upstream installer. If it opens the original WPods tray app, close that app before reconnecting the dock's backend.

Features depend on the AirPods model, firmware and Bluetooth adapter. The dock uses reported capabilities and confirmed state. Hearing assistance requires enrollment on an iPhone or iPad, and Hearing Aid requires Transparency. Older pairs without stereo mic support keep the upstream Hands-Free/HD voice limitations. Hardware audio, mic quality and sensor readings must be checked on supported hardware before they can be described as verified.
