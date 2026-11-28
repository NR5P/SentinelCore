# Wall kiosk (Raspberry Pi) config

The wall tablet is a Pi 4 (Pi OS trixie, labwc, official DSI touch display) running Chromium
full screen against the dashboard with `?kiosk=1`. These are copies of the files that live on it,
kept here so the setup can be rebuilt. Changing them here does not change the Pi: copy them over
by hand (`scp` as the Pi's login user).

**Before copying:** set `KIOSK_DASHBOARD` at the top of `autostart` to your dashboard's address
(for example `https://192.168.1.50:3443`). `autostart` exports it, so `kiosk-launch` and
`kiosk-touch-wake` use the same value; nothing else holds an address.

| File | On the Pi | What it does |
| --- | --- | --- |
| `autostart` | `~/.config/labwc/autostart` | Starts `kiosk-launch` and the screen-sleep watcher |
| `kiosk-launch` | `~/.local/bin/kiosk-launch` | Starts Chromium (Wayland, kiosk, software video decode) once the dashboard answers, keeps it running, recovers a white screen |
| `kiosk-white-check` | `~/.local/bin/kiosk-white-check` | Says whether the screen is solid white (used by `kiosk-launch`) |
| `rc.xml` | `~/.config/labwc/rc.xml` | Real touch for the Goodix screen (`mouseEmulation="no"`), needed for native swiping |
| `kiosk-touch-wake` | `~/.local/bin/kiosk-touch-wake` | Wakes the screen on a tap and runs swayidle |
| `kiosk-screen` | `~/.local/bin/kiosk-screen` | Dim / off / on, called by swayidle |

## Screen sleep

The screen dims and goes dark after the times set in Settings > WALL KIOSK (1 and 5 minutes by
default; `kiosk-touch-wake` re-reads them every minute from `/api/kiosk/screen-sleep`, checking
HTTPS against the dashboard CA saved at `~/.config/sentinelcore/ca.crt`). A tap brings it back. The
dashboard's `kiosk-wake.js` swallows that first tap (it reads the same off time; `screenoff=300`
in the start URL only stands in until it does), and a page Wake Lock (the radar or a camera full
screen) keeps it awake.

Two Pi-specific traps shaped this:

- With `mouseEmulation="no"`, labwc does not count touches as idle activity, so swayidle alone
  never sees a tap. `kiosk-touch-wake` reads the touchscreen directly, runs swayidle as a child and
  restarts it on taps, which resets its timers.
- Never power the display output off (`wlopm --off DSI-1`). On this vc4 DSI panel it cannot be
  turned back on ("Swapchain for output 'DSI-1' failed test") until a reboot. "Off" is backlight 0.

## White screen at boot

On a cold boot Chromium takes about 35 s to start from the SD card, its network service crashes as
it comes up, and the first page load is lost: the tab holds the dashboard address with no page in
it, which shows as a pure white screen. Relaunching Chromium later always works, and waiting for
Wi-Fi, the clock and the dashboard before launching did not prevent it. `kiosk-launch` recovers
from it instead:

- A dashboard tab whose title is still empty after about 16 s is reopened in a fresh tab through
  DevTools (port 9222, bound to 127.0.0.1).
- As a backstop, for 3 minutes after each launch it grabs the screen every 15 s; two solid-white
  grabs in a row kill Chromium, and its loop starts it again (it also restarts Chromium after any
  crash or exit, so `kill $(pgrep -o -x chromium)` is a relaunch).

Chromium refuses DevTools on its default profile, so the kiosk runs on `~/.config/chromium-kiosk`
(move `~/.config/chromium` there once when setting up). Logs go to
`$XDG_RUNTIME_DIR/kiosk-launch.log` and `~/.local/state/kiosk-launch.log`, which survives reboots.
To stop it: `kill $(cat $XDG_RUNTIME_DIR/kiosk-launch.pid)`, then kill Chromium.
