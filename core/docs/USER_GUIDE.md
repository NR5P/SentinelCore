# Sentinel Core — User Guide

This is the guide to actually *using* the system day to day: the dashboard, the AI alerts,
the trigger zones, the Telegram bot, and every setting you can tune. For installing or
rebuilding the software itself, see [DEPLOYMENT.md](DEPLOYMENT.md) instead.

## Contents

1. [What this system does](#1-what-this-system-does)
2. [Opening the dashboard](#2-opening-the-dashboard)
2a. [The iOS, Android, and Apple TV apps](#2a-the-ios-android-and-apple-tv-apps)
3. [The EVENTS tab — everything the cameras caught](#3-the-events-tab--everything-the-cameras-caught)
3a. [The TIMELINE tab — trigger-clip review](#3a-the-timeline-tab--trigger-clip-review)
3b. [Semantic search — finding events by what the picture shows](#3b-semantic-search--finding-events-by-what-the-picture-shows)
3c. [The WEATHER tab — forecast, radar and warnings](#3c-the-weather-tab--forecast-radar-and-warnings)
4. [The LIVE tab — viewing your own cameras](#4-the-live-tab--viewing-your-own-cameras)
4c. [The MOVIES tab — your own movies and TV shows](#4c-the-movies-tab--your-own-movies-and-tv-shows)
4d. [The MUSIC tab — the household's own music](#4d-the-music-tab--the-households-own-music)
4e. [The PODCASTS tab — shows the server downloads for you](#4e-the-podcasts-tab--shows-the-server-downloads-for-you)
5. [The CAMERAS tab — adding your own cameras](#5-the-cameras-tab--adding-your-own-cameras)
5a. [Pan/Tilt/Zoom (PTZ) — moving cameras that support it](#5a-pantiltzoom-ptz--moving-cameras-that-support-it)
5b. [Gate/door open check — a safety check independent of motion alerts](#5b-gatedoor-open-check--a-safety-check-independent-of-motion-alerts)
5c. [Camera Groups — cross-camera recording & incident correlation](#5c-camera-groups--cross-camera-recording--incident-correlation)
5d. [Using a laptop or phone as a camera](#5d-using-a-laptop-or-phone-as-a-camera)
6. [Motion zones on your own cameras](#6-motion-zones-on-your-own-cameras)
6a. [The AUTOMATIONS tab — custom MQTT & webhook rules](#6a-the-automations-tab--custom-mqtt--webhook-rules)
6ab. [Schedules — doing something at a time, at sunset, or when it gets dark](#6ab-schedules--doing-something-at-a-time-at-sunset-or-when-it-gets-dark)
6ac. [Board automations — cards that add and move themselves](#6ac-board-automations--cards-that-add-and-move-themselves)
6b. [Multi-frame analysis — reducing false positives from a single frame](#6b-multi-frame-analysis--reducing-false-positives-from-a-single-frame)
6c. [One arrival, not four alerts — repeat triggers from one camera](#6c-one-arrival-not-four-alerts--repeat-triggers-from-one-camera)
6d. [The FILES tab — the family file library, its backup drives, and the nightly duplicate check](#6d-the-files-tab--the-family-file-library-its-backup-drives-and-the-nightly-duplicate-check)
6e. [The ORGANIZER tab — notes, calendar, reminders and boards](#6e-the-organizer-tab--notes-calendar-reminders-and-boards)
7. [The SETTINGS tab](#7-the-settings-tab)
7a. [System health — how hard the server is working](#7a-system-health--how-hard-the-server-is-working)
8. [Vision analysis backend — local, cloud, or both](#8-vision-analysis-backend--local-cloud-or-both)
9. [Prompt profiles — what the AI is told to look for](#9-prompt-profiles--what-the-ai-is-told-to-look-for)
10. [License plate recognition & known vehicles](#10-license-plate-recognition--known-vehicles)
10a. [Known Faces — local face recognition](#10a-known-faces--local-face-recognition)
10b. [Package Theft Watch — noticing a delivery that disappears](#10b-package-theft-watch--noticing-a-delivery-that-disappears)
11. [The Telegram bot](#11-the-telegram-bot)
11a. [Discord alerts](#11a-discord-alerts)
12. [Email](#12-email)
13. [MQTT & Home Assistant](#13-mqtt--home-assistant)
13a. [The DEVICE HUB tab — controlling lights & other MQTT devices](#13a-the-device-hub-tab--controlling-lights--other-mqtt-devices)
13b. [The ALARM tab — a home alarm built from your sensors](#13b-the-alarm-tab--a-home-alarm-built-from-your-sensors)
14. [Apple HomeKit](#14-apple-homekit)
15. [Why didn't I get an alert? (rate limiting & suppression, explained)](#15-why-didnt-i-get-an-alert-rate-limiting--suppression-explained)
16. [Self-monitoring](#16-self-monitoring)
16a. [Spider webs and insects on the lens](#16a-spider-webs-and-insects-on-the-lens)
17. [Bug reports](#17-bug-reports)
18. [Where your data lives](#18-where-your-data-lives)
19. [Troubleshooting](#19-troubleshooting)

---

## 1. What this system does

There are two independent pieces running on your home server:

- **The bridge** (port 5080) — receives snapshot images from Blue Iris whenever it detects
  motion, sends each one to an AI vision model with a set of questions, decides whether it's
  worth telling you about, and sends alerts (email, Telegram, etc.) when it is. By default this
  uses a local model (Ollama) and never leaves your network. An offsite cloud model can be used
  instead, or as an automatic backup if the local one is unavailable — see
  [section 8](#8-vision-analysis-backend--local-cloud-or-both).
- **The dashboard** (port 3320, "SENTINEL_CORE") — a web page for browsing what the bridge has
  seen, adding your own extra cameras (separate from Blue Iris), drawing motion-detection
  zones on them, and editing every setting above without touching a config file by hand.

Both pieces can also independently trigger the *same* AI analysis and the *same* alerts
(email/Telegram) — Blue Iris images always have, and your own added cameras can too if you
turn that on for a given camera's trigger zone. See [section 6](#6-motion-zones-on-your-own-cameras).

## 2. Opening the dashboard

Point a browser at `http://<your-server's-LAN-IP>:3320`. The first visit asks you to create the
admin account (see below); after that, every visit starts with a sign-in. It's designed for
LAN-only use, so don't expose port 3320 (or 5080) to the internet yourself - use Internet
Exposed Mode (see DEPLOYMENT.md) if you want to reach it from outside.

**About the "Not Secure" label.** Browsers show this because the dashboard is served over plain
HTTP, which is fine on a home network you trust — nothing is broken. If it bothers you, or if
you've turned the login on and would rather your password wasn't sent in the clear, HTTPS is
available; see [DEPLOYMENT.md](DEPLOYMENT.md) section 14a. It isn't automatic, because no
certificate authority on the internet will issue a certificate for a private address like
`192.168.1.50`, so it takes either your own certificate authority or a domain you own. If you
ever see the dashboard warn that it was reached from *outside* your network, take that one
seriously — that's a different thing entirely, and means the port is more exposed than intended.

Across the top you'll see a status indicator ("LINK ESTABLISHED" / "LINK LOST") showing
whether the dashboard can currently reach its own backend, and a row of tabs: **events**,
**timeline**, **live**, **movies**, **music**, **podcasts**, **cameras**, **organizer**,
**weather**, **files**, **automations**, **alarm**, **device hub**, **docs**, **settings** and
**accounts**. The ones that are their own feature (movies, music, podcasts, organizer, files,
alarm and device hub) only appear while that feature is switched on in SETTINGS.

The very first time you open the dashboard, it asks you to **create the admin account** - a
username and a password of at least 8 characters. Until that account exists the server does
nothing else: no cameras, no settings, no events, and the apps can't sign in (they show a
message pointing back here). This has to be done from a browser on the same network as the
server; it can't be done from outside your home. Keep the password somewhere safe - it's the
one that manages the whole server, and it's what you'll type into the phone, Mac, TV and
Windows apps.

Once you're signed in, a short setup wizard walks through the essentials (it also comes back
after clicking **Re-Run Setup Wizard** in Settings → Bridge): an API key for Blue Iris
(generated for you automatically), which AI backend analyzes snapshots, adding at least one
camera, and optional notifications. Every step past the welcome screen can be skipped, and
everything it touches can also be changed later in SETTINGS - nothing about it is one-way or
final.

**The login.** Required from the start, so nobody else on your network - and no web page someone
there happens to open - can watch your cameras or change your settings. Add accounts for other
people in the household under the **accounts** tab: an *Admin* can change everything, a
*Viewer* can watch cameras and see events but not change settings. Signing out and changing
your username/password are in SETTINGS → LOGIN. You *can* turn the login off there as well,
which opens the dashboard to anyone who can reach it - only worth doing on a network where you
trust every device and every person, and never on a server reachable from the internet. There's a short lockout after repeated wrong
attempts from the same device. Signing in issues a session that's remembered for 30 days, but
note that it lives only in the server's memory - restarting the service (which happens on every
update) signs everyone out.

If a purchased install is missing its `license.lic` file (or it's been altered), a thin amber
notice appears under the dashboard's top bar, and an "UNLICENSED" watermark appears across
snapshot images, live video, and trigger clips. The watermark shows everywhere you can see a
camera, not just in the dashboard - the iPhone, iPad, Mac, Android and Apple TV apps all draw the
same mark, for everyone signed in, whatever their account role. Both are informational only -
every feature, including viewing those images and video, keeps working exactly as normal either
way, nothing is blocked. To clear it, open SETTINGS → LICENSE and upload the `.lic` file you were
emailed - it's verified and written to disk immediately, no restart needed. The apps pick the
change up on their next refresh.

## 2a. The iOS, Android, and Apple TV apps

Everything above describes the web dashboard, but native apps exist for iPhone/iPad, Android,
and Apple TV too. They talk to the same server over the same API — there's no separate account
system, and turning login on or off in the dashboard (see above) applies to every app equally.

**Finding your server.** The first time you open any of the apps, the setup screen searches
your local network automatically and shows *"Found on your network"* with any server it locates
by name — tap one to connect. This uses the same local-network discovery the server advertises
by default (`Discovery: Enabled` in `SentinelCore.Web/appsettings.json` — see
[DEPLOYMENT.md](DEPLOYMENT.md) section 14c); if that's been turned off, or the phone is on a
different network/VLAN than the server, nothing will show up. Either way, a manual address field
(`http://192.168.1.50:3320`) is always available right there too, so discovery is a convenience,
never a requirement.

**iOS and Android** are close to full parity with the web dashboard: Events, Timeline, Live
view, adding/editing cameras, PTZ control, trigger zones, Automations, and every Settings section
including [Known Faces](#10a-known-faces--local-face-recognition) enrollment (with a direct
camera-capture option the web UI doesn't have) and [System health](#7a-system-health--how-hard-the-server-is-working).

On both, the Live grid can be arranged the same way the dashboard's can: press and hold a tile,
then drag it over the one whose place you want it to take. The arrangement is stored against
your login on the server, not on the phone — so the order you set on your iPhone is the order
you'll find on your Android tablet and in your browser, and nobody else's grid moves. The Apple
TV app shows that same arrangement but can't change it — a remote is a poor drag device, so
arrange it on a phone or in the dashboard and the TV follows.

**Apple TV** is deliberately smaller in scope — live camera viewing, the alert feed, trigger
history, and settings, but no camera/account administration and no PTZ controls (those stay on
iOS/Android/web, where they're easier to use anyway). Its one feature the other apps don't have:
if a high-confidence alert fires while the Apple TV app itself is the one on screen, it
automatically switches to a full-screen live view of the camera that triggered — no need to
leave what you're doing and go find the right camera. If you're watching something else (Apple
TV+, another app), you still get a normal system notification banner, just not the automatic
full-screen switch — tvOS doesn't allow one app to draw over another app's video.

**Mac and Windows.** The iPhone app also runs on the Mac, with the same screens. There is a
Windows app too, which signs in to the same server the same way. On the Mac, a camera can be
deleted from **Settings → Cameras → Manage Cameras** with the trash button on its row, by
right-clicking it and choosing **Delete Camera…**, or with the red **Delete Camera** button in
Edit Camera (which the iPhone and iPad have as well); each asks first.

**The newer tabs are in every app.** Movies, Music, Podcasts, the Organizer and Weather appear in
the apps as they do on the dashboard (each only while it's switched on), Apple TV included:

- **Weather** shows the same sections as the dashboard's — alerts, now, a radar map you can zoom
  with storm tracks, warnings, the SPC outlook and radar sites as overlays and a **Play** loop, storms
  near home, the severe outlook, rain and snow ahead, the hours ahead, the multi-day forecast and the
  forecaster's discussion. The location is set in Settings, not on the tab. See
  [section 3c](#3c-the-weather-tab--forecast-radar-and-warnings).
- **Board automations** are built on iPhone, Mac, Android and Windows the same way as on the
  dashboard: **⚡ Automations** on an open board, then **Build a rule** or a recipe, placing blocks
  into WHEN / ONLY IF / THEN (on Android, tap a block to add it). See
  [section 6ac](#6ac-board-automations--cards-that-add-and-move-themselves).
- **Movies** has **+ Add**, Downloads, deleting a movie and the "not in your library" offer on every
  app; the Apple TV can't manage torrent sites. See [section 4c](#4c-the-movies-tab--your-own-movies-and-tv-shows).

**Quick Add (iPhone, Mac, Android).** A **Quick Add** widget for the Home Screen (and on iPhone the
Lock Screen; on the Mac the desktop or Notification Center) takes a reminder, note or event in one
go: **Say it** with the microphone, or **Type it…**. The medium size has **Reminder**, **Note** and
**Event** buttons to choose the kind yourself; otherwise it's worked out from your words, by fixed
rules on the device, not an AI:

- *Note* — "note to self the wifi password is on the router", "jot down …", "note: …".
- *Event* — "put dentist on my calendar Friday from 2 to 3pm", "schedule lunch with Pat tomorrow at
  noon for 90 minutes", "add a meeting with Bob next Tuesday 11 to 1pm", "new event family reunion
  October 10".
- *Reminder* — "remind me tomorrow at 5 to call mom", "todo: renew passport friday", "add pay the
  water bill to my reminders", and anything that isn't clearly a note or an event.

You see what it understood (and can switch the kind) before pressing **Add Reminder**, **Add Note**
or **Add Event**. An event with a start time but no end lasts an hour; a day with no time makes an
all-day event, or a reminder due that day. It goes into your Personal space (Family when login is
off). The app must already be connected to the server with the Organizer on and synced once. On the
Mac, **File → Quick Add…** (⇧⌘N) opens the same thing.

**Siri and voice.** On iPhone, iPad and Mac you can say, for example, "Add a reminder to Sentinel
Core", "Remind me in Sentinel Core", "Make a note in Sentinel Core", "Add an event to my Sentinel Core
calendar" or "What's due in Sentinel Core", and use the same actions in Shortcuts. On Android, press
and hold the app icon for **Voice reminder** and **Voice note**. The Reminders screen in the apps
has a mic button too ([section 6e](#6e-the-organizer-tab--notes-calendar-reminders-and-boards)).

Push notifications (a phone/TV alert even when the app itself isn't open) are configured
separately — see [docs/PUSH_NOTIFICATIONS.md](PUSH_NOTIFICATIONS.md).

## 3. The EVENTS tab — everything the cameras caught

One list of everything that has happened, newest first, refreshing itself every 30 seconds (or
click **refresh** to force it). It covers both sources at once: alerts Blue Iris sent over, and
motion your own cameras caught in a trigger zone (section 6).

This used to be two tabs — FEED for analysed alerts and TRIGGERS for motion. A camera that
forwards its motion for AI analysis produces both records for a single moment, so the same event
appeared twice, once with the description and once with the clip. They are now joined into one
card per thing that happened.

Each card shows:

- The snapshot image
- Which camera it came from
- How long ago it happened, and the exact time
- A **▶ clip** badge when a clip was recorded around it — click the image to play it, rather
  than opening the still
- A green **notified** badge if this event actually triggered an alert — hover it to see why

What else a card shows depends on whether anything analysed the frame:

- **Analysed** — the AI's plain-English description of what it saw, and the event type it
  classified it as (e.g. person at gate, vehicle entering).
- **Motion only** — the name of the zone that caught it, in italics, and a `motion only` label
  instead of an event type. Nothing described it because nothing looked at it: that camera has
  "Send triggers to the AI and alert pipeline" switched off, or the hand-off was refused. Turn
  that toggle on for the camera (section 6) if you want descriptions for it.
- **Superseded** — no description either, but for a different reason: a newer frame from the same
  camera overtook this one in the queue before it was analysed, so it was stood down deliberately.
  The clip and the still are kept, and the newer card describes the same moment. See
  [section 6c](#6c-one-arrival-not-four-alerts--repeat-triggers-from-one-camera).

If an analysed card has no image, either `Bridge:SaveImages` is off or the image failed to save;
the AI's text analysis is still recorded either way.

**show hidden** lists motion the AI rejected as nothing (marked ⚠ nothing found) plus anything
still awaiting a verdict (… checking) — see "Only showing triggers that turned out to be real"
in section 6.

**Ask a question.** The box above the filters lets you ask in plain English - "what happened
last night?", "did anyone come to the gate today?", or a how-to/configuration question like
"how do I turn on quiet hours?". The same local AI that analyzes your alerts answers using
either your recent event history or this User Guide, whichever the question is actually about -
never both at once, which keeps answers fast and on-topic. It's the same underlying feature as
the Telegram bot's chat (Settings → Telegram Chat controls it either way - off there means off
here too), just usable without a Telegram account. Questions about your cameras answer in
seconds; how-to/configuration questions read through part of this guide first and can take
closer to a minute on a modest local machine - both are normal.

**Tell it to do something.** The same box also does a few things when you say so:

- **Reminders** - "remind me to call mom tomorrow at 5", "add a reminder to renew the truck
  registration Friday"
- **Calendar events** - "add the dentist to my calendar Friday at 3pm", "put vet appointment on
  the calendar tomorrow at 10am for 2 hours", "schedule haircut Monday at 2:30" (one hour unless
  you say how long; no time makes it an all-day event; no day at all and it asks which day)
- **Notes** - "make a note that the gate code changes next week", "note: chickens need more feed"
- **Lights, switches, plugs and fans** in the Device Hub - "turn off the office lights", "switch
  the fireplace fan on". Gates, garage doors, locks and covers are deliberately left out: those
  open the house, so they stay in the Device Hub where pressing them is on purpose.

These are recognised by plain rules, not by the AI, so they happen instantly and the date always
comes out the way the Organizer's mic button reads it (same rules, same days). Reminders, events
and notes go into your own personal space - or Family when login is off - exactly as if you'd
typed them into the Organizer, and every app picks them up on its next sync. The answer says
what was done, with an **undo** button that takes it straight back. Anything the rules don't
recognise as a request is asked as a question instead, so a near-miss costs you an answer, never
a wrong entry. These work even with Telegram Chat turned off, since no AI is involved - and with
Telegram Chat on, you can say the same things to the Telegram bot (section 11).

**Searching and filtering.** Above the list is a filter bar:

- A text box that searches the AI's description (e.g. searching "package" finds every event
  whose summary mentions one), debounced so it doesn't refetch on every keystroke. With
  **Semantic Search** on it also matches on what the picture actually shows, rather than only
  on words the AI happened to write — see
  [section 3b](#3b-semantic-search--finding-events-by-what-the-picture-shows)
- A **camera** dropdown and an **event type** dropdown, both populated from everything that's
  ever appeared in history — not just what's currently shown
- **From** / **to** date fields to bound the search to a range
- A **notified only** toggle to hide everything that didn't actually alert

The **event type**, **notified only**, and text-search filters describe the AI's own output, so
switching any of them on leaves out motion-only rows — nothing analysed those, so they can't
match. Camera and date filters apply to everything.

Every filter combines with the others (all must match), and the count at the top of the tab
reflects the current filter, not the total history. **clear** resets everything back to the
unfiltered, most-recent-50 view.

## 3a. The TIMELINE tab — trigger-clip review

This is a day index of Sentinel's AI events, not a continuous 24-hour recording. Pick a camera
and date to see its events across the local day. Each short green range is a saved trigger
clip, limited to the configured seconds before and after that event; no video is saved for the
space between green ranges. Colored marks show every AI event, including events whose source
clip has since been removed. Drag inside a green range or click an event to inspect it, use the
previous/next controls to move between events, or press **play** to review the clips in order.
Playback automatically skips every unsaved gap.

The object filter covers people, vehicles, animals, packages, plates, and other detections.
The severity filter is derived from the AI confidence and whether Sentinel recommended a
notification. Review state is stored by the Sentinel server, so marking an item reviewed on
an iPhone is immediately reflected on Android, macOS, iPad, and the web dashboard.

For Blue Iris cameras, the trigger recording remains in Blue Iris. Sentinel securely reads the
alert-linked clip and proxies timestamp frames, so Blue Iris credentials are never sent to a
phone or browser. The timeline's `EventClipPreSeconds` and `EventClipPostSeconds` settings
control the window Sentinel exposes; configure Blue Iris to record at least the same pre- and
post-trigger duration and to record only when triggered if that is your retention policy.
Sentinel does not create or retain a full-day Blue Iris copy.

For cameras recorded directly by Sentinel, its recorder maintains only a small rolling
pre-trigger buffer and writes an MP4 for the configured trigger window. It continuously
deletes unused buffer pieces rather than archiving the day.

For cameras whose friendly event name differs from the Blue Iris short name, add a mapping in
the main app's `BlueIris` settings:

```json
"CameraMappings": {
  "gate camera front door": "gateCamera",
  "driveway": "DrivewayHD"
}
```

Blue Iris's web server must be enabled and reachable from the Sentinel server. The configured
Blue Iris account must be allowed to view clips. If a day shows its AI marks but says
**trigger clips unavailable**, verify the Blue Iris URL, account, permissions, camera short
name, and mapping. If an individual event says **NO CLIP**, its Blue Iris alert record was not
found or its clip is no longer retained. The Blue Iris alert action must send `&ALERT_DB` in
the `alertId` field (the supplied PowerShell command already does). A mapping is needed for each
Blue Iris camera you want to review.

## 3b. Semantic search — finding events by what the picture shows

Off by default. The EVENTS text box normally matches words in the AI's written description, which
means you can only find an event using vocabulary the AI happened to choose. Search "red truck"
and you get nothing if the summary said "a maroon pickup".

With **Settings → Semantic Search** on, every saved alert image is additionally run through a
local CLIP model that turns the picture itself into a vector describing its visual content. The
same search box then matches against that too, so "red truck" or "person in a blue jacket" finds
the event whether or not those words were ever written down.

**What it costs.** Two real things, not just a toggle:

- A **one-time ~577MB model download** to this machine the first time it's used.
- **Per-alert processing** on every alert image, comparable to Known Faces. On a modest machine
  that is a genuine addition to how long each alert takes, which is why this is off by default.

Searching itself stays fast however long your history gets — only the encoding, done once per
alert, is expensive.

**Minimum Similarity** controls how close a visual match has to be before it shows up. Lower
finds more and includes weaker matches; higher shows only close ones. The default (0.20) comes
from measured CLIP scores, where a correct image/caption match scored about 0.25–0.27 and a wrong
one about 0.17–0.24 — a narrow band, so small changes here matter more than the range suggests.

Only alerts analysed *after* you turn this on are encoded; older events stay text-searchable only.

## 3c. The WEATHER tab — forecast, radar and warnings

The weather where the server is: what it's doing now, a zoomable radar map with the storms on it
tracked, the next two days hour by hour, the seven-day forecast, and the severe-weather outlook,
with any watches, warnings and advisories in force across the top.
Everything comes from the US National Weather Service (weather.gov), which is free and needs no
account or key — so the tab covers the United States and its territories, and says so plainly if
the location is somewhere else.

**It needs your location.** Set it once under **Settings → LOCATION** (the same one schedules use
to follow the sun): type a town and press Find, or enter the latitude and longitude yourself. Until
then the tab offers to take you there. Nothing is fetched until somebody opens the tab, and nothing
runs while it's closed. While it's open, the server asks weather.gov for the forecast every ten
minutes and for fresh radar and storm tracks every two, and keeps one copy so several open
dashboards share it rather than each asking. The coordinates go to weather.gov to ask for the
forecast. The map also fetches map pictures (from the NWS's map server and Esri's basemap), the
storm-tracking and warning-outline feeds (republished by the Iowa Environmental Mesonet) and the
Storm Prediction Center's outlook — those ask for the area on screen, not for your address. All of
it goes through the server, and only while the tab is open.

What's on it, top to bottom:

- **Watches, warnings and advisories** for the location, worst first: red for severe and extreme,
  amber for moderate, blue for the rest. Click one for the full text and what to do.
- **A storm banner** when it matters: home is inside a warning outline (with the hail size, wind
  speed and tornado wording the warning carries), or a tracked storm's path passes within ten miles
  of home — with roughly when it arrives and how close it passes. Click a storm to see it on the map.
- **NOW** — the nearest NWS observation station's latest report: temperature, what it feels like
  when wind chill or heat index apply, today's high and low, humidity, dew point (with how muggy
  that is), wind and gusts, pressure and which way the barometer is heading, visibility, sunrise,
  sunset, hours of daylight and the moon's phase. Above the details, one line on what's next —
  when rain (or snow, or storms) is likely to start or stop in the next twelve hours. The station
  is usually an airport a few miles away — its name is under the panel — so a degree or two of
  difference from the porch is normal. If the nearest station hasn't reported, the next one over
  is used.
- **RADAR** — a map you can drag, scroll or pinch to zoom from the whole country down to street
  level, with home marked by a pulsing cyan pin. **◎** shows where the device you're holding is
  (a blue dot — the browser asks permission first, and only over HTTPS); **⌂** flies back to home;
  **⛶** goes full screen (Esc to leave). **Play** runs the last hour or so as a loop; the slider
  steps through it by hand, and the clock in the corner turns amber on an older frame. Layers:
  - *national* — **Reflectivity** (rain, snow and hail everywhere), **Precip type** (rain vs snow
    vs ice), **Echo tops** (how tall the storms are — 40,000 ft and up is a strong thunderstorm).
  - *one radar's own products* — **Reflectivity (hi-res)** (the sharpest look at a storm's shape),
    **Velocity** (wind toward the radar in green, away in red — bright green against bright red is
    rotation), **Hail / rain / snow** (what the radar thinks each echo is), **Rain last hour** and
    **Storm total rain**. These default to the radar nearest home; pick another in the **radar**
    list or click a radar dot on the map.
  - *on top* — **storm tracks** (each storm the radars are tracking, coloured by threat: grey
    ordinary, yellow strong, orange severe hail, red rotating, magenta tornado vortex signature,
    with a dashed line to where it will be in 15, 30, 45 and 60 minutes — click one for its hail
    odds and size, storm top, VIL, speed and distance), **warnings** (the actual warning outlines,
    click for hail, wind and tornado details), and **SPC outlook** (today's severe risk areas).
  The colour key and a short explanation of the chosen layer are under the map. Your choices are
  remembered in this browser.
- **STORMS NEAR HOME** — the storms within 100 miles, the ones headed your way first.
- **SEVERE OUTLOOK** — the Storm Prediction Center's risk for home today and the next two days on
  its 1-to-5 scale, and today's odds of a tornado, large hail and damaging wind nearby.
- **RAIN & SNOW AHEAD** — how much rain (and snow and ice, when there is any) the NWS expects in the
  next 24 hours and 7 days, and the best chance of thunder.
- **The next 48 hours** — a chart of temperature, feels-like and chance of rain, over a strip you
  can scroll sideways with each hour's conditions and wind. Hover an hour for gusts, humidity,
  cloud cover and expected rain.
- **The 7-day forecast** — a card per day with the high and low (and a bar showing where that sits
  in the week's range), conditions, chance of rain and wind. Click a day for the NWS's written
  forecast for the day and the night.
- **FORECASTER DISCUSSION** — the local NWS office's own notes on why the forecast says what it
  does and how sure they are. Click to open.

Times are shown in the location's own time zone, so it reads right even from a phone two zones
away. If a station is down or weather.gov has a bad minute, the parts that did answer stay on
screen with a note about the one that didn't, and the last good answer is kept — marked as such —
rather than replaced with an error. Refresh in the corner asks again straight away.

**Being told, not just shown.** The tab only shows what's in force while you're looking at it. To
have a tornado watch or a flood warning sent to you as it's issued — by email, Telegram, or push to
the apps — turn on **Settings → WEATHER ALERTS** and pick the kinds of weather and the level
(warnings only, watches and warnings, or everything). See
[section 7](#7-the-settings-tab) under *Weather Alerts*.

## 4. The LIVE tab — viewing your own cameras

Shows live video from cameras you've added yourself (see the next section) — **not** your
Blue Iris cameras, and this view has nothing to do with alerts or the AI. Streams only start
while you have this tab open and stop the moment you leave it, so it's not something you'd
leave open all the time.

**Arranging the tiles.** Grab the **⠿** handle in the top-right corner of any tile and drag it
where you want it — the camera you care about most can sit first instead of wherever the
alphabet put it. (Keyboard: focus a handle with Tab and use the arrow keys.) The order is saved
against **your own login**, so everyone with an account arranges their own grid and nobody
rearranges anyone else's. If login is turned off, there's only one arrangement, shared by
everyone using the dashboard. Cameras added later join the end of the grid rather than pushing
your tiles around, and deleting a camera leaves the rest where you put them.

### 4a. Making the live view real-time — install go2rtc

Out of the box, live tiles play over HLS: dependable everywhere, but structurally a few seconds
behind the camera — HLS downloads video in chunks, a chunk can't be downloaded until it has
finished being recorded, and chunks can only start on a keyframe, so the camera's own keyframe
interval sets a floor under the delay that no amount of tuning removes.

Installing **[go2rtc](https://github.com/AlexxIT/go2rtc)** on the server lifts that floor: the
dashboard automatically switches its live tiles to WebRTC, which pushes frames continuously and
typically sits a few hundred milliseconds behind the camera. Nothing else changes — recording,
motion detection and snapshots all keep working exactly as before.

Each tile actually climbs a ladder of three transports and settles on the best one it can get:
**WebRTC**, then **MSE**, then **HLS**. The middle rung matters most in exactly the case that
defeats the top one — WebRTC needs its own UDP media port reachable from the viewer, which a
Cloudflare Tunnel, a VPN or a strict firewall won't carry, while MSE rides the same authenticated
HTTPS connection as the rest of the dashboard. So a tile that can't establish WebRTC drops to MSE
and stays within a couple hundred milliseconds of it, rather than all the way back to HLS. Only a
tile that can get neither falls back to HLS. Both of the top two rungs come from go2rtc; without
it installed, every tile is on HLS.

The iPhone and Apple TV apps climb the same ladder minus the WebRTC rung, for the same reason —
a phone away from the house rarely has a reachable media port — so they run on MSE and fall back
to HLS only if it fails.

Which rung a tile ended up on is shown on the tile itself, and every change is written to the
server log, so "why was the feed stuttering last night" stays answerable after the fact.

The Linux release installer (`install.sh` in the release .zip) installs go2rtc for you. Otherwise
setup is: install the single binary, restart the server. On a Mac `brew install go2rtc`; on
Linux download the binary for your architecture from the go2rtc releases page, `chmod +x` it,
and put it somewhere on the PATH (e.g. `/usr/local/bin/go2rtc`). If you'd rather keep it
elsewhere, set `Go2Rtc:Path` in `SentinelCore.Web/appsettings.json` to its full path. The
server starts and supervises it by itself — there is no go2rtc config to write, and its own API
is kept loopback-only (the dashboard always goes through the server's login). If another go2rtc
already runs on the box (Frigate bundles one), that's fine — this one uses its own ports
(11984/18554/18555, changeable under `Go2Rtc:` in `appsettings.json`).

### 4b. If you're staying on HLS: check the camera's keyframe interval

Without go2rtc, the one setting that genuinely reduces live delay is on the **camera itself**:
the keyframe / I-frame interval (Reolink calls it **Interframe Space**). Set it to 1 second —
or `1x` where it's expressed as a multiple of the frame rate. A camera sending a keyframe every
4 seconds forces roughly 8–12 s of delay; every 1 second brings that to roughly 3–4 s.

Do **not** lower the frame rate to chase latency: most cameras express the keyframe interval in
frames, so fewer frames per second means keyframes arrive *further apart in time* — more delay,
not less.

## 4c. The MOVIES tab — your own movies and TV shows

A family movie and TV library, like Jellyfin or Plex, built into the dashboard and every app
(Apple TV included). The server scans folders of video files, fetches posters, descriptions,
ratings and cast from TMDB (The Movie Database), and plays the films back to whatever device
you're on. The tab only appears once **Settings → MOVIES & TV → Enabled** is turned on.

**What's on it.** **Home** has a featured title across the top, then these rows, each hidden
while it's empty — hover a row for its arrows, or swipe it on a phone:

- *Continue watching* — anything half-watched, plus the next episode of a show you're following.
- *My List* — what you've saved with the **My List** button on a movie's or show's page. Each
  person has their own.
- *Recently added movies*, *Recently added shows* and *New episodes*.
- *Most played* — what the whole household presses Play on most.
- *Top rated* — TMDB rating 7 or more that you haven't watched (needs the TMDB key).
- Three genre rows, a different three each day.
- *Watch again* — things you've finished.

**Movies** and **TV Shows** are poster grids with a search box, a genre filter, sorting (title,
recently added, year, rating, most played), an **unwatched** toggle and a **my list** toggle.
**surprise me** opens something at random from what you're looking at, unwatched titles first.
Click any poster for its page: the description, cast, the file's quality (e.g.
`1080p · HEVC · EAC3 5.1 · 1.4 GB`), **Play** or **Resume**, **Start over**, **Mark watched** and
**My List**. A show's page lists its seasons and episodes, and **Play S1 · E3** always points at
the next one to watch.

**Deleting a movie (admins).** A movie's page has a **Delete** button, in the dashboard and in
every app. It asks first, then deletes the file from the server's disk for everyone — if the
film had a folder to itself the whole folder goes, otherwise the video and the files named after
it (subtitles, poster) — and forgets its watched state and plays. It can't be undone. It's only
offered for movies on the server's own disks, not for TV shows or episodes, and not for a film on
another computer's share.

**Adding a library (admins).** The first time, the tab asks for one: give it a name, choose
**Movies** or **TV Shows**, and pick the folder with **browse** (the number beside each folder
is how many videos sit directly inside it, which makes the right one easy to spot). Later, the
**⚙ libraries** button lists every library with its item count and last scan, and lets you add,
edit, rescan or remove one. Removing a library never touches the files themselves. Scans run in
the background with live progress, and playback keeps working while they do.

How to lay out the folders:

- **Movies:** one file per film, loose or in its own folder — `17 Again (2009)/17.Again.2009.1080p.mp4`
  is read as "17 Again", 2009. Release junk (1080p, BluRay, x265, YIFY…) is ignored.
- **TV:** one folder per show, episodes named `S01E02`, `1x02`, or inside `Season 1/` folders.
- A `poster.jpg`, `folder.jpg` or `fanart.jpg` next to the files beats TMDB's artwork, and
  `.srt` / `.vtt` subtitle files with the same name as the video are picked up.

**Making a folder that isn't there yet.** **+ New folder** in the picker makes a folder inside
the one you're looking at (on the server or on another computer's share) and opens it, so a
new *TV Shows* library doesn't need a trip to the server first. Every app's picker has it, and
so do the Music and Podcasts pickers.

**Movies on another computer.** The server reads shared folders itself — Windows file sharing,
a Mac with File Sharing turned on, a NAS — so there's nothing to mount, on Linux, Windows or a
Mac. In the folder picker, under **Network computers**:

- **Find computers** lists the Macs and NAS boxes that announce themselves on your network.
  Windows PCs don't, so for one of those use **+ Add a computer** and type the PC's name or
  address.
- Signing in takes an account *on that computer* — for a Windows PC, the Windows account (a
  Microsoft account works: its email and password). Leave the username blank to try as a guest,
  the way Explorer and Finder do. The sign-in is saved, so you only do it once per computer, and
  **sign-in** beside a computer changes it.
- Then open the computer, pick its shared folder and the folder inside it, and **Use this
  folder**. Typing a path such as `\\PC\Movies\Films` into the path box works too.

Libraries on another computer play and scan like any other; while that computer is switched
off the library simply shows nothing new until it's back. Two things only work for movies on the
server's own disks: deleting a movie, and downloading into the library (below). Music and
Podcasts use the same saved sign-ins, so a computer you signed in to for Movies already works
there.

**The TMDB key.** Titles, artwork and descriptions come from TMDB, which needs a free API key:
make an account at themoviedb.org, then *Settings → API → request a key (Personal use)*, and
paste either the "API Key" or the longer "API Read Access Token" into **Settings → MOVIES & TV**.
Without a key everything still plays, with titles taken from the file names. If a film was
matched to the wrong title, an admin opens it and uses **Fix match…** to pick the right one; that
choice is locked so later scans keep it.

**How playback works.** An MP4 the browser can decode plays straight from the file, so seeking
is instant. Anything else (MKV, AVI, a codec the device can't play) is converted on the fly by
**ffmpeg** on the server — usually just repackaged, which is quick; a full conversion runs at
about real time, so jumping far ahead may take a moment. ffmpeg must be installed on the server
for this (the libraries page warns when it isn't). In the player: **space** plays/pauses,
**← / →** jump 10 seconds, **F** is full screen, **Esc** closes. At the end of an episode the
next one starts after a 10-second countdown, which you can cancel.

Two kinds of file are handled for you. An old `.avi` with MP3 sound has its sound converted to
AAC, because Apple devices refuse MP3 inside the converted stream. And some files — usually
downloads — have their frames stamped in the wrong order, which makes the picture jerk back and
forth on Apple devices; the server spots those when it scans them and always sends them through
ffmpeg with the order put right, rather than playing the file as it is.

**Watched state is per person.** Everyone who signs in has their own resume points, watched
ticks and *Continue watching* row, and they follow you between the dashboard and the apps. A
film counts as watched once you're past about 92% of it (the credits don't have to finish).

### Downloading a movie or show

Off by default. With **Settings → MOVIE DOWNLOADS** on, the MOVIES tab gains **+ add** and a
**downloads** pane: search for a film or a show's episodes, pick one of the torrents your sites
offer, and the server downloads it and files it into the library, where it turns up under
*Recently added* like anything else. The server comes with no sites — which ones to add, and
what you download, is the household's responsibility. Who may search and download is a setting
(**Who Can Add**: admins only, or everyone who can sign in); managing the sites is always
admins only. It needs a movie (or TV) library on the server's own disks to save into.

**Setting it up (once, on a Linux server).** The searching and downloading are done by two free
programs, Prowlarr and qBittorrent, kept in a compartment of the server whose only way out to the
internet is your VPN. An admin runs `core/downloads/install-downloads.sh` on the server once to
install them (see [MOVIE_DOWNLOADS.md](MOVIE_DOWNLOADS.md)). Then choose the VPN under **VPN
Provider** in Settings:

- **Mullvad** — type only your 16-digit account number. The server makes its own key, registers
  it as one device on your account (it shows on mullvad.net under Devices), and picks a server in
  the **Mullvad Location** you choose — a country such as `se`, or a city such as `se-sto`.
- **Another WireGuard provider** (ProtonVPN, IVPN, Surfshark, Windscribe, AirVPN…) — copy five
  lines from the WireGuard file its website gives you: the private key, address and DNS from
  `[Interface]`, and the public key and endpoint from `[Peer]`.
- **The file installed on the server** — whatever file the installer was given; the only way to
  use an OpenVPN provider such as NordVPN or PIA.

The VPN and both programs are off until someone searches or downloads, start by themselves
(the first search after a while takes a few extra seconds), and switch off again once nothing
has needed them for a few minutes (**Switch Off After**). If the VPN drops, the downloads are cut
off rather than falling back to your home connection.

**Adding something.** Press **+ add**, choose **Movie** or **TV show**, type a title and press
**find**. With a TMDB key you pick the right title from posters first — a movie goes straight
to the search, a show opens its seasons so you can **get the whole season** or **get** one
episode (episodes you already have are marked **in library**, ones not aired yet **not out
yet**). Without a key the sites are simply searched
for exactly what you typed. The list that comes back is best first: releases that really are
that title with people sharing them, your **Preferred Quality** first, with warnings such as a
copy filmed in a cinema; anything less certain is folded away under **show N other results**. A
title starting with "The", "A" or "An" is also searched without it, since some sites only find it
that way. Press **download** on the one you want.

**Already have it?** If the film is already in the library, the app says *You already have …*,
shows the size and quality of the copy you have, and offers **Replace it**, **Keep both** or
**Cancel**. Replace deletes the old copy only once the new one has downloaded and is being filed.
A copy on another computer's share can't be replaced from here, so only Keep both is offered.

**A search that finds nothing.** When the Movies or TV Shows search box finds nothing in the
library (and no other filter is on), the tab says *Not in your library — want to download …?*
straight away. With a TMDB key it lists up to six matching movies and shows; picking one opens
**+ add** already at that title (or opens it in the library, if it's marked *In library*). The
**Search the sites for … as a Movie / TV show** buttons are always there, and are all there is
without a key. The same offer appears in every app's search.

**Watching it arrive.** The **downloads** pane lists what is downloading, with progress, speed
and time left, and what finished recently, with **open**, **retry**, **cancel** and remove. While
anything downloads, a banner across the top of Home says so (*Downloading Dune · 42%*) and opens
the pane. When a download finishes it is moved into the library — `Movies/Dune (2021)/…`, or into
the show's own folder and season — with an English subtitle when there is one, and the library is
rescanned.

**A download that is stuck.** *Looking for people sharing it...* means nobody is sharing that copy
right now — a site's count can be months out of date. After 30 minutes with nothing arriving
(**Give Up On A Stuck Download After** in Settings → Movie Downloads; 0 waits for ever) the server
drops it and tries the next-best copy people are sharing, up to three, saying *Trying another copy
(2 of 3)*. If none of them work it stops and says so; **retry** later. A film, show or album that
is already downloading is never started twice, whether it came from **+ add**, an imported list or
a suggestion.

**The VPN light.** Next to **+ add**, and on the downloads pane, a light says whether downloads
are hiding your home address:

| Light | Means |
|---|---|
| green **VPN · SE** | Connected, and checked: the sites see the VPN's address, not yours. |
| pulsing **VPN connecting** / **VPN checking** | Starting up, or connected and still being checked. Nothing is searched until the check passes. |
| grey **VPN idle** | The normal resting state — off until someone searches or downloads. |
| amber **VPN off** | **Use VPN For Movie Downloads** is switched off in Settings, so searching and downloading use your home connection and the sites see your home address. |
| red **VPN problem** / **VPN not set up** / **VPN out of time** | Something is wrong, and the light says what. |

**test** on the downloads pane connects now and proves the sites see the VPN's address rather
than yours; it can take up to a minute. With Mullvad, a line under the light shows how long the
account is paid for (*Mullvad paid until Oct 27 · 26 days left*). It turns amber when a week or
less is left and red once it has run out, and the server tells you on your alert channels (email,
Telegram, push) once when a week or less is left and again when it runs out. Out of time, downloads simply stop —
nothing goes over your home connection instead — and work again as soon as time is added on
mullvad.net.

**Sites (admins).** **sites** on the downloads pane lists the torrent sites in use, where each can
be switched off or removed, and adds new ones from a catalog. Most public sites add with one press
of **add** — the site's address is filled in for you; one that needs a login says **set up** and
asks for it. Sites behind a Cloudflare "are you human" check (1337x and others) work too: the
server gets past the check by itself. Adding sites is done from the dashboard, iPhone, Mac,
Android or Windows; the Apple TV can search, download and watch the queue, but not manage sites.

## 4d. The MUSIC tab — the household's own music

The household's own music files, on the dashboard and in every app including Apple TV. The server
reads each file's tags and cover art, can look up missing album covers and lyrics online, and
streams every track in a format the device can play (converting it on the fly when it can't). The
tab appears once **Settings → MUSIC → Enabled** is on. Everyone who signs in has their own plays,
loves, ratings, playlists and mixes.

**Adding your music (admins).** Under **Settings → MUSIC**, the **Libraries** block has **Add a
music folder**: give it a name and **choose…** a folder, on the server or shared from another
computer — the same picker as Movies, with **+ New folder**, and the same computer sign-ins
(see [section 4c](#4c-the-movies-tab--your-own-movies-and-tv-shows)). **⚙ libraries** on the tab
takes you there. Each library can be scanned, edited or removed; removing one keeps everyone's
history and playlists in case the folder comes back. Files with no tags still work — the title is
taken from the file name, the album from its folder and the artist from the folder above. Cover
art comes from the file, then a `cover.jpg` / `folder.jpg` in the album folder, then (if allowed)
online; lyrics from a `.lrc` file beside the track, then the file, then (if allowed) online.

**What's on it.** **home**, **artists**, **albums**, **songs**, **genres**, **playlists**,
**folders** and **stats**, a **Search music** box (it matches the start of words in titles, artists
and albums) and **shuffle all**.

- **Home** has **Shuffle all**, **Loved mix** and **Discover mix**, then rows: *Pinned* playlists,
  *Recently played*, *Made for you* (daily mixes built from the genres you play most), *Recently
  added*, *Heavy rotation* (your most played albums this month), *On this day* (what you played on
  this date in an earlier year), *Forgotten favorites* (songs you loved or played a lot but not for
  three months), *Discover in your library* (albums you've never played), *Loved songs* and
  *Decades*.
- **Radio** on an album, artist or genre, or **Start radio** on a song, plays an endless mix of
  similar music from your own library, learning from what you love, rate, play and skip.
- A song's **⋯** menu: **Play next**, **Add to queue**, **Add to playlist…**, **Start radio**,
  **Love**, **Rate…**, **Go to album**, **Go to artist** and **Download file**.
- **Playlists**: **New playlist** or **New smart playlist** (rules on things like genre, year,
  rating, play count, loved, when it was added or last played, or file format, matching all or any,
  with a sort and a limit — it keeps itself up to date).
  A playlist can be **Shared** with the household, and a shared one **Collaborative**, so everyone
  can add, remove and reorder songs. Playlists can be pinned to Home, duplicated and exported as
  M3U.
- **folders** browses the libraries the way they sit on disk, with **Play folder** and **Shuffle**.
- **stats** is your listening by week, month, year or all time — top artists, albums, songs and
  genres, when you listen, your longest streak — and, for a year, *Your <year> Wrapped*.

**Getting an album (+ add).** With [movie downloads](#downloading-a-movie-or-show) switched on and
a music library on the server's own disks, the MUSIC tab has **+ add** too: search for an album (artist and
album, e.g. *fleetwood mac rumours*), pick a release, and it downloads through the same VPN and sites as movies and
lands under *Recently added*. There's no separate setting; it follows **Settings → MOVIE
DOWNLOADS** (including **Who Can Add**). An album you already have — under any edition's name, so
*Rumours (Deluxe Edition)* counts as *Rumours* — asks **Download it again?** first, and imported
lists skip it.

### The player (Music and Podcasts)

Music and podcasts share one player, and it keeps playing while you look at other tabs. The bar at
the bottom has shuffle, previous, play/pause, next and repeat (and, for an episode, back 15 and
forward 30 seconds), **Love**, lyrics or transcript, the queue, **Play on…** and volume. Click the
artwork for **Now Playing**, full screen, with *Up next*, *Lyrics* (synced lyrics scroll along and
a line can be clicked to jump there) and *Info* for a song, or *Up next*, *Chapters*, *Transcript*
and *Info* for an episode, plus:

- **Speed** from 0.5× to 3×, without the voices going squeaky. For podcasts it's remembered per
  show, on every device.
- **sleep** — stop after 5 minutes to 1½ hours, or at the end of the track or episode, fading out
  over the last ten seconds.
- **Player settings**: crossfade, **Sound Check** (evens out the volume between songs, using the
  files' ReplayGain tags), streaming quality, the default podcast speed, and this browser's name.
- Keys: space plays and pauses, ← / → seek, ↑ / ↓ volume, N and P next and previous, L loves, B
  bookmarks an episode, Q opens the queue, Esc closes.

**Picking up where you left off.** Your queue, place and speed follow you between devices: when
you were last playing on another device, a banner says *Playing on Kitchen iPad* (or *Paused on…*)
with **Continue here**.

**Speakers.** Any device can offer itself as a speaker for the household — a kiosk on the wall,
the Apple TV, an app left open — with **Let others play here** in the player settings (the apps
have it in their own Settings). **Play on…** then lists every speaker, with **This browser** first:
pick one to send what you're playing there, and change each one's volume from your phone. A
speaker that also has **Allow announcements** on can be spoken to: type something into **Announce
on a speaker** and press **say**. Two switches in **Settings → MUSIC** use the speakers: **Pause
Speakers When The Alarm Goes Off** (when the home alarm goes off, every speaker is paused and the
ones that allow announcements say so) and **Announce Camera Alerts On Speakers** (a person or
vehicle alert is read out, at most once a minute per camera).

**Wake-up alarms.** **alarms** on either tab: a time, a name, which days (none means just once), a
speaker, what to play — a playlist, an album, an artist, a mix, shuffle all, the Morning Briefing,
or a podcast's newest episode — a volume and how long to fade up over. **Morning Briefing** reads
out the date, the weather, your calendar and reminders for today, then plays the newest episode of
each show you've put in the briefing; it can be played here or on a speaker as well as from an
alarm. If an alarm can't play — its speaker is switched off, say — you get a push saying so.

**In the apps.** The iPhone, iPad, Mac and Android apps can download songs and episodes to listen
offline, and play to the lock screen and system media controls — CarPlay on the iPhone, Android
Auto on Android. Windows and the Apple TV stream only. The Apple TV can be a speaker.

## 4e. The PODCASTS tab — shows the server downloads for you

A podcast app for the whole household, on the dashboard and in every app. The server checks the
feeds, downloads new episodes onto its own disk and keeps them even after a show drops them from
its feed, so the apps play them from your server. The tab appears once **Settings → PODCASTS →
Enabled** is on. Everyone has their own shows, Up Next, progress and bookmarks; your place in an
episode follows you between devices.

**Finding shows.** **discover** searches Apple's podcast directory (the country is a setting),
shows the top charts by genre and a *Recommended for the household* row, and takes an RSS feed
address pasted in. You can look at a show before you **follow** it. **Import OPML** / **Export
OPML** moves your shows to and from another podcast app.

**Listening.** **listen now** has **Play Up Next**, **Fill my drive** and **Morning briefing**,
then *Up next*, *Continue listening*, *New episodes*, *Short on time? Under 20 minutes*,
*Downloaded*, *Your shows* and *Bookmarks*, and how much time speed, trimmed silences and skipped
intros have saved you. **up next** is your queue — drag to reorder; a finished episode drops off by
itself. **Fill my drive** picks unplayed episodes that fit the time you have (10 minutes to two
hours) and adds them to Up Next or plays them. A show's page filters its episodes (all, unplayed,
in progress, downloaded, bookmarked), and its **Your settings** holds your speed, how many seconds
of intro and outro to skip, **Notify me** when a new episode arrives, **Auto-queue** new episodes,
and whether it's **In my Morning Briefing**.

**Household settings (admins).** Per show: **Download new episodes**, how many to keep, **Voice
boost** (evens out the loudness so quiet voices are clearer), **Trim silence** (pauses over a
second are cut to 0.3 seconds when the episode downloads, so it's genuinely shorter) and
**Transcribe new episodes**. Downloads that everyone has finished, and the oldest ones once the
**Storage Limit** is reached, are removed by themselves (the episode stays listed and still plays
from the publisher).

**Transcripts.** Many shows publish their own; with **Write Transcripts** on in Settings (it needs
whisper.cpp on the server, and an hour-long episode can take 10–30 minutes on a small machine),
the server writes the rest, and **transcribe** on an episode asks for one. On an episode's page
the transcript follows playback and a line can be pressed to play from there. The **Search what
was said** box at the top of the tab searches every transcript at once; pressing a result plays
that episode from the line where the words were said.

**Bookmarks and clips.** Press **bookmark** in the player (or B) to mark a moment, with a note;
the surrounding words from the transcript are saved with it. **bookmarks** lists them, and
**Save to a note in the Organizer** turns one into a note. **clip** cuts 5 seconds to 3 minutes
of an episode into a sound file you can download or share.

**stats** and **alarms** are the same as on the MUSIC tab. In the apps: downloads for offline
listening on iPhone, iPad, Mac and Android; the search across every transcript and **Fill my
drive** aren't on the Apple TV, and Windows has no search across every transcript.

## 5. The CAMERAS tab — adding your own cameras

Click **+ add camera** to add an IP camera by its stream URL (`rtsp://` or `http://`), with
optional username/password and a toggle for whether to include audio. Once added, a camera
shows up on the **LIVE** tab for viewing and on the **TRIGGERS** tab for motion detection.

This is completely separate from your Blue Iris setup — Blue Iris keeps working exactly as it
always has, whether or not you add any cameras here.

**Don't know your camera's stream URL?** Two ways to find it without guessing:

- **Test Connection**, on the add-camera form — fill in the field and your optional login, then
  click it. It takes either of the two things the field is labelled for:
  - **The camera's IP address** (`192.168.1.50`) — the search. It checks the camera's own
    discovery protocol (ONVIF, which most IP cameras speak) first, and if that comes back empty,
    tries a list of common stream address patterns, including the Reolink, Tapo, Vivotek, Uniview
    and Axis spellings. If it finds a working stream, it fills in the real URL and a suggested
    name for you — it never overwrites a URL you've already typed a real path into.
  - **The camera's full stream URL** (`rtsp://192.168.1.50:554/h264Preview_01_main`) — just a
    check. There is nothing left to search for once you've named the stream, so it only confirms
    that the URL really carries video. Give it a *complete* URL: a half-finished one is not
    understood, and `rtsp://`, `rtsps://`, `http://` and `https://` are the schemes it accepts.

  If the camera answers but turns your login down, it now says so — "rejected this username and
  password" — instead of reporting that no camera is there. That distinction matters most on a
  camera with ONVIF switched off, which is the case this button exists to rescue. Note that a
  camera account with a **blank** password still needs its username filled in: dialed with no
  username at all, such a camera refuses the connection exactly like a wrong password would.
- **Discover Cameras**, next to Add Camera — scans your network for cameras all at once, the
  same way. It only runs when you click it — nothing scans automatically or on a schedule. You'll
  be asked which network adapter to scan on machines with more than one; cameras it already knows
  about are marked so they don't show up as new. Most cameras name themselves in the broadcast
  they answer with, so the list usually reads "Reolink RLC-823S1" rather than a bare IP address —
  and it does that *before* any login, since that part of the reply isn't protected. Cameras it
  finds that need a login can't be added straight from the scan (there's no way to ask for creds
  for every camera before knowing how many there are) — click **add** and use Test Connection on
  the form to supply them.

**"also check every address" — the checkbox under the adapter list.** The normal scan works by
shouting a question onto the network and listing whoever answers. Two kinds of camera never
answer it: ones with ONVIF switched off in their own settings, and ones on a WiFi access point
that doesn't pass broadcasts through to the wired side. Tick this box and the scan additionally
tries each address on the networks you selected, one at a time, and asks anything with a camera
port open directly.

Use it when you know a camera is there and the normal scan didn't find it. It's off by default
for two reasons: it takes tens of seconds instead of two, and it briefly contacts **every device
on your network**, not just cameras — your router, printers, thermostats and so on all get a
connection attempt. Nothing is sent to them beyond opening and closing a port, but if you're on a
network that isn't yours to scan, that's the difference worth knowing about.

Either way, this only ever touches the networks you picked — a single IP for Test Connection, or
the segments you explicitly selected for Discover Cameras. The plain scan talks only to cameras
that answered; the deep scan talks to every address in those segments.

## 5a. Pan/Tilt/Zoom (PTZ) — moving cameras that support it

Some IP cameras can physically move — pan left/right, tilt up/down, zoom in/out — and this
dashboard can control that, if the camera supports the ONVIF PTZ standard (most cameras with a
motorized head do; ones with no moving parts at all simply don't have this).

**Turning it on:** click **Test Connection** on the camera's add/edit form. If it finds a
working ONVIF PTZ service, the **Pan/Tilt/Zoom (PTZ) Joystick** toggle turns on by itself — you
don't need to do anything else. You can also flip it on by hand for a camera Test Connection
didn't detect PTZ for, but the on-screen controls won't do anything without one; the toggle
doesn't create PTZ support, it only shows controls for support that's already there.

**Using it:** open the camera in the **LIVE** tab and tap it to go full-screen (or, on the web
dashboard, look at the bottom-right corner of its tile directly) — a small joystick appears:
eight directional arrows around a home button, plus separate zoom in/out buttons. Press and hold
a direction to move the camera that way; release to stop. The camera keeps moving the whole time
a button is held down, the same way a physical joystick would, rather than moving a fixed amount
per tap.

**Home (⌂) — and how to set it.** The home button sends the camera back to a fixed view. It looks
for a preset named **"SentinelCore Home"** in the camera's own preset list first, and only falls
back to the camera's built-in home position if there isn't one.

That order exists because plenty of PTZ hardware has no home position at all. Cameras that report
`HomeSupported=false` answer the standard "go home" command with an error every single time, which
is indistinguishable from a dead button — press it, nothing moves, no explanation. Storing home as
an ordinary preset works on anything with preset slots, which is nearly everything.

**To save a home position, point the camera where you want home to be and press and hold the home
button in the iPhone/iPad app.** That gesture is only in the app right now — the web dashboard's
home button can *go* home but cannot set it. If you only use the dashboard and your camera has no
home position of its own, the home button will have nothing to go to until you save one from a
phone once.

Home lives on the camera, not in this app's database, so removing and re-adding the camera here
keeps the same home, and anyone looking at the camera's preset list can see what put it there.

**A PTZ camera sends itself home when you stop driving it.** After **3 minutes** with no PTZ
command, a camera that has been moved returns to its home position by itself. Only cameras that
actually have motion zones configured (section 6) are moved this way — a camera nobody is running
detection on is left exactly where you left it.

This is not tidiness, it is what turns detection back on; see the warning in section 6 about zones
on a moving camera. If you would rather the camera stayed wherever you left it, set
`"PtzHoming": { "Enabled": false }` in `SentinelCore.Web/appsettings.json` — but be aware that a
camera parked away from home then has its zones off until somebody presses Home. `IdleMinutes` in
the same section changes the 3 minutes.

**Recording what you're watching.** The live view in the iPhone/iPad and Windows apps has a record
button. Pressing it does two things, and it helps to know which is which.

It files an ordinary trigger event straight away, with a clip covering roughly 8 seconds either
side of the press. That look-back is the point — you press this *after* seeing something — and it
lands as the same Feed card, the same AI analysis and the same notification path as a motion
trigger, rather than a second kind of recording to go hunting for.

It also **starts recording**, from the press onwards, until you press the button again. That
footage cannot reach backwards the way the clip does, which is why the two exist side by side: the
clip is what you had already seen, the recording is what happens next. It appears under Recordings
alongside scheduled recordings, not in the Feed, and ages out under the same retention.

A recording left running stops itself at **Settings → Scheduled Recording → Record Button Limit**,
10 minutes by default. It also stops if free disk space falls below the floor in the same section,
and it is closed out and kept if the server restarts underneath it. The button reads its state from
the server, so a recording started on a phone shows as running in the Windows app and can be
stopped from either.

Both halves work on any camera you can see live, whether or not it has motion zones. This button is
app-only; there is no equivalent on the web dashboard yet.

**Following a subject automatically (off by default).** The server can drive the camera to keep a
person (or another object class) centred after a zone fires, then send it home. It is off unless
you turn it on, deliberately: a security camera that moves for reasons its owner didn't ask for is
worse than one that doesn't. There is no switch for this in the dashboard — it is
`"PtzTracking": { "Enabled": true }` in `SentinelCore.Web/appsettings.json`, with `Track` taking a
list of class names (`["person"]` by default, `["person", "car", "dog"]` and so on also work).

Note that most PTZ cameras already have tracking of their own, and the camera's version is smoother
because it runs on the sensor with no network in the loop. What the camera's version cannot do is
tell this server where it has pointed, so trigger zones carry on measuring a view that has moved.
Use the server's if you want detection, homing and clips to stay in agreement about where the
camera is looking; use the camera's if you only care about the picture.

PTZ movement is treated the same as adding/editing/deleting a camera — it requires an admin
account when login is turned on, not just a viewer login.

## 5b. Gate/door open check — a safety check independent of motion alerts

Every other alert in this app is reactive: something has to move in front of a camera before
anything gets analyzed. A gate or door left open with nobody around never trips a motion alert,
so nothing would ever notice — this feature closes that gap. On its own schedule, independent of
Blue Iris and trigger zones, it grabs a snapshot from a camera and asks the AI whether whatever
it's watching is open or closed, and only notifies when it actually changes from closed to open
(not on every check, so a gate that's been open for hours doesn't spam you every few minutes).

**Turning it on:** on the **CAMERAS** tab, click **gate check** on the camera watching your gate
or door. Give it a short label describing what's in frame (e.g. "the front gate" or "the garage
door" — be specific if the camera sees more than one thing), and how often to check. Each check
is a real AI analysis, so shorter intervals mean more Ollama/cloud API load — every 10 minutes is
a reasonable default for most gates.

**Also check whether the camera's own view is blocked:** on by default alongside the open/closed
check, using the same snapshot (no extra AI calls). Notifies once if the lens appears covered,
spray-painted, badly out of focus, or physically moved — a normal dark nighttime frame doesn't
count as blocked.

**Reminders:** leave "remind again if still open" blank to only be notified once when it first
opens. Set it to a number of hours to also get a reminder if it's still open after that long —
useful for a gate that tends to get left open and forgotten rather than closed again quickly.

Notifications from this feature go through the same Email/Telegram/MQTT/HomeKit/push channels as
every other alert, and appear in the EVENTS tab like any other event — it's a different way of
noticing something worth telling you about, not a separate notification system.

## 5c. Camera Groups — cross-camera recording & incident correlation

A trigger zone (see the next section) watches one camera in isolation. **Camera Groups** are for
when several cameras cover the same physical path — a gate, then the driveway, then the front
door — and you want a trigger on one of them to pull the others in too, instead of getting three
separate, seemingly-unrelated events.

**Turning it on:** on the **CAMERAS** tab, click **camera groups**, then **+ add group**. Give it
a name, and pick at least two cameras to include — a camera can only belong to **one** group at
a time. Three more settings:

| Setting | What it does |
|---|---|
| Correlation window | How many seconds after one camera in the group fires count as "the same incident" for the others (default 45s — a rough walking-time estimate between typically-spaced cameras). |
| Record companion clips | On by default. When one camera fires, grabs a snapshot from every other camera in the group too, and records a video clip for it if that camera's own trigger zone has clip recording turned on. |
| Also analyze companion cameras with AI | Off by default. Sends every companion camera's snapshot through its own full AI analysis (using that camera's own prompt profile) and its own Feed entry/notification, rather than just a recorded clip. Costs proportionally more AI processing per trigger — leave it off unless you specifically want independent alerts from every camera in the group, not just the one that actually triggered. |

**What happens:** when a camera in a group fires its trigger zone, the other members are pulled
into the same incident — their current snapshot (and clip, if enabled) is captured immediately,
tagged as part of the same event. A camera with no trigger zone of its own, or with its zone
disabled, is simply skipped rather than causing an error. On the **TRIGGERS** tab, events that
share an incident show a **🔗 +N cameras** badge — hover it to see which other cameras were part
of the same incident. The triggering alert's notification also gets an extra line, *"Also
recorded: CameraA, CameraB"*, listing what else was captured alongside it.

**What it does not do:** grouping cameras never changes each camera's own trigger-zone settings
(shape, sensitivity, rate limiting) — it only adds companion recording/analysis on top of
whatever each camera was already going to do on its own.

## 5d. Using a laptop or phone as a camera

Any device with a webcam and a browser — a spare laptop, an old phone, a tablet — can be one of
your cameras. Nothing is installed on it: it opens a page, presses start, and its camera streams
to the server for as long as that page stays open. From there it is an ordinary camera: it
appears on the **LIVE** tab, records clips, fires trigger zones and gets analyzed like the rest.

**If the device has the Sentinel Core app** (iPhone, iPad, Mac, Android, Windows), use the app
instead of the browser — it is the same thing done natively, with no certificate step and with the
device kept awake by the app itself. In the app: **Settings → Cameras → Use This Device as a
Camera** (also the camera-plus button at the top of **Live**). Pick the dashboard camera this
device should be, or let it make a new one named after the device, check the preview, and press
**Start Streaming**. The screen says whether the server is actually receiving video, and lists
what the app is handling for you and what it can't:

- **iPhone / iPad:** the app keeps the screen on (no Auto-Lock change needed) and offers a *Dim
  screen* button so it doesn't light the room. iOS takes the camera away from any app that isn't in
  front, so leave Sentinel Core in front and plugged in; if the app is quit or the phone restarts,
  it resumes streaming on its own the next time it is opened.
- **Android:** the app runs a foreground service, so **the screen can be turned off** and the
  camera keeps going. Plug it in, set battery use to *Unrestricted* (the screen has a button for
  it), and don't swipe the app away from recents. The notification has a *Stop streaming* button.
  If the app is closed or the phone restarts, it resumes streaming the next time it's opened -
  unless the camera (or, with sound on, microphone) permission has been taken away, in which case
  it says so and stays stopped until you allow it and press *Start Streaming* again. A new phone
  restored from a backup of an old one does not pick up the old phone's camera; set it up fresh.
- **Mac:** the app holds the Mac out of idle sleep; the display may go dark and that is fine.
  Keep the lid open and set *Prevent automatic sleeping on power adapter when the display is off*.
  Hiding the app is fine; quitting it stops the stream (and it resumes on the next launch).
- **Windows:** the app holds the PC out of sleep and keeps the display on while streaming. Keep
  the lid open or set *Choose what closing the lid does* to *Do nothing*. Minimize the window,
  don't close it.

Everything below about the browser page — reconnecting, the two-minute "stopped streaming"
message, editing the camera later — applies to the app the same way; the camera it creates is
the same kind of camera.

**If the camera is on the device you're using right now** (the usual case — a laptop with the
dashboard open), it is one form. On the **CAMERAS** tab click **+ add webcam device** (next to
**+ add camera**). The form asks for a name, whether to include the microphone, and shows
**Camera on this device**: a dropdown of every camera this device has (a laptop's built-in one
versus a plugged-in USB one; a phone's front and back) with a live preview of the one selected.
Leave **Stream from this device** on and save. Streaming starts immediately and keeps going while
this dashboard tab stays open — the camera's card says *streaming from this browser* and shows
whether the server is receiving video, and gets a **stop streaming** button. To change which
camera it uses later, **edit** it and pick another.

**If the camera is on a different device** — a spare phone you want to leave in a room — add the
camera the same way (turn **Stream from this device** off), then on that device open the
**publish page** button from the camera's card (or `https://<server>:3443/publish.html`), pick
the camera, and press **start streaming**. That page does nothing but stream, so it is the one to
leave running unattended for days.

**"Can't use this device's camera", or the camera never appears.** Browsers only hand a page the
device's camera over **HTTPS with a certificate the device trusts** — a rule of the browser, not
of this system, and the same one that stops any website using your camera without a padlock.
That means two things have to be true on the device doing the publishing:

- The page has to be the `https://` address on port 3443, not the plain `http://` one on 3320.
  Both the form and the camera's card say so if you're on the wrong one, with a button that
  opens the right address straight onto the Cameras tab.
- The device has to trust the dashboard's certificate. This dashboard signs its own (there is no
  public authority that will issue one for a home LAN address), so the first time a device visits
  the `https://` address it sees a warning. **Clicking past the warning is not enough here**: the
  page loads, but the browser then quietly refuses to share the camera, without ever asking you.
  The fix is to trust the certificate on that device, once — the form and the publish page offer
  it as a download and walk through the steps for a Mac, Windows, Linux, iPhone or Android; they
  are also in the deployment guide, section 14a. Reload the page afterwards and the camera
  appears. (On Linux, Chrome and Firefox keep their own certificate store — import it in the
  browser's settings under Manage certificates → Authorities, not only the system store.)

**Keeping it going for days or weeks.** The stream stops when the tab is closed or the device
sleeps — a browser can hold the screen awake, but it cannot stop the machine itself from
sleeping, so that part is a setting on the device (the form and the camera's card list it):

- **Mac:** System Settings → Battery (or Energy) → Options → *Prevent automatic sleeping on power
  adapter when the display is off* — or run `caffeinate -dis` in Terminal and leave it running.
- **Windows:** Settings → System → Power & battery → Screen and sleep → sleep *Never* when plugged in.
- **Linux:** Settings → Power → Automatic Suspend → off.

Plug the device in and leave the lid open with the tab in front. Everything else is handled:

- **Reloads and restarts** don't lose the stream. If the page reloads (saving settings reloads
  the dashboard; a browser update restarts it) the same tab picks streaming straight back up.
- **Sleep and network blips** are recovered from. If the device does doze off, the page notices
  the gap when it wakes and reconnects at once; a Wi-Fi hiccup or a server restart is retried
  every few seconds until it works.
- **Your login doesn't run out.** A dashboard session lasts 30 days and is extended every time the
  page checks in, which it does every few seconds while streaming.
- **You get told when it stops.** If the server has received no video from a webcam device for
  two minutes, it sends *"Webcam device 'X' has stopped streaming"* by email, Telegram and to
  the phone apps — whichever are set up under Settings — and *"is streaming again"* when it
  recovers. The camera's card on the CAMERAS tab also says when video was last received, so a
  blank tile reads "last video 3 h ago", not "broken camera".

## 6. Motion zones on your own cameras

This is where you set up motion detection on cameras you added in the CAMERAS tab. Click a
camera's trigger-zone icon to open the zone editor, which has two parts:

> **On a PTZ camera, zones only watch while the camera is at home.** A zone is a shape drawn over
> the *picture*, not over the world, so once the camera has been panned somewhere else that same
> rectangle of frame is a different piece of reality — the zone carries on measuring, nothing
> errors, and it is watching the wrong thing until somebody notices. Detection is therefore paused
> whenever a PTZ camera is away from its home position or still settling after arriving, and it
> resumes once it is home and steady. Since the camera also sends itself home after 3 minutes idle
> (section 5a), driving it around costs you a few minutes of detection rather than turning it off
> until you remember. A PTZ camera with zones and no saved home position never resumes, which is
> the one case worth watching for — the log says so once per check, and section 5a covers saving
> one.

**Draw the zone** — click points on the reference frame to outline the area that should be
watched. Three or more points make a shape; anything outside it is ignored, so you can leave
out a road, a neighbor's yard, or a tree that sways in the wind. Use **undo point** / **clear
zone** to redo it.

If you want the whole picture watched and nothing left out, **cover everything** fills the zone
with the entire frame in one click, so you don't have to trace the four corners by hand. It
replaces whatever you had drawn, and you can carry on editing from there. Note that a zone with
no points at all is the opposite of this: it covers nothing and can never fire.

**Size the smallest object** — anything smaller than this is ignored, which filters out birds,
cats, and blowing debris. There are two ways to set it, and they drive the same value:

- **Drag the small dot** on the circle's edge, to roughly match a person or car at that spot.
  Quick, but imprecise.
- **The slider below the picture**, with **−** and **+** buttons either side. Use this when you
  want an exact value, or a small one — at the small end the circle is a couple of pixels across
  and your own cursor or fingertip covers it. When the circle gets too small to see, a dashed
  ring marks where it is.

The readout underneath gives the same size in **detector pixels**. Motion is measured on a
320×180 grid (57,600 pixels), so that number is what the detector actually compares against, and
unlike the circle it means the same thing on every screen. For reference:

| Detector pixels | Roughly |
|---|---|
| 4 | The floor — below a couple of pixels, a blob can't be told apart from sensor noise |
| low tens | Also picks up rain, insects, and camera noise |
| ~160 | A person standing at a gate about 30 feet away |

The slider is logarithmic, so most of its travel covers the small end where the useful sizes
are. The **−**/**+** buttons step one detector pixel at a time below 50, and 5% above that,
since a slider can't be dragged to an exact 6.

> **If you set this on a phone or in the dashboard before 2026-08-11**, the control couldn't go
> below roughly 211–250 detector pixels — about a person at 40 feet — and the real floor varied
> with screen size. Anything smaller or further away was unreachable. If you gave up on a zone
> for a cat on the path or someone at the far end of a driveway, it's worth setting again.

Below that, the settings for this zone:

| Setting | What it does |
|---|---|
| Seconds between triggers | Quiet period after a trigger fires, so one car moving through the zone doesn't fire over and over. |
| Max triggers per minute | Hard ceiling as a safety net — e.g. for a windy day when the zone otherwise wouldn't stop firing. |
| Shadow sensitivity | Filters out shadows (which dim a surface without changing its color) from triggering. Raise it if shadows still cause triggers, lower it if real motion gets missed, 0 turns it off. |
| Save a video clip around each trigger | Turns on continuous background recording for this camera so footage from just before a trigger can be included in the clip. Uses disk space while on — the recording itself isn't tied to whether you have the LIVE tab open. |
| Seconds before / after trigger | How much footage to keep on each side of the trigger moment. The clip only appears once the "after" portion has finished recording. |
| **Send triggers to the AI and alert pipeline** | Off by default. When on, a trigger from this zone is sent through the *same* AI analysis and the *same* alert actions (email, Telegram, webhook) that Blue Iris alerts already use — see below. |
| Alert prompt profile | Which prompt profile (see [section 9](#9-prompt-profiles--what-the-ai-is-told-to-look-for)) analyzes this camera's triggers. Only shown/used when the toggle above is on. |
| **Always use the full AI (skip the fast detector)** | Off by default. Sends every trigger from this camera straight to the full AI instead of letting the fast local detector decide what is worth escalating. Only matters when Fast Local Detection is your primary backend. The detector is trained on a fixed class list with no raccoon, fox, opossum or weasel in it, so at a chicken coop it clears those frames as empty and the model that could name the predator never sees them. Every trigger then costs a full analysis (~2 minutes), so raise "seconds between triggers" to match — see below. |
| **Fast detector looks for** | Everything by default. Which things the fast local detector counts on this camera: person, car, truck, motorcycle, bicycle, bus, and eight animals (dog, cat, bird, horse, cow, sheep, bear, elephant). Anything you untick is ignored as if it wasn't there — it isn't sent on to the full AI and doesn't alert. On a gate or driveway, unticking the animals stops a cat or a bird from costing a two-minute full analysis that could only ever answer "an animal". Only matters when Fast Local Detection is your primary backend, and not at all on a camera that always uses the full AI. |
| **Only keep what the AI would alert on** | Off by default. Judges this camera's triggers by whether the AI would have alerted on the frame instead of by whether anything was in it — see below. |
| Enabled | Master switch for the whole zone. Off means nothing is watched or recorded, but your shape and settings are kept. |
| **Pause triggers overnight** | Off by default. Stops this camera triggering at all between the two hours you set — see below. |
| Trigger from a sensor | Fires this camera when a Device Hub sensor reports — see below. |
| Fire when the sensor reads / Sensor cooldown | Which sensor reading fires the camera, and how long to ignore repeats afterwards. |
| Reading to compare / Value | Only shown for the two threshold options below. Which of the sensor's numbers to watch, and the number to compare it against. |
| Trigger address | The web address that fires this camera from outside — see below. |

**About "send to alert pipeline":** Blue Iris images and your own trigger-zone cameras can
both be active and both alert independently — nothing about turning this on for a camera
stops or changes how Blue Iris alerts work. This is useful for comparing two cameras that
cover overlapping ground (e.g. Blue Iris's gate camera and your own gate-facing camera both
set to the `gate` profile), or for adding AI-backed alerting to a camera Blue Iris doesn't
know about at all — a chicken coop camera on the `chicken-coop-predator` profile, for
instance.

Motion caught by any zone appears on the [EVENTS tab](#3-the-events-tab--everything-the-cameras-caught)
alongside everything else, each with a thumbnail — click it to view the snapshot, or play the
clip if one was recorded (marked with a ▶ clip badge).

### Only showing triggers that turned out to be real

Motion detection is a frame comparison — it can tell that pixels changed, not what changed. On
a windy or rainy night that means branches, rain, moths on the IR illuminator, and headlight
sweep all land on the EVENTS tab looking exactly like a person would.

**AI-confirmed triggers** (SETTINGS → AI-CONFIRMED TRIGGERS, **on by default**) fixes that. A
trigger is held back until the AI has actually looked at the frame, and only appears on the tab
if it found a person, vehicle, package, or animal. The video and snapshot are both still
recorded the moment motion fires, before anything has looked at them.

A few things worth knowing:

- **It only applies to cameras with "Send triggers to the AI and alert pipeline" on.** Nothing
  ever analyzes the frames from the other cameras, so their triggers appear immediately, as
  before. If you turn this on and a camera's triggers are still noisy, that camera's send-to-AI
  toggle is the thing to check.
- **When the AI finds nothing, the video goes and the picture stays.** **Delete video the AI
  found nothing in** (SETTINGS → AI-CONFIRMED TRIGGERS, **on by default**) deletes that
  trigger's clip as soon as the verdict lands. The snapshot is deliberately kept, and so is the
  trigger itself: the **show hidden** button on the EVENTS tab still lists it, marked ⚠ nothing
  found, with the picture of whatever fired — which is how you check the filter isn't hiding
  things it shouldn't. This is where the disk goes, and it's the whole reason for the setting:
  a clip is around 19 MB against a snapshot's few tens of KB, and on a windy night rejected
  motion is most of what fires. Two things it will never do — it won't touch a clip that also
  covers a trigger the AI *confirmed* (one clip spans a stretch of time, so an arrival and a
  branch moving can share it, and that footage is real), and it won't delete anything because
  the analysis was slow, errored, or couldn't be reached. Only the AI looking and finding
  nothing deletes a video, and a clip you asked for yourself with the **record** button is never
  deleted this way at all — it can still be hidden, since that's undoable, but you asked for that
  video and it stays. Turn it off and clips of nothing stay on disk until the timer below
  gets to them. The snapshots are pruned on that timer either way: **Unverified Motion
  Retention Days** (SETTINGS → BRIDGE, **default 3**) deletes rejected triggers along with
  whatever files they still have once they're older than that. That window exists because the
  rejects are the only evidence for whether a zone is tuned right — a threshold firing on a
  spider web looks identical to a perfect one until you can see what it fired *on* — but a
  camera having a bad night still produces hundreds of them. Set it to 0 to keep everything. **A trigger the AI confirmed is never touched by
  this** — and nothing else touches it either. **Retention Days** does not reach it: that prunes
  the AI service's own saved alert images and result files, not the dashboard's trigger clips and
  snapshots, which live somewhere else. A confirmed trigger's clip is kept for good.

  There is one exception, and it is not really an exception to that sentence. "Confirmed" is also
  what a trigger gets when nothing ever judged it — the analysis queue was full, the model was
  unreachable, the verdict timed out. Failing that way round is deliberate: footage of something
  that really moved should not vanish because of an outage. But it used to be *permanent*, which
  meant a camera misfiring into a saturated queue kept every clip it made, at exactly the moment
  it was producing the most worthless video. Those now have their **video** released on this same
  window. Their row and their snapshot stay, because unlike a reject there is no verdict saying
  there was nothing there — the picture might be the only record of something real, and it costs a
  few hundred KB against the clip's ~19 MB.
  That is the safe direction to fail — it's the footage you'd actually want — but it does mean
  the confirmed clips grow forever. On a single busy camera here that has measured **0.3 to 4.4 GB
  a day** — a clip is a steady ~19 MB, so what moves the number is how much really happens in front
  of the camera, not the clip length. Plan against a busy day, around **2 GB**, rather than an
  average. If disk is a concern, the levers are **Clip post-roll seconds** (shorter clips), turning
  **Record clips** off for cameras where the snapshot is enough, or deleting old clips yourself.
  Either way, set **Warn Below Free Space (GB)** under SETTINGS → SELF-MONITORING so you hear about
  it in advance; see [section 16](#16-self-monitoring).
- **Triggers appear with a delay** — as long as the analysis takes, which on a CPU-only box can
  be a minute or more. Until then they're marked "… checking" under **show hidden**.
- **It fails toward showing you things.** If the analysis is slow, errors, or can't be reached,
  the trigger is shown unjudged rather than hidden. Only the AI actually looking and finding
  nothing hides a trigger. "Give up after" sets how long to wait before giving up that way.

### A camera pointed at something that is always there

The two settings above this one — **Always use the full AI** and **Only keep what the AI would
alert on** — exist for the same awkward camera: one aimed at a chicken coop, a bird feeder, a
paddock. Both are **off by default** and both should stay off on almost every camera. A driveway
wants neither.

**The problem.** On a driveway the system is right about two things: the fast local detector is a
good judge of which frames are worth the full AI, and "is a person, vehicle, package or animal in
shot" is a good test of whether a trigger was real. Point the same camera at a coop and both
break:

- The fast detector knows a fixed list of things, and **raccoon, fox, opossum, weasel and coyote
  are not on it**. A predator isn't scored as "probably nothing" — there is no entry for it at
  all, so the frame looks empty and never reaches the AI that could have named it. Measured over
  one night at a coop: of 346 frames the detector screened, 306 were cleared without anything
  capable of recognising a predator ever seeing them.
- The chickens *are* animals, and they *are* always in shot. So they confirm every trigger. The
  EVENTS tab fills with chickens, every clip is kept, and the one raccoon is a single row in the
  pile.

**Always use the full AI** fixes the first: every trigger from that camera goes straight to the
full model. **Only keep what the AI would alert on** fixes the second: a trigger counts as real
only if the AI would have told you about it, so ordinary chicken activity gets no event, no clip
and no alert, while a predator gets all three. The snapshot is kept either way, so **show hidden**
still shows you everything that fired.

**The cost is real, and it is the first one.** Sending every trigger to the full AI means every
trigger costs a full analysis — around two minutes. If the camera fires faster than that, the
queue backs up and triggers start being dropped unanalysed, and a dropped trigger is kept rather
than discarded, so you end up with *more* footage instead of less. **Raise "seconds between
triggers" on that camera to at least the length of an analysis** when you turn this on.

Neither setting does anything unless **Send triggers to the AI and alert pipeline** is on for that
camera — with it off, nothing analyses the frame in the first place.

### Pausing a camera overnight

Some cameras see nothing but their own IR illuminator after dark. If it's lighting up a spider
web, a strand of silk, dust, or condensation close to the lens, that camera can fire a hundred
or more times a night and be right about none of them — and each one still costs a snapshot, a
clip, a database row, and a full AI analysis that can take minutes.

**Pause triggers overnight** (in the zone settings above, **off by default**) stops that camera
triggering at all between two hours you set. Nothing is watched, so nothing is recorded,
analyzed, or alerted on in that window.

Reach for this only when the smallest-object size can't do the job — that's the better tool
whenever it works, because it doesn't blind the camera. It often can't here: the thing making
the noise is inches from the lens, so it covers the same number of detector pixels as a person
at the gate does, and raising the floor far enough to lose the web loses the people too. Time of
day is sometimes the only axis on which the two differ.

Worth knowing before you switch it on:

- **This is a real blind spot, not a filter.** Nothing is held back for later review, because
  nothing is captured. If someone walks up during the paused hours, there will be no snapshot,
  no clip, and no alert. That is the whole point of it, and the reason it ships off.
- **The hours may cross midnight.** A start later than the end reads as a window through the
  night, so 21 → 7 means 21:00 until 07:00 the next morning. They're whole hours on a 24-hour
  clock, on the server's local time.
- **Equal hours are refused.** A window from 9 to 9 is zero hours long, which would look like
  the feature was on and quietly do nothing, so it won't save.
- **It's per camera**, set on that camera's zone screen — not a system-wide quiet period.
- **The journal says when a camera is paused**, roughly every half hour, with how many triggers
  were held back and the time it resumes. A camera that's been told to be quiet would otherwise
  be indistinguishable from one that has died.

This is not the same thing as **Quiet Hours** (SETTINGS), which leaves the cameras watching and
raises the confidence bar an event has to clear before it's allowed to *notify* you. Quiet Hours
changes who gets woken up; this changes whether anything is looked at in the first place. If the
overnight noise is real motion you simply don't want to be told about at 3am, Quiet Hours is the
one you want.

[Spider webs and insects on the lens](#16a-spider-webs-and-insects-on-the-lens) is what usually
points at this setting: it watches for exactly this pattern and tells you which camera is doing
it.

### Triggering a camera from something other than motion

A zone watches the video. These two let something *else* decide the camera should look — and
both work on a camera with no zone drawn at all. Either way the result is identical to a zone
trigger: a snapshot, a row on the EVENTS tab, and the same AI analysis and alerts.

**From a sensor.** Pick any sensor the [Device Hub](#13a-the-device-hub-tab--controlling-lights--other-mqtt-devices)
knows about in **Trigger from a sensor** — a proximity sensor at the gate, a PIR in a shed, a
contact switch on a door. The moment it reports, the camera is captured. Only a *change* fires
it, so a sensor that republishes its state every few seconds still triggers once, and the state
it holds when the server starts up is never treated as a fresh trigger. Requires MQTT and the
Device Hub to be on; only devices saved with kind **sensor** are offered.

**Fire when the sensor reads** decides what counts as worth firing on. **On**, **Off** and **Any
change** watch the sensor's on/off state — the right choice for a contact switch or a PIR.

**Drops below a value** and **Rises above a value** watch a *number* instead, which is what a
distance, temperature or power sensor actually reports. Choosing either one reveals two more
fields: **Reading to compare**, a list of the numbers this sensor has published since the hub last
started (a distance sensor reports one, a climate sensor several — an empty list means it hasn't
reported yet), and **Value**, the number to compare against in whatever units the sensor uses.

These are edge-triggered the same way the on/off options are: the camera fires on the message that
*crosses* the line, not repeatedly while the reading stays past it. A car pulling into range of a
gate sensor triggers once on arrival and not again while it sits there. A reading exactly equal to
your value counts as neither below nor above, which keeps a cheap sensor parked on a round number
from flapping in and out of range forever.

**From a web address.** Turn on **TRIGGER API** under Settings and each camera's zone editor
shows a **Trigger address** — fetching it fires that camera. This is for anything that can open
a URL but can't log in: a doorbell, an NVR's alert action, a home-automation script, a cron
line.

```bash
curl "http://your-server:3320/api/cameras/<camera-id>/trigger?key=<your-key>"
```

Add `&profile=gate` to analyze it with a specific [prompt profile](#9-prompt-profiles--what-the-ai-is-told-to-look-for)
instead of the camera's usual one. You get `429` back while the camera is inside its cooldown.

The key is in the address, which means it ends up in logs and browser history — so it is its
own key, separate from the one Blue Iris uses, and clearing the field in Settings and saving
issues a new one (which stops every device still using the old one). The trigger address is
refused outright on the Internet Exposed port: it is for things on your own network.

## 6a. The AUTOMATIONS tab — custom MQTT & webhook rules

The MQTT and Webhook channels under [Settings](#13-mqtt--home-assistant) each send everything
to one fixed destination — every event to the same topic prefix, or every notifiable alert to
the same URL. The **AUTOMATIONS** tab is for when you want something more specific: *when
camera X sees Y, do Z* — a different MQTT topic per detection, a call to a different API
endpoint depending on which camera fired, or several rules covering different automations at
once. Any number of rules can be active at the same time.

Click **+ add rule** to create one:

| Field | What it does |
|---|---|
| Name | A label for your own reference, e.g. "Gate — package delivered". |
| Cameras | Comma-separated camera names this rule watches. Must match the name exactly as shown on the EVENTS tab (the Blue Iris camera name, or one of your own added cameras). Leave blank to match every camera. |
| Detected categories | Which kinds of detection fire the rule — person at gate, vehicle entering, package delivered, animal, etc. Leave every box unchecked to match any detection, including ones that don't fall into a named category. |
| Minimum confidence | Only fires when the AI's confidence is at least this. |
| Only when a notification is recommended | On by default — skips alerts the AI itself judged not worth telling anyone about. |
| Cooldown minutes | Suppresses repeats of the same camera/category within this window, so one lingering car doesn't fire the rule over and over. |
| Action | Either **Publish a custom MQTT message** or **Call an API endpoint (webhook)**. |

**MQTT action.** Requires the MQTT integration to be turned on under Settings first (rules
reuse that same broker connection). Set a **topic** and a **payload** — both accept the
`{{token}}` placeholders listed at the bottom of the form (camera, summary, confidence,
category, vehicle/person/package/animal details, and more), so a topic like
`home/sentinelcore/{{camera}}/{{category}}` or a JSON payload with `{{summary}}` embedded in it
both work. **Retain** keeps the broker holding the last message for any new subscriber — turn
it on for a status-style topic, leave it off for a one-off event notification.

**Webhook action.** Set a URL, HTTP method, optional headers (one `Name: Value` per line — also
token-aware, so something like `Authorization: Bearer {{camera}}` works if you needed it to),
and a body. The URL and body both accept the same `{{token}}` placeholders as MQTT.

Every rule card has a **test** button that fires it immediately against sample data — useful
for checking a topic/payload or URL/body actually work before waiting for a real detection. The
result (published topic, or the HTTP status the endpoint returned) shows next to the button.

## 6ab. Schedules — doing something at a time, at sunset, or when it gets dark

Automation rules above fire when a camera sees something. **Schedules** fire when the clock — or
the sun — says so, with no camera involved. They share the same "AUTOMATIONS" tab: switch to the
**at a time** view at the top of it. In the iPhone, Mac, and Android apps they live under
**Settings → Manage Schedules**.

Each schedule is two halves: **when** it fires, and **what** it does.

### When

| Timing | What it means |
|---|---|
| At a time of day | A wall-clock time, on the days you choose. It stays that time on both sides of a daylight-saving change — a 07:00 schedule is 07:00 in June and 07:00 in December. |
| Sunset / sunrise / darkness | Fires relative to where the sun actually is here. See below. |
| Every so often | Every N minutes or hours. Without a window, firings line up with the clock — every 15 minutes means :00, :15, :30, :45. With one, they run only between the two times you set, and a start later than the end means a window that crosses midnight (22:00 → 06:00). |
| Once | A single date and time. The schedule switches itself off afterwards, keeping its history. |
| Cron | A standard five-field cron expression (`0 6 * * 1-5` is 6am on weekdays) for anything the others can't express. A leading sixth field adds seconds. |

### Following the sun, and "this darkness every night"

This is the option to use for anything that should track the seasons on its own — a coop door,
outdoor lights, a gate that should be shut after dark. Rather than a clock time you would have to
keep adjusting, you pick **how dark it should be**, and the server works out what time that
happens here, today:

| Level | The sun is | Roughly |
|---|---|---|
| Sun on the horizon | 0° | Sunset itself — still broad daylight to look at. |
| Getting dark | 6° below | Civil twilight. Colours are fading, outdoor lights are coming on. **Chickens have gone in to roost by now**, which makes this the usual choice for shutting a coop. |
| Properly dark | 12° below | Nautical twilight. The horizon is no longer distinct. |
| Fully dark | 18° below | Astronomical twilight — the last of the sun's light is gone. |

You can also enter any angle in between. **Offset** shifts the firing either side of that moment —
20 minutes after "getting dark" gives the birds a few minutes to finish going in.

Because this is worked out from the sun's real position, the clock time moves through the year by
well over an hour by itself. Nothing needs changing in spring or autumn.

**This needs your location.** Set it once under **Settings → LOCATION**: type a town and press
Find, or enter the latitude and longitude yourself. Only the two numbers are saved. This
calculation happens on your own machine, with nothing sent anywhere; the other thing the location
is used for is the [WEATHER tab](#3c-the-weather-tab--forecast-radar-and-warnings), which sends the
coordinates to weather.gov for the forecast while that tab is open. (Pressing Find also goes out:
the place name you typed goes to OpenStreetMap's public lookup service to get the coordinates
back. On a server with no internet access, that button reports it can't reach the service and you
enter the numbers directly.)

At high latitudes some darkness levels genuinely never happen in midsummer — the sun never gets
18° below the horizon in a Scottish June. A schedule set to one of those simply doesn't fire on
those nights, and picks up again when it can.

### What it does

| Action | Notes |
|---|---|
| Switch a device | Anything in your [Device Hub](#13a-the-device-hub-tab--controlling-lights--other-mqtt-devices) — a light on or off, a gate open or closed, a button pressed. The form offers only the actions that device understands, plus brightness for devices that dim. |
| Publish MQTT | A topic and payload of your choosing, exactly like an automation rule's MQTT action. |
| Call an API endpoint | A URL, method, headers, and body — again as per automation rules. |

MQTT and webhook actions accept `{{token}}` placeholders, though a scheduled firing has no camera
or analysis behind it, so the available set is a small one: `{{schedule_name}}`, `{{now}}`,
`{{due_at}}`, `{{run_id}}`, and a couple more listed under the form.

### If the server was off when it was due

Every schedule chooses what should happen to a firing it missed:

- **Skip it** (the default) — records that it was missed and moves on. Right for anything where
  being late is pointless, like flashing a light.
- **Run it once on the way back up** — right for anything where the *state it leaves behind* is
  the point, like arming at night or shutting a door.

Either way there's a limit on how late is too late (an hour by default, under **Settings →
SCHEDULES**), so a machine that was off overnight doesn't shut the coop at breakfast.

### Checking it actually worked

Every schedule shows when it next runs and how the last run went, and every firing is recorded —
successes, failures, skips, and misses alike. Press **history** on a schedule to see the recent
ones with what came of each ("switched Coop Door off", or the error if it didn't). If MQTT is
switched off, or a device has been deleted, the failed run says exactly that rather than the
schedule quietly doing nothing.

**Run now** does the action immediately, ignoring the timing — the way to test a new schedule, and
the way to shut the coop early on a particular evening. It really does switch the device.

## 6ac. Board automations — cards that add and move themselves

Organizer boards can look after themselves. "Put *pick up eggs* in New items every morning at 7",
"when a card is moved into Done, tick it off", "every Monday, clear out the finished cards". You
build these by dragging blocks around; there's no code involved.

Open a board under **ORGANIZER → boards** and press **⚡ automations**. Either press **+ build a
rule**, or start from one of the recipes (Daily to-do, Weekly chore, Done means done, Tidy up
weekly, Due tomorrow, Urgent to the top) and change it to suit.

A rule is made of three parts. Drag a block from the left into the matching part of the rule, or
just click the block to add it. On a phone, tap it.

| Part | What goes there | Examples |
|---|---|---|
| **WHEN** (amber) | One block: what starts the rule | on a schedule · a card is added · a card is moved into a list · a card is marked done · a checklist is finished · a label is added · a card is due (or 15 minutes, an hour, a day… before) |
| **ONLY IF** (cyan, optional) | Checks that must all be true | the title contains… · has / doesn't have a label · is in a list · only on certain days |
| **THEN** (green) | The steps, done in order. Drag them by the ⋮⋮ handle to reorder. | create a card · move the card · add or remove a label · set the due date · mark done · add checklist items · untick the checklist · comment · assign · delete · move every card in a list · clear out a list · **send a notification** · **send an email** |

Fill in the blanks in each block. Under the rule, **In plain words** reads the rule back as a
sentence, so you can check it says what you mean. A scheduled rule shows its next three run times
underneath the WHEN block.

A few details:

- **A schedule has no card of its own.** Steps like "add a label" work on *the card*: the one that
  set the rule off, or the one a "create a card" step above them just made. The editor marks any
  step that would have nothing to act on.
- **Tick "skip if an unfinished card with this title is already there"** on a daily card, so
  yesterday's *pick up eggs* doesn't get a twin when nobody got to it.
- **Words that fill themselves in.** Drag `{date}`, `{weekday}`, `{month}`, `{card}`, `{due}` or
  `{board}` into a card title, comment or message. For example, *Groceries for {weekday}* becomes
  *Groceries for Thursday*, and *{card} is due {due}* becomes *Dentist is due Sep 25 at 10:00 AM*.
- **Schedules use the time zone of the browser you built them in**, and stay at 7:00 through
  daylight-saving changes.

Rules run on the server, not on anyone's phone, so the 7am card appears on every device with all
of them switched off. What a rule does is an ordinary edit, made as the person who last saved the
rule. It syncs like any other change, and it can only touch boards that person can see.

A rule never sets off another rule, or itself. That rules out two rules bouncing a card back and
forth forever. Changes that reach the server more than 12 hours after they were made don't set
rules off either: for example a phone that was offline for a day, or a rebuilt server being
refilled from a device.

If the server was off when a schedule was due, it runs as soon as the server is back, provided
that's within 6 hours. After that the run is skipped and the history says why.

### Notifications and email

**Send a notification** pushes a message to phones: everyone's, or only the people you tick. It
uses the same push setup as camera alerts (**Settings → Push**). Tapping it opens the Organizer
in the app. To reach one person, the server has to know which phones are theirs. Each app tells
it when it's opened while signed in, so a person whose phone hasn't opened the app since this
feature arrived isn't reachable until it has. The rule's history says so when that happens.
With login off everybody is the same person, so a notification can only go to everyone.

**Send an email** goes to people you tick and to any other addresses you type, up to 20 in all.
Each person gets their own copy, so nobody sees who else it went to. It uses the mail server
under **Settings → Email** (the camera-alert email switch doesn't need to be on). Each person's
address is on their account: admins set it under **Accounts**, and anyone can set their own
under **My account**. People with no address show as "(no email)" and can't be ticked. Every
email ends with a line saying which rule sent it and how to turn it off.

If push or email isn't set up, the block says so in the editor, and runs record why nothing
was sent. The rule's other steps still happen. A rule can send at most 20 notifications and
emails an hour, so a rule that fires on every new card can't flood anyone when fifty cards are
pasted in at once.

**When a card is due** fires once for each card: at its due time, or the chosen time before it.
A card with a date but no time counts as due at 9:00 AM that day. Finished cards are left alone,
and moving a card's due date lets it fire again for the new date. Pair it with a notification
for "remind me an hour before", or with *move the card* to pull due cards to the top.

Each rule has an on/off switch, **run now** (scheduled rules only; it really does make the card),
and **history**, which shows the last 30 runs and what each one did ("Made "pick up eggs" in "New
items"", or why it couldn't). Rules are included in the server backup under **Settings**.

## 6b. Multi-frame analysis — reducing false positives from a single frame

A single still image is sometimes ambiguous — a shadow, a headlight sweep, a reflection, or an
insect near the lens can look enough like a person or animal to fool a one-frame analysis. This
feature asks the AI to look at a couple of frames from the same trigger, a fraction of a second
apart, and reason about whether whatever it's looking at behaves like a real, physically
consistent subject rather than a one-frame artifact.

**Turning it on:** in **Settings → Advanced**, open **Multi-Frame Analysis** and enable it. Two
settings: how many extra frames to capture beyond the first (1 or 2), and how many milliseconds
apart to space them (150–1000ms, default 350ms).

**What happens:** all frames from that trigger — the original plus the extras — are sent to the
AI together in one combined analysis, in chronological order, with an instruction to only report
a person/vehicle/animal if it appears consistently across the frames rather than in just one of
them. This is one AI call per alert, not one call per frame, so it doesn't multiply notification
latency the way running several separate analyses would — but it does still cost somewhat more
processing time per alert than a single frame, since there's more image data to look at. Leave it
off if single-frame analysis is already comfortably fast and accurate for your cameras.

**What it applies to:** only your own added cameras' trigger zones that have **Send triggers to
the AI and alert pipeline** turned on (see [section 6](#6-motion-zones-on-your-own-cameras)).
Blue Iris alerts always arrive as a single image and are unaffected either way. Camera Groups'
optional companion-camera analysis (previous section) also always uses a single frame regardless
of this setting, to keep its own added cost predictable.

## 6c. One arrival, not four alerts — repeat triggers from one camera

*Added 2026-08-11. On by default — if you were running an earlier version, the behaviour below is
new, and it is the reason a burst of triggers now produces one clip and one message instead of
several.*

Somebody arriving doesn't fire a zone once. A vehicle stops outside the gate, pulls in, a door
opens, someone walks up: that's one arrival and four triggers over half a minute. Treated as four
separate events it produced four near-identical clips, four cards in EVENTS that each read like a
separate visit, four analyses queued one behind the other, and four notifications.

**Nothing here deletes footage.** Every trigger and every second of video is still recorded and
still visible. These three behaviours only change what gets its own clip file, what is worth
spending an analysis on, and what is worth interrupting you for.

**One clip for the whole arrival.** A trigger that lands while a clip from the same camera is
still recording extends that clip instead of starting a second one, and every trigger in the
window points at the same file — so opening any of those cards plays the whole arrival rather
than one slice of it. There's a 90-second ceiling: past that the next trigger opens a fresh clip,
so a camera pointed at something that moves all day can't produce one endless file.

**Stale frames in the queue are skipped.** Analyses run one at a time and each one takes as long
as it takes — minutes, on a modest local machine. So when a camera sends a new frame while an
earlier frame from that *same* camera is still sitting in the queue unanalysed, the older one is
stood down and the newer one is analysed instead. The frame being dropped is seconds older than
the one replacing it, its video is kept either way, and the frame you actually care about — the
later one, usually the one with a person in it — stops waiting behind its own near-duplicates.

An analysis already **underway** is never interrupted. A stood-down alert appears in EVENTS as
`superseded`: it has no description, because nothing described it, and it records which alert
replaced it. Its trigger still gets a verdict, inherited from whatever the replacing analysis
concluded, so it doesn't sit unjudged in the "only real triggers" view.

**Re-notifying only on a change.** Within a short window, one camera notifies again only if what
is actually in frame has changed — a person appearing beside the truck is worth telling you
about, the truck having moved twenty feet is not.

**Settings → Advanced → Repeat Alerts From One Camera** holds the two switches:

| Setting | Default | What it does |
|---|---|---|
| Skip Stale Frames In The Queue | on | The queue behaviour above. Off means every frame is analysed, however far behind the queue has fallen. |
| Only Re-Notify On A Change Within (s) | 90 | The window for the change test. **0 turns it off**, restoring the old behaviour of considering a notification after every analysis and leaving suppression entirely to the per-channel duplicate cooldowns in [section 15](#15-why-didnt-i-get-an-alert-rate-limiting--suppression-explained). |

Clip merging is not a setting — it follows the pre-roll and post-roll you already set per zone in
[section 6](#6-motion-zones-on-your-own-cameras).

## 6d. The FILES tab — the family file library, its backup drives, and the nightly duplicate check

The FILES tab is a shared file library for the household — the photos off everyone's phones, the
scans of the passports and the lease, the tax returns, the kids' school work — kept on this server
and reachable from the dashboard and every app. Everyone who can sign in can add files and get
them back; the backups and the housekeeping are the admin's.

**Putting files in and getting them out.** Drop files anywhere on the tab, or press **add files**;
in the apps, the Files tab has a photo picker and a file picker. Files go into whichever folder
you're looking at, and you can make folders, rename, move and search by name. **get** saves a copy
to the computer you're on; clicking a picture opens it. Nothing you add is ever overwritten: if a
file with the same name and *different* contents is already there, the new one is saved as
`name (2).ext`, and if it's the same file, the upload is simply acknowledged. Deleting a file or a
folder moves it to the **trash**, where it waits (30 days by default) and can be put back with one
press. Nothing is deleted for good until then, unless an admin empties the trash.

**Backup drives.** Under **backup drives**, an admin adds where the library should be copied to,
and as many places as you like:

- **A folder on the server** — a USB disk plugged into it, a mounted network share
  (`/mnt/nas/family`), or on Windows a `\\server\share` path. The folder is created if it isn't
  there, and anything else already in it is never touched.
- **Another computer (SFTP)** — a NAS, a Mac with Remote Login on, a Linux box: address, port,
  username, password and a folder. Press **test** first; it shows the computer's host-key
  fingerprint, and saving that fingerprint means nothing is ever sent if a different machine
  starts answering at that address.

Every night the whole library is copied to every enabled drive, and **back up now** does it on
demand for one drive or all of them. A drive holds a plain copy of the folders — open it in any
file manager, with or without this software — plus one small manifest file that records what was
written. That manifest is what makes deletion safe: a file that has left the library (deleted, or
retired as a duplicate) is removed from the drive on the next backup, but only ever a file this
feature wrote there. Each drive shows when it was last backed up to, how much is on it, how much
space it has left, and what went wrong if something did. A night that doesn't fully complete is
retried hourly a few times and reported on your alert channels once.

**What a backup will never do.** A drive only ever loses a file that this library put there and that has since left the library — and even then the nightly pass is careful: if the library folder isn't there (a disk that didn't mount, a share that was renamed), nothing is backed up or removed and you get an alert; if part of the library can't be read that night, nothing is removed; if far more than usual has left the library at once (more than a quarter of the drive, at least 10 files), the removal is held back with a "held" result until you press **back up now** for that drive. A file already on the drive that the library didn't put there is never overwritten — an identical one is simply counted as backed up, a different one is reported. Pointing the library at a new location starts a fresh backup on each drive and leaves the old library's files there untouched, ready for **bring files back**. A backup drive can't be inside the library folder, or the library inside a drive.

**Bringing files back.** If the server is lost, restore your backup file onto a new one (that
brings the drives' settings back), plug the drive in or point at the NAS again, and press **bring
files back**: anything on the drive that the library doesn't have is copied in. Nothing already in
the library is touched; a file that exists in both at a different size comes back as
`name (from drive).ext` so you can compare. It's also the way to merge in a drive that has been
away for a while.

**Duplicates.** The same photo tends to arrive three times — from the phone, from the shared
album, from the export — under three names. The nightly pass compares files by their *contents*,
not their names, and when it finds identical files it keeps the oldest copy and moves the others
to the trash (turn **Remove Duplicates** off in Settings to have it only list them). **check now**
runs the comparison without moving anything; **check and remove** does the full thing straight
away. The report on the drives screen shows what was kept and what was retired, and retired copies
sit in the trash like any other deletion, so an unwanted removal is one press from undone.

**Keeping the library on another computer.** The library doesn't have to be on the server: it can
live in a folder shared from another computer on your network — a Linux box running Samba, a
Windows PC, or a NAS. On the drives screen, **library location → change** → *A shared folder on
another computer*, type its address (`smb://192.168.1.20/Family/Files`, or `\\DESKTOP-PC\Family`),
the username and password for that computer, and press **test**: the server signs in and writes
(then removes) a small test file to prove it may change files there. **use this location** switches
over. Nothing is mounted on the server; it talks to the other computer itself, so it works the
same whether the server runs Linux or Windows. On Windows, share the folder and give the account
*Change* permission; on Linux, add a Samba share with `writable = yes` and run `smbpasswd -a` for
the user. The sign-in is saved for that computer and shared with any Movies libraries on it. The
trash and the duplicate index stay on the server, and if the other computer is off, the FILES tab
says so instead of listing — nothing is lost, it just waits. Switching location never moves files:
copy them across yourself, or use **bring files back** from a backup drive.

**Settings → Family Files** holds the switches: on/off (turning it off hides the tab and stops the
nightly pass but deletes nothing), the **library folder** (a full path on a big disk, or
`smb://computer/Share/folder` for another computer — set it before adding much, it isn't moved for
you later), the largest file anyone can add, the nightly time,
remove-duplicates, and how long the trash keeps things. The library is deliberately *not* part of
the backup file in [section 7](#7-the-settings-tab): it can be far bigger than everything else put
together, and the drives are its backup.

## 6e. The ORGANIZER tab — notes, calendar, reminders and boards

The household's notes, calendar, reminders and Trello-style boards, on the dashboard and in every
app. Everything is kept on the server, and each device also keeps its own copy, so the Organizer
works with no signal and catches up when it's back. The label in the tab's corner says where it
stands: *synced*, *syncing…*, or *offline - N changes waiting*. In the apps, **Keep offline**
(Off / Light / Everything) sets how much a device keeps. Turning **Settings → ORGANIZER →
Enabled** off hides it everywhere but deletes nothing.

**Spaces.** Everything belongs to a space. **Family** is everyone with an account; **Personal**
is just you; and **groups** are only the people you choose — press **groups** → **+ new group**,
give it a name and a colour, tick the people, **create**. Anyone in a group can change who's in
it, and **delete group** deletes everything in it for everyone. With login off there is only
Family. The chips along the top (**everything**, then one per space) filter every view, and
something new goes into the space you're looking at (Personal when you're on *everything*).

**Notes.** **+ note** or **+ checklist**, and a **search notes** box that matches titles and text.
Notes are plain Markdown — headings, lists, quotes, **bold** and *italic*, links. A checklist is
just lines starting `- [ ]`: type one and Enter continues the list, or press **☑ checklist** to
turn every line into one. In the tick-off view, **+ add an item** adds to it and **clear checked**
tidies it up, and the note list shows how many are done. **pin** keeps a note at the top.
Pictures and files can be added, dropped or pasted in (up to **Largest Attachment (MB)**, 50 by
default). If two people rewrite the same note at once, the newer one wins and the other is kept as
*(conflicted copy)*, so nothing is lost.

**Calendar.** A month at a time, with the chosen day's events listed underneath. **+ event** (or
double-click a day): all day or a time, repeats (every day, week, month or year, until a date), an
alert from *at the time* to a day before, location, notes and files. Changing one date of a
repeating event asks whether you mean only this one or all of them. Reminders with a due date show
on the calendar too. **holidays** adds read-only holiday calendars — US federal holidays, US
observances, Christian, Orthodox Christian, Jewish, Islamic, Hindu festivals, and Lunar New Year
and Chinese festivals; none are on until you tick them, and the choice follows your login to the
apps. **subscribe** gives a private link that Apple, Google or Outlook calendar can subscribe to,
so your Organizer events (and the holidays you chose) show there as well; **reset link** stops the
old link working. It's one way — calendars from elsewhere can't be brought in. For a calendar
service on the internet to reach the link, the server must be reachable from outside (Internet
Exposed Mode).

**Reminders.** Type one in the box at the top and press Enter, with a date and time if you like.
They're sorted into *Overdue*, *Today*, *Upcoming* and *No date*. Open one for repeats, priority
(! to !!!), **flagged**, an alert, notes, steps and files. Ticking off a repeating reminder moves
it to its next date, counted from the date it was due rather than from today. The apps alert you
when a reminder or event is due, from their own copy, so the alert comes even with the phone
offline; the dashboard itself doesn't. The **mic** button (dashboard over HTTPS in Chrome, Edge or
Safari, and the iPhone, Mac and Android apps) lets you say it — "walk the dog tomorrow at 1" —
and fills in the title, date and time for you to check before pressing Enter. It's worked out on
the device by fixed rules, not by an AI, and nothing is sent anywhere.

**Apple Reminders inbox (iPhone and Mac).** Under the app's Settings → **Apple Reminders**, turn
on **Bring In Apple Reminders** and pick a list (or **Create a "Sentinel Core" List**) and which
space they go into. Anything that lands in that Apple Reminders list — including "Hey Siri, remind
me…" if you make it your default list in Apple's Reminders — is moved into the Organizer and
removed from Apple's. Reminders that alert by location stay in Apple Reminders. It's set per
device.

**Boards.** **+ board** starts one with *To do*, *Doing* and *Done* columns; add, rename, reorder
and delete columns, and **+ add a card** to each. Drag cards between columns, or onto another
board's tab to move them there. A card has a due date, labels, people (with login on), a Markdown
description, a checklist, links, files (the first picture becomes its cover) and **comments** —
only the person who wrote a comment can edit it. **⚡ automations** makes a board look after
itself; see [section 6ac](#6ac-board-automations--cards-that-add-and-move-themselves).

**A new server.** When an app (or a browser) that already holds Organizer data connects to a
server that doesn't have it — a replacement server, say — it asks what to do: **upload** this
device's copy (anything already on the server is kept, and the newer edit wins), **use the
server's copy** (this device's copy is thrown away), or **Not now**, which keeps this device's
copy and pauses syncing with that server without asking again. To answer later: on the dashboard,
click the *sync paused - decide…* label; on iPhone and Mac, Settings → **Organizer on This Device**
→ **Decide About This Server…** (or *Sync Paused - Decide…* in the Organizer, as on Apple TV); on
Android, Settings → **Organizer on this phone** → **Decide about this server**; on Windows, the
**Decide** button on the banner in the Organizer.

**Elsewhere.** The Apple TV shows the Organizer and lets you tick off reminders and cards; making
and editing things is done on the other apps. Voice, Siri and the Quick Add widget are in
[section 2a](#2a-the-ios-android-and-apple-tv-apps). The whole Organizer, attachments included, is
in the server backup.

## 7. The SETTINGS tab

Every section below saves independently and applies live — no restart needed, except where
noted. Click a section header to expand it; each one opens with a short paragraph explaining
what it's for and whether you're likely to need it. Hovering a field label gives a one-line
explanation of that specific setting (on a desktop — hover tips don't exist on a touchscreen,
which is why the section paragraphs are there).

**Grouped headings.** The sections sit under seven headings, in this order: **Alerts &
Delivery**, **AI & Detection**, **Cameras, Triggers & Recording**, **Automation & Smart Home**,
**Health & Monitoring**, **Access & Network**, and **Maintenance**. A heading is a label, not a
second thing to click — every section still expands and saves on its own, exactly as before. The
iPhone, Mac, and Android apps use the same grouping, so a setting is filed in the same place
whichever one you have open. A heading with nothing visible beneath it hides itself.

**Searching.** The box at the top of the tab filters sections as you type, matching section
titles, field labels, *and* the hover tips — the tips are where a setting is described in the
words you'd actually search for, so "cooldown" or "how often" finds things the titles alone
don't. A search reaches advanced sections even while the page is in basic mode: searching "mqtt"
without having switched to advanced still finds it.

**Basic and advanced.** There's a switch at the top right of this tab. **Basic** — the default —
shows only the settings most people actually change: Alert Intake & History, Email, Daily
Summary, Telegram Alerts, Discord Alerts, Push Notifications, Server Outage Alerts, Internet Outage
Alerts, Weather Alerts, Quiet Hours, Schedules, Location, Alarm, Organizer, Movies & TV, Movie
Downloads, Music, Podcasts, Trigger API, AI-Confirmed Triggers, Spider Web & Insect Advisor, Login
Alerts, Bug Reports, System Health, Apple HomeKit, Nightly Auto Export, Family Files, Backup, Login
and License. **Advanced** adds everything else: the AI tuning knobs, image processing,
self-monitoring thresholds, webhooks, MQTT, known vehicles, known faces, multi-frame analysis,
and prompt profiles.

Nothing is ever lost or reset by switching — advanced settings keep working exactly as
configured while hidden, and the choice is remembered on that device only, so a phone can stay
simple while a desktop shows everything. A search overrides the switch either way.

**Kiosk mode.** Beside the basic/advanced switch is a **kiosk** switch, for a touch screen on
the wall (a Raspberry Pi running Chromium, say). Some of those browsers tell the page they have a
mouse, so every tap pops up a hover hint and anything that normally only appears when you hover
— the zoom and PTZ controls on a live tile, the arrows on a Movies row — needs a second tap.
Kiosk mode turns the hints off, shows those controls all the time, and makes buttons, tabs and
the PTZ pad bigger to tap. It's remembered on that device only. Instead of the switch you can
add `?kiosk=1` to the kiosk's start address (`http://192.168.1.50:3320/?kiosk=1`), which turns it
on and remembers it; `?kiosk=0` turns it off again.

**Send a test.** Email and Telegram each have a button that sends one message right now, so you
can find out whether an SMTP app password or a bot token is right without waiting for something
to walk past a camera — a channel that silently fails looks exactly like a quiet night. Three
things about it are deliberate:

- It **tests what's saved**, not what's currently typed in the boxes, so save the section first.
- It **ignores every gate** a real alert goes through — the confidence bar, quiet hours, the
  duplicate cooldown, and whether the channel is switched on at all. A test that quietly declined
  to send would answer the opposite of what pressing the button looked like.
- Because of that last one, it **works while the channel is off**, which is the main reason to use
  it — checking a password before switching Email on. When that happens the reply says so, so a
  successful test can't be mistaken for alerts now flowing.

If it fails, the message you get is the mail server's or Telegram's own words ("No such host is
known", "chat not found") rather than a paraphrase, because those are the ones worth searching
for. The same button appears in the iPhone, Mac, and Android apps.

The full list below covers both modes:

- **Alert Intake & History** — the API key Blue Iris authenticates with, the max accepted image
  size, how long events/images are kept before automatic cleanup, whether images are saved at
  all, and which image content-types are accepted. (This section was called **Bridge** in
  earlier versions, which described how it was built rather than what it does.)
- **Ollama** — which local vision model analyzes snapshots, how long it's kept loaded in
  memory between alerts, and inference tuning (temperature, top-K/top-P, output token limit,
  retries). The **Model** box is a dropdown of recommended vision models, fastest first
  (`gemma4:e2b-it-qat` is the default and the quickest), plus any other models already on the
  machine running Ollama. Picking one that isn't downloaded yet is all it takes: save, and it
  downloads in the background while alerts keep using the current model, then switches over by
  itself when it's done — reopen the list to see how far along it is. Pick "type a name
  instead" to name any other Ollama model (it downloads the same way), and if Ollama can't be
  reached the box stays an ordinary one you can type into.
- **Cloud Vision** and **Vision Routing** — an offsite AI model that can analyze alerts instead
  of, or as an automatic backup for, the local Ollama model. Anthropic, Google, and OpenAI or
  anything else speaking its format, with a **test cloud vision** button to prove the account
  works before you rely on it. Its own section below. See
  [section 8](#8-vision-analysis-backend--local-cloud-or-both).
- **Fast Local Detection** — a small object detector that runs on the snapshot first and answers
  "is there a person, vehicle, or animal here at all?" in a fraction of a second, so the much
  slower vision model is only asked about frames that have something in them. Its score
  threshold decides what counts as a detection and what gets escalated. See
  [section 8](#8-vision-analysis-backend--local-cloud-or-both).
- **Image Processing** — whether/how snapshots are resized before the AI sees them (usually
  faster with no real accuracy loss), and JPEG quality.
- **Email** — SMTP server details, sender/recipient addresses, a duplicate-cooldown so one
  visitor doesn't fill your inbox, a minimum-confidence gate, and whether to attach the image.
- **Daily Summary** — a twice-daily digest email of everything that happened (separate from
  individual alerts), with configurable send hours and a cap on attached images.
- **Telegram Alerts** — push alerts to your phone via a Telegram bot: token, chat ID,
  confidence gate, duplicate cooldown, and whether to attach the image.
- **Telegram Chat** — lets you text the bot questions about recent activity, or tell it to add a
  reminder, calendar event or note or switch a light; how many days back it looks, how many
  events it considers, which Ollama model answers (the same dropdown of installed models as the
  Ollama section above), and **Organizer Account** - whose reminders, calendar and notes the
  bot's requests go into (empty = Family).
- **Discord Alerts** — posts alert cards and optional snapshots to a Discord channel using one
  incoming webhook URL; no bot application is required.
- **Blue Iris Media** — lets the `/photo` bot command pull a live image straight from Blue
  Iris on demand. (Called **Blue Iris Snapshot** in earlier versions.)
- **Push Notifications** — native push alerts to the iPhone, Android, and Apple TV apps, with
  their own confidence gate. See [PUSH_NOTIFICATIONS.md](PUSH_NOTIFICATIONS.md).
- **Weather Alerts** — **off by default.** When on, the server asks the US National Weather
  Service every few minutes (five by default) for watches, warnings and advisories covering the
  location set under LOCATION, and sends each new one to you the same way it sends a server-outage
  notice: by email, Telegram, and push to the apps, whichever of those you have set up. Tick the
  kinds you care about — tornado, severe thunderstorm, flood, winter weather, wind, heat and cold,
  tropical, fire weather, and everything else — and choose how serious it has to be: **warnings
  only** (it's happening or about to), **watches and warnings** (the default; conditions are right
  for it), or **everything** including advisories and statements. Each alert is sent once. The
  NWS reissues a warning every quarter hour or so while it tracks a storm; those follow-ups are
  skipped unless you tick **Include Follow-Ups**. At most five are sent per check, worst first,
  so switching it on during a bad night doesn't fire off twenty at once. **Send test alert**
  delivers a clearly-marked sample tornado warning so you can see where a real one lands. Needs
  a location inside the United States, and sends its coordinates to weather.gov on every check.
  Quiet Hours don't apply — a tornado warning at 3am is exactly the one you want.
- **Self-Monitoring** — watches the bridge's own health; see [section 16](#16-self-monitoring).
- **Spider Web & Insect Advisor** — spots the overnight flood of triggers caused by a web or an
  insect drifting across the lens, and tells you which camera needs wiping rather than letting
  you tune thresholds against it. See [section 16a](#16a-spider-webs-and-insects-on-the-lens).
- **Logging** — how much detail the server writes to its own log, and per-component overrides.
- **Server Outage Alerts** — emails you (at the same address as your alerts) when the server starts up
  after having been off for a while, so a power cut doesn't go unnoticed until you next open the
  Feed. The email says how long it was down and whether it was shut down deliberately or lost
  power. Two settings: a minimum downtime, so ordinary restarts and updates stay silent, and how
  often the server records that it's alive. Note the limit: this can only tell you the server
  *came back*. If the machine stays off, nothing is running to send the email — for that you'd
  need something outside the house watching.
- **Internet Outage Alerts** — **off by default.** The same idea as Server Outage Alerts, but for the
  line rather than the machine: every minute the server checks that it can still reach the
  internet, and once the connection comes back it emails you *and* messages your Telegram chat
  saying how long you were offline. Sentinel Core itself keeps running and recording throughout —
  what stops is anything that has to leave the building, so alerts raised during an outage were
  never delivered and are not re-sent afterwards. Check the Feed for what you missed. Settings:
  how often to check, how many failed checks in a row count as a real outage (so a brief blip is
  ignored), a minimum outage length worth telling you about, how long to wait for each address,
  and which addresses to test against — leave that last one empty to use the built-in list. It
  only ever counts as an outage if *every* address fails, so one website being down doesn't look
  like your internet being down. Same limit as above, for the same reason: it can only tell you
  the connection *came back*. Leave this off if the machine is deliberately kept off the
  internet, or it will report your working setup as broken.
- **Bug Reports** — emails the developer when something breaks internally. See
  [section 17](#17-bug-reports).
- **Trigger API** — **off by default.** Lets anything on your network fire a camera by fetching
  a web address, for hardware that can open a URL but can't log in. Turning it on generates the
  key; each camera's own address is on its trigger zone screen. See
  [section 6](#triggering-a-camera-from-something-other-than-motion).
- **Quiet Hours** — during a window you set (e.g. overnight), raises how confident the AI must
  be before Email or Telegram will still ping you. It never fully mutes either channel — a
  confident detection still alerts you at 3am — and it has no effect on the Feed, the daily
  digest, or self-monitoring, which all keep working exactly as normal. See
  [section 15](#15-why-didnt-i-get-an-alert-rate-limiting--suppression-explained) for how this
  fits with the other rate-limiting layers.
- **Location** — the latitude/longitude used to work out sunrise and sunset, so schedules and
  anything else that runs "at dusk" know when that is here, and for the WEATHER tab's forecast.
  See [section 6ab](#6ab-schedules--doing-something-at-a-time-at-sunset-or-when-it-gets-dark)
  and [section 3c](#3c-the-weather-tab--forecast-radar-and-warnings).
- **Schedules** — run something at a time of day, at sunset, or when it gets dark. Its own
  section below. See
  [section 6ab](#6ab-schedules--doing-something-at-a-time-at-sunset-or-when-it-gets-dark).
- **Known Vehicles** — the list a transcribed license plate is checked against. Its own
  section below. See [section 10](#10-license-plate-recognition--known-vehicles).
- **Known Faces** — enroll people so the system can note when it recognizes them. Its own
  section below. See [section 10a](#10a-known-faces--local-face-recognition).
- **Package Theft Watch** — notices a delivery that was there and then wasn't. Its own section
  below. See [section 10b](#10b-package-theft-watch--noticing-a-delivery-that-disappears).
- **Semantic Search** — encodes each analyzed snapshot so the Events search box can match on what
  the picture shows rather than only on the words the AI wrote. See
  [section 3b](#3b-semantic-search--finding-events-by-what-the-picture-shows).
- **Multi-Frame Analysis** — has the AI look at a couple of frames per trigger instead of one, to
  cut down on shadow/reflection false positives. See
  [section 6b](#6b-multi-frame-analysis--reducing-false-positives-from-a-single-frame).
- **Trigger Rewind** — off by default. Motion is spotted on a deliberately tiny copy of the video
  (full-resolution frames twice a second would cost more CPU than everything else put together), so
  the *moment* is known but the *picture* isn't — and a fresh photo then has to be taken, which can
  only mean "now". On a busy machine that's seconds too late to still show anything: a car drives
  past and the saved image is of an empty road. With this on, the full-resolution frame for that
  exact moment is fetched out of the recent video instead, and it's both what you see and what the
  AI is given. The frame is looked up by its timestamp, so there's nothing to tune and it behaves
  the same on fast hardware and slow. If the frame can't be fetched for any reason the old live
  snapshot is used, so a trigger is never lost. It needs a few seconds of recent video on disk,
  which is the same rolling buffer clip recording already keeps — **Keep Footage For Every Camera**
  extends that to cameras not recording clips. The buffer is copied rather than re-encoded so it
  costs almost no CPU, but it is a continuous write at the camera's full bitrate, worth weighing on
  a small or heavily-worn SSD.
- **Scheduled Recording** — governs the recordings made by the timed windows set on each camera's
  trigger screen ("record the driveway 8–8:30pm every Tuesday"). These are by a wide margin the
  largest files this app writes — full-bitrate main-stream video, where an hour costs roughly what
  a month of trigger clips does — so its retention settings are the ones to watch on a small disk.
- **AI-Confirmed Triggers** — **on by default.** Keeps the Triggers tab to things that turned out
  to be real: motion alone can't tell a person from a branch in the wind or a moth on the lens, so
  a trigger is held back until the AI has looked at the frame and only appears if it found a
  person, vehicle, package, or animal. See [section 6](#6-motion-zones-on-your-own-cameras).
- **Repeat Alerts From One Camera** — collapses one arrival that fires the same zone several times
  into a single alert. See
  [section 6c](#6c-one-arrival-not-four-alerts--repeat-triggers-from-one-camera).
- **System Health** — a read-only view of CPU, memory, disk, queue depth, and vision-backend
  reachability. See [section 7a](#7a-system-health--how-hard-the-server-is-working).
- **MQTT / Home Assistant** — publishes events over MQTT with Home Assistant auto-discovery,
  optionally using this app as its own broker. Its own section below. See
  [section 13](#13-mqtt--home-assistant).
- **Device Hub** — adds a DEVICE HUB tab for switching lights, plugs, and other MQTT devices on
  and off from here and from the phone/Mac/Apple TV apps. Requires MQTT above to be on first.
  Its own section below. See
  [section 13a](#13a-the-device-hub-tab--controlling-lights--other-mqtt-devices).
- **Apple HomeKit** — shows your cameras in Apple's Home app as motion sensors, for native
  iPhone notifications, and optionally your Device Hub devices as accessories you can control
  from Home. Shows the pairing QR code here. Its own section below. See
  [section 14](#14-apple-homekit).
- **Webhook** — POSTs each analyzed event to another system (home automation, logging, etc.).
- **Backup** — downloads everything you'd otherwise have to set up again as one file, and
  restores from one. **download full backup** gives a `.zip` (or an encrypted `.scbackup` if you
  enter a passphrase) with every setting; cameras, camera groups, trigger zones, recording
  schedules and gate checks; user accounts and each person's live grid arrangement; Device Hub
  devices, automation rules and schedules; every Organizer note, event, reminder and board with
  its attached files; known faces with their photos; the licence; the Apple and Firebase push
  key files when direct push is on; and this server's HTTPS
  certificate authority and HomeKit pairing. **export settings only (.json)** is the older,
  smaller file without the attachments, photos, push keys and certificates — the same one the phone, Mac and
  Windows apps save. It contains your secrets *and* every account's stored password, so anyone
  holding the file can sign in to a restored copy as any of your users — keep it somewhere you'd
  keep a password, or give it a passphrase. Restoring accepts any of the three file types and
  overlays onto your current setup: it never deletes a camera or setting the file doesn't
  mention, other people are signed out and log back in with the password from the backup, and
  **your own account is left untouched** so a backup whose admin password nobody remembers can't
  lock you out mid-restore. Tick **This is a replacement server** only when restoring onto a new
  machine that replaces an old or lost one — that also brings back the certificate authority (so
  your devices trust the new machine) and the HomeKit pairing; turn the old server off, then
  restart the dashboard and HomeKit service. Push key files come back on any machine that doesn't
  already have them, into a private `push-keys` folder in the server's data folder, and the push
  settings are pointed there, so phone notifications keep working. On a brand-new install the
  setup wizard's first page has **restore a backup instead**, which goes straight here. The
  restore lists anything that belongs to the old machine rather than the backup: an AI model too
  big for this one, push key files an older backup didn't carry, library folders. DEPLOYMENT.md,
  *Restoring onto a replacement machine*, has the whole move step by step. **Not included:** event
  history, captured images and recorded video.
  Backups from older versions still restore; they simply bring the sections they have.
- **Nightly Auto Export** — does the above for you every night: writes the full backup to a
  folder (this machine, a mounted network share, or a Windows `\\server\share`) or over SFTP to
  another computer, keeps the last *N*, and tells you on your alert channels if a night fails.
  Set a passphrase if the file is leaving this machine. Press **export now** after saving to test
  it. See DEPLOYMENT.md, *Nightly Auto Export*.
- **Family Files** — the switches for the FILES tab's shared library, its nightly backup to your
  own drives and the duplicate check. See [section 6d](#6d-the-files-tab--the-family-file-library-its-backup-drives-and-the-nightly-duplicate-check).
- **Organizer** — shows or hides the ORGANIZER tab everywhere (hiding it deletes nothing), and
  the largest picture or file anyone can attach. See
  [section 6e](#6e-the-organizer-tab--notes-calendar-reminders-and-boards).
- **Movies & TV** — shows or hides the MOVIES tab, the TMDB key, and how often the library
  folders are checked for new files (0 turns the periodic check off), with **scan now**. See
  [section 4c](#4c-the-movies-tab--your-own-movies-and-tv-shows).
- **Movie Downloads** — **off by default.** Adds **+ add** and Downloads to the MOVIES tab (and
  **+ add** for albums to the MUSIC tab): which
  VPN to use (the file installed on the server, a Mullvad account number, or the five values from
  any other WireGuard provider's file), **Use VPN For Movie Downloads**, who can add (admins only,
  or everyone who can sign in), the preferred quality, how long a finished download keeps sharing
  back, and how long the VPN and download programs stay on after the last search. The rest
  (service addresses and keys) only matters if you run your own Prowlarr and qBittorrent. See
  [Downloading a movie or show](#downloading-a-movie-or-show).
- **Music** — shows or hides the MUSIC tab, how often the music folders are rescanned, whether
  missing album covers and lyrics may be looked up online (only the artist, album and title
  leave the server), the quality used when a track has to be converted for a device, and two
  speaker switches: **Pause Speakers When The Alarm Goes Off** and **Announce Camera Alerts On
  Speakers**. The music folders themselves are added here too, in its **Libraries** block, beside
  your own ListenBrainz connection. See [section 4d](#4d-the-music-tab--the-households-own-music).
- **Podcasts** — shows or hides the PODCASTS tab, where downloaded episodes are kept, how often
  feeds are checked, the starting choices for newly followed shows (download new episodes, how
  many to keep), when played downloads are removed, a storage limit, which country's Apple
  Podcasts directory to search, and transcripts (**Write Transcripts**, off by default, with the
  whisper.cpp program and model to use). **refresh now** checks every feed straight away. See
  [section 4e](#4e-the-podcasts-tab--shows-the-server-downloads-for-you).
- **Login** — an optional username/password gate for this dashboard, off by default. See
  [section 2](#2-opening-the-dashboard).
- **Login Alerts** — tells you when someone fails to sign in to the dashboard, which is the one
  thing worth knowing about promptly if you have opened it to the internet.
- **Server Address** — the address and port the main bridge service listens on. Takes effect on
  restart, and getting it wrong means the service comes back unreachable — recoverable only by
  editing `appsettings.json` on the server itself, so check it twice before saving.
- **Internet Exposed Mode** — for reaching the dashboard from outside your own network. This is
  the one section that rebinds the dashboard's own port, so **saving it restarts the dashboard**
  rather than applying live like everything else on this page.
- **License** — the license key, if you have one.
- **Reboot Server** — restarts the machine this runs on, from here. See
  [section 7b](#7b-restarting-the-server-machine).
- **Prompt Profiles** — the actual instructions given to the AI, per camera. Its own section
  below, since there's a lot here.

Two things are deliberately *not* editable from Settings because they're baked in at process
startup no matter how they're stored: `Bridge:QueueCapacity`/`Bridge:DataDirectory` (sizes an
in-memory queue and opens a database connection once), and a few `*BaseUrl`/`*TimeoutSeconds`
fields that size an HTTP client. Changing those needs a restart regardless — see
[DEPLOYMENT.md](DEPLOYMENT.md).

## 7a. System health — how hard the server is working

A read-only panel in Settings (and in the iOS/Android apps' own Settings screen) showing how the
server is doing right now: CPU usage (as a percentage of all cores), memory used, disk space
free, how many alerts are currently queued waiting for AI analysis, whether the vision backend
(Ollama or Cloud Vision, whichever is active) is currently reachable, and how long the server has
been running since its last restart.

There's nothing to configure here — it refreshes on its own every few seconds and never affects
any setting. It's mainly useful for spotting a machine that's struggling (a queue that keeps
growing, a vision backend that's gone unreachable) before it turns into missed alerts, or for a
quick sanity check after a restart or update that everything actually came back up healthy.

## 7b. Restarting the server machine

Under Settings → REBOOT SERVER. Off by default, and it restarts the whole computer the software
runs on — not just the app. It's there for the times a service restart isn't enough: the network
stack has wedged, a system update wants a reboot, or the AI backend is stuck in a way that only a
clean boot clears.

Switching it on is only half of it. The operating system also has to be told to permit it, which
is one command run once on the server itself — a phone can't grant itself that. You don't have to
go and look it up: turn the setting on and the panel below tells you exactly what this machine
needs, with your actual username and paths already filled in, and a **Copy Commands** button.
Paste them into a terminal on the server, come back, press **Check Again**, and it should turn
green. On Windows this is usually already done, and it'll say so.

That check is worth pressing now and then. The permission lives in the operating system, not in
this app, so a rebuilt machine or a system upgrade can quietly take it away — and the panel always
tells you what's true right now rather than what was true when you set it up.

When you do reboot, you get a 60-second countdown with a **Cancel Reboot** button (you can change
or remove that window in the same section). After that the machine goes down and comes back on its
own, usually inside a minute or two. If your recorder is a separate machine, it keeps recording the
whole time — what pauses is analysis, this dashboard, and notifications.

There's no shut-down button, on purpose. Software can turn a machine off but it can't turn one back
on, so that button's worst case is a drive to wherever the server lives. A reboot's worst case is
just a slow minute.

## 8. Vision analysis backend — local, cloud, or both

Every alert (Blue Iris or your own trigger zones) gets analyzed by one of three kinds of AI
vision backend:

- **Ollama** — a model running on your own hardware. Free to run, keeps every image on your
  own network, but needs a machine capable of it (ideally a GPU) and can be slow on modest
  hardware.
- **Fast Local Detection** — a small object detector, also running on your own hardware, that
  answers only "is a person, vehicle, or animal there?" — but does it in well under a second
  even on an older CPU-only machine where Ollama's full model would take minutes per alert.
  The detector model (~100MB) downloads automatically the first time it's used. It can't
  describe the scene, tell one animal species from another, read gate state, or spot packages;
  the escalation option below exists to fill exactly that gap.
- **Cloud Vision** — an offsite model. Needs internet access and sends each snapshot to that
  provider's servers, but works well on any machine regardless of local hardware, and is usually
  faster than a slow local GPU (or none at all) - this is the point of using it if your computer
  is on the slower side.

  Three fields decide which service you're actually talking to:

  - **Provider** — which *request format* the service speaks, not which company it is.
    **Anthropic** and **Google** each speak their own, and each has one fixed address.
    **OpenAI (or compatible)** covers OpenAI itself and everything else that talks the same way.
  - **API Base URL** — which service, when the provider is OpenAI (or compatible). The box
    offers the common ones - OpenAI, OpenRouter, Groq, Together, Fireworks, DeepInfra, and
    local LM Studio / vLLM / Ollama's OpenAI-compatible port - and you can type any other
    address a compatible provider gives you. Ignored for Anthropic and Google. Changes apply
    to the next alert; no restart needed.
  - **Model** — press the dropdown and the app asks the provider itself what your account can
    use, so you don't have to track model names by hand. Save the provider and key first, since
    that's what it asks with. A model the list doesn't mention can still be typed in, which is
    how you point at something released after your provider's list caught up.

  It must be a model that can **see images**. A text-only one saves without complaint and then
  fails on every alert - which is what the **test cloud vision** button is for. It sends one
  small test image and shows you what came back, so a wrong key, a blind model, or an address
  that never answers says so immediately instead of looking like a quiet night. It works while
  Cloud Vision is still switched off, and costs whatever one image costs on your account.

**Vision Routing** decides which one actually gets used:

- **Primary Backend** — which one analyzes alerts first. If it's set to Cloud Vision but the
  Cloud Vision section above isn't enabled with a valid API key, Ollama is used instead
  automatically rather than every alert failing outright.
- **Fall Back To Another Backend** — if the primary fails (after its own retries), instead of
  giving up on the alert, retry once against another backend. This is what lets you run Cloud
  Vision as your everyday backend with Ollama as a safety net if the internet or OpenAI itself
  is briefly unavailable — or the reverse, Ollama as primary with Cloud Vision as backup if
  your local machine occasionally struggles to keep up.
- **Escalate Fast Detections For Full Analysis** — only applies when the primary is Fast Local
  Detection: when the detector finds a person, vehicle, or animal, the same alert is
  re-analyzed by a full AI (the **Escalation Target** — cloud if configured, or Ollama) to get
  the detailed description. Empty alerts — shadows, headlights, rain, which are most of them —
  never reach the expensive model at all. This is the recommended setup for a low-powered
  server: sub-second local screening, with the full analysis reserved for alerts that actually
  contain something. If escalation fails, the detector's own result still stands.
- **Full AI Has The Final Say** — what happens when the detector finds someone but the escalated
  full AI comes back saying the frame is empty. Off (the default), the detector is believed and
  the event is kept: one full AI shrugging at a dark night-vision frame shouldn't be able to hide
  real footage. Turn it on if you're seeing a steady stream of events the full AI never confirmed
  — then the full AI's verdict stands, no notification is sent, and the event is filed as rejected
  so it drops off EVENTS unless you show hidden ones. This only applies to an actual verdict: if
  the full AI is unreachable or errors out, the detector's result still stands either way.
- **Full AI Minimum Confidence** — how sure the full AI has to be before what it reports counts as
  a real subject. Below this the alert is treated as empty — no notification, event filed as
  rejected — though the description it wrote is still kept on the event so you can see what it
  thought it saw. This is the full AI's counterpart to Fast Local Detection's **Score Threshold**;
  it doesn't affect the detector's own results or gate checks. 0 turns it off. Note that with Fast
  Local Detection as your primary, this only changes the outcome when the setting above is also
  on — otherwise the detector's result wins regardless.

Two notes on the fast detector's limits: gate/door open checks (section on Gate Checks) always
use a full AI even when Fast Local Detection is primary, since a plain detector can't read
whether a gate is open. And its vehicle notifications can't tell passing road traffic from a
vehicle at your gate the way the full AI's prompt rules do — draw trigger zones that exclude
the road, or turn **Notify On Vehicle** off in the Fast Local Detection section for
road-facing cameras.

Whichever backend actually analyzed a given alert is recorded with it as `model`, visible in
the raw result at `/api/results/{id}` (not currently shown in the EVENTS tab itself). A `model`
of `pending` means analysis hasn't finished yet; `unavailable` means both the primary and (if
configured) the fallback failed and the alert was never analyzed.

## 9. Prompt profiles — what the AI is told to look for

A **prompt profile** is the actual instructions given to the AI for a particular camera or
situation: what the scene normally looks like, what counts as worth telling you about, and a
specific list of questions it must answer about every image.

Every Blue Iris alert carries a `profile` name (set on the Blue Iris side, in the alert
action's parameters — see [DEPLOYMENT.md](DEPLOYMENT.md)); every trigger zone has one too, set
in its zone editor. If a name doesn't match any profile, or is left blank, `default` is used
automatically.

The Prompt Profiles settings section ships with **103 ready-to-use profiles** covering town
and suburban spots (front porch, backyard, garage, pool, apartment balcony, mailbox...),
country/rural property (entrance gate, tree line, pole barn, pond, well house, propane tank...),
and homestead/livestock setups (goat pen, horse pasture, cattle barn, beehives, greenhouse,
and a dedicated **Chicken Coop Predator Watch** that specifically looks for foxes, raccoons,
opossums, weasels, mink, coyotes, stray dogs, hawks, owls, and snakes, plus signs of an attack
like an open latch, torn wire, feathers, or blood).

Because there are so many, the section:

- Shows a **count** and a **search box** — type part of a name (`"chicken"`, `"garage"`,
  `"gate"`) to filter the list instantly.
- Keeps profiles **collapsed** by default, showing just their friendly name and technical
  name; click one to expand and edit it.

Each profile has:

| Field | Meaning |
|---|---|
| Display Name | Friendly label shown in this list and in the trigger-zone profile picker. Optional. |
| Name (technical) | The stable identifier Blue Iris and camera profile pickers actually match against. Changing this **breaks** anything already pointing at the old name (a Blue Iris alert action, a saved trigger-zone profile). |
| System Prompt | The instructions given to the AI before it ever sees an image. |
| Questions | The specific things the AI must answer about each image — these become the structured fields you see on the EVENTS tab. |
| Use crop region | Optionally send only part of the image to the AI, e.g. to cut a road or sky out of frame so the model focuses on what matters. |
| License plate recognition | Off by default. See [section 10](#10-license-plate-recognition--known-vehicles). |

Your original gate prompt is untouched and still keyed as `gate` — it's just labeled
**"Default Gate Prompt"** in the list now so it's easy to tell apart from the generic
starter profiles. That `gate` name specifically also gets one extra behavior: when the AI
reports the gate as closed, a person or vehicle that's clearly still on the inside/camera side
won't trigger a notification just for being there — but someone on the outside/road side, an
active delivery, a newly-left package, or an animal still will. See
[section 15](#15-why-didnt-i-get-an-alert-rate-limiting--suppression-explained) for the full
explanation.

**Adding your own profile:** click **+ add profile**, fill in a Name and at least one
question, and save. **Deleting** works the same way as any other profile card — the `default`
profile is required and can't be removed, since it's the fallback for anything unmatched.

## 10. License plate recognition & known vehicles

Off by default, and worth turning on only once a camera actually has the resolution and angle
to make a plate legible — on a low-res or heavily-angled camera this mostly won't read
anything, which is harmless but not useful either.

**Turning it on:** each prompt profile has its own **License plate recognition** switch (see
[section 9](#9-prompt-profiles--what-the-ai-is-told-to-look-for)). It's per-profile rather than
a single global switch because profiles are effectively already "per camera" in how this
system works — the same way a profile's crop region only makes sense for one physical camera,
plate recognition only makes sense to turn on for the specific camera(s) that can actually
resolve a plate. Turning it on for one profile has no effect on any other.

**What happens when it's on:** the AI is additionally asked to transcribe a vehicle's plate
if — and only if — it's clearly legible in that frame; it's told explicitly not to guess. That
reading is then checked against the **Known Vehicles** list in Settings: a shared, global list
of plate/label pairs (e.g. `ABC1234` → "Morgan's Truck") that every plate-recognition-enabled
profile checks against. Add, edit, or remove entries there like any other settings list.

**Where you'll see it:** when a plate was read, it's appended to the Email and Telegram
notification for that event — `Plate: ABC1234 (known: Morgan's Truck)` if it matched
something in your list, or `Plate: XYZ9999 (unrecognized)` if it didn't. Nothing is shown when
recognition is off for that profile or no plate was legible in the frame, which is most events.

**What it does *not* do:** a known or unknown plate never changes whether an alert fires or
gets suppressed — it's informational only, appended after the fact. This is deliberate: OCR
from a general-purpose local vision model on a security-camera frame is inherently hit or
miss, especially at lower resolutions, so it isn't trustworthy enough to gate real security
decisions on. Treat it as a helpful hint on top of an alert you'd already be getting, not as
its own detection layer.

## 10a. Known Faces — local face recognition

Off by default, and — like license plate recognition — it's per prompt profile rather than a
single global switch, so you turn it on only for the camera(s) where it's actually useful (a
close-up front door or gate camera, say, not a wide field view where faces are too small or
distant to match reliably).

**Enrolling a person:** in **Settings → Known Faces**, click **+ add person**, give them a name,
and provide one clear reference photo. On iOS and Android you can take the photo directly with
the camera or choose one from your photo library; the web dashboard accepts a file upload only.
You can add more reference photos to an existing person at any time — more angles/lighting
generally improves matching. A person's name can't be edited after creation; delete and re-add
if you need to fix a typo.

**Turning it on for a camera:** open the relevant prompt profile (see
[section 9](#9-prompt-profiles--what-the-ai-is-told-to-look-for)) and enable **Face recognition**.

**How close is close enough:** the detector works on a 640×640 copy of the alert image, so what
matters is how much of the *frame* the face fills, not how many pixels it has in the original. The
practical floor is roughly **a face 1/64th of the frame width** — about 60 pixels on a 4K camera,
30 on a 1080p one. A doorbell or a gate camera someone walks up to will clear that easily; a wide
driveway or yard view generally will not, and enabling it there mostly costs you processing for
faces that are never found.

**What happens:** every alert image from a face-recognition-enabled profile is checked against
your enrolled faces entirely on-device — this runs locally regardless of whether Ollama or a
Cloud Vision provider is doing the descriptive analysis for that same alert, and no image or face
data is ever sent anywhere for this specific check. A match is noted on the alert as *"Recognized:
Name"*; a face that's detected but doesn't match anyone enrolled is noted as *"Face detected:
unrecognized"*.

**What it does not do:** exactly like license plate recognition, a known or unknown face never
changes whether an alert fires or gets suppressed — it's informational only, appended after the
AI has already decided the event was worth analyzing. Don't rely on it as its own security layer;
treat it as a helpful label on top of an alert you'd already be getting.

## 10b. Package Theft Watch — noticing a delivery that disappears

Off by default. When an alert shows a package delivered or already sitting there, this opens a
**watch** on that camera. If a later alert from the same camera shows the package gone, and
whoever is in that later frame isn't a recognized household face ([section 10a](#10a-known-faces--local-face-recognition))
or a known vehicle ([section 10](#10-license-plate-recognition--known-vehicles)), the event is
flagged as suspected theft and **forced to notify** even if it would otherwise have been
suppressed by rate limiting or by not being notification-worthy on its own.

**It adds no AI cost.** Unlike Known Faces or Multi-Frame Analysis, this runs no extra model
calls — it only reuses the package, face, and vehicle detection your other settings already
produce. It's off by default because it's a heuristic that can force a notification, not because
it's expensive.

**Watch Window (hours)** is how long after a delivery the watch stays open, 12 by default. Most
legitimate pickups happen the same day; a longer window catches a slower theft at the cost of
more chances to be wrong.

**Two limits worth knowing before you trust it:**

- It's a guess, not proof. Someone you simply haven't enrolled — a housemate, a neighbour
  returning a misdelivered box — looks exactly like a thief to it.
- It can only catch a removal that **itself trips a new motion alert** on that camera. A package
  taken with no interceding alert at all is never noticed, because nothing ever looked again.

## 11. The Telegram bot

Once **Telegram Alerts** is configured (bot token from [@BotFather](https://t.me/BotFather),
your chat ID), the bot pushes a message — and the photo, if enabled — for every alert-worthy
event, so you get it anywhere you have cell signal. Save the section and use its **send-test
button** to confirm the token and chat ID before relying on it (see
[section 7](#7-the-settings-tab)); a wrong chat ID fails with Telegram's own "chat not found"
rather than silently going nowhere.

With **Telegram Chat** also enabled, you can message the bot free-text questions like *"what
happened at the gate today?"* or *"was anyone here last night?"* and it answers using recent
event history plus a local Ollama model. It only ever responds to the one chat ID configured
in Settings — anyone else who finds and messages the bot is silently ignored.

Two special commands:

- `/photo` or `/snapshot` — pulls a fresh, live image straight from Blue Iris on demand (needs
  **Blue Iris Media** configured in Settings), separate from the history-based Q&A above.

The bot also does things when you tell it to - the same requests as the dashboard's ask box
(see "Tell it to do something" in [section 3](#3-the-events-tab--everything-the-cameras-caught)): *"remind me to call mom
tomorrow at 5"*, *"add the dentist to my calendar Friday at 3pm"*, *"make a note that the gate
code changes next week"*, *"turn off the office lights"*. Its reply says what it did and carries
an **Undo** button. Reminders, events and notes made from Telegram go into the account picked
under Settings → Telegram Chat → **Organizer Account** - pick your own - or into Family, where
everyone sees them, when that's left empty. Gates, garage doors, locks and covers are never
switched from chat.

Everything else you type is treated as a free-text question.

## 11a. Discord alerts

Discord uses an incoming webhook rather than a bot account. In the destination Discord
channel, open **Edit Channel → Integrations → Webhooks**, create a webhook, copy its URL, then
paste it into **Settings → Discord Alerts** and enable the integration.

Each post contains the camera, AI summary, reason and confidence, plus the trigger snapshot
when **Attach Image** is enabled. It follows the same notification recommendation, confidence,
quiet-hours and duplicate-cooldown rules as Telegram. Treat the webhook URL like a password:
anyone who has it can post to that channel.

## 12. Email

**Email** sends individual alerts the same way Telegram does, with its own duplicate-cooldown
and confidence threshold. **Daily Summary** is a separate, additional digest email — sent
twice a day (configurable hours) regardless of whether individual alerts fired — covering
everything that happened, with a capped number of attached images so it doesn't get huge.

Save the section, then use its **send-test button** to confirm the server and app password
actually work before an alert depends on them — see
[section 7](#7-the-settings-tab). Most first-time failures here are an app password: with
2-factor authentication on, Gmail and most other providers reject your normal account password
for SMTP and need a separate generated one.

**Any SMTP provider works.** Fill in the host, port and login exactly as your provider's own
instructions give them:

- **Port 587 or 465.** 587 (STARTTLS) is the more common of the two, but 465 — encrypted from
  the first byte — is what Yandex, Mail.ru and a lot of shared hosting ask for, and both work.
  Leave **Enable SSL** on for either. If the server never answers, the port is the first thing
  to change.
- **The username doesn't have to be an email address.** Amazon SES gives you an access key,
  SendGrid wants the literal word `apikey`. When the username isn't an address, fill in **From
  Address** as well — there's nothing for it to fall back on otherwise.
- **A relay on your own network** that wants no login at all works too: leave Username and
  Password blank, and turn Enable SSL off if it has no certificate. Nothing is sent that such a
  server would refuse.

## 13. MQTT & Home Assistant

Off by default. When enabled, every processed event — Blue Iris or a trigger zone routed
through the AI pipeline — is published over MQTT, with Home Assistant auto-discovery so
cameras show up as devices with their own entities automatically, no manual YAML or UI setup
required on the Home Assistant side.

**Broker options.** You need an MQTT broker for this to talk to. Two ways to get one:

- **Run your own broker separately** (e.g. Mosquitto, or Home Assistant's own Mosquitto
  add-on if you're using Home Assistant OS/Supervised) and point **Broker Host** / **Broker
  Port** / **Username** / **Password** at it.
- **Let this app be the broker.** Turn on **Run Built-In Broker** and it hosts its own MQTT
  broker on **Built-In Broker Port** — nothing else to install. Point Home Assistant's MQTT
  integration (or any other MQTT client) at this host on that port instead. This setting and
  its port need a restart to take effect if changed, the same as other settings that bind a
  network socket at startup.

Either way, this app's own publisher connects to whichever broker is active and stays
connected, reconnecting automatically if the connection drops.

**What shows up in Home Assistant.** Each camera that has sent at least one event becomes a
device named `<camera> (Sentinel Core)` with two entities:

- **Notified** (`binary_sensor`) — turns on briefly whenever an event fires that would have
  alerted Email/Telegram, then automatically resets after 30 seconds. Good for triggering
  automations (lights, announcements, etc.) off a notable event.
- **Last Event** (`sensor`) — the event type as its state, with the full analysis (summary,
  confidence, camera, occurred-at time, and license plate info if that's enabled for the
  camera) available as entity attributes for building your own dashboards or automations.

An availability topic tracks whether the bridge itself is reachable, so Home Assistant shows
these entities as "unavailable" rather than silently stale if the app stops running.

**What gets published, and when.** By default, *every* processed event is published (not just
alert-worthy ones) — turn on **Only When Notification Recommended** if you'd rather Home
Assistant only hear about the same events Email/Telegram would alert on. Either way, MQTT
publishing never affects whether Email/Telegram/the Feed treat an event as alert-worthy — it's
purely an additional output, not another suppression layer. See
[section 15](#15-why-didnt-i-get-an-alert-rate-limiting--suppression-explained).

## 13a. The DEVICE HUB tab — controlling lights & other MQTT devices

Everything in section 13 is *outbound*: Sentinel telling your smart home what its cameras saw.
The Device Hub is the other direction — it lets Sentinel **control** things on the same broker.
Lights, plugs, fans, blinds, and locks appear on their own tab where you can switch them on and
off, and dim the ones that support it.

Off by default. Turn on **Settings → DEVICE HUB → Enabled**. It requires the **MQTT / Home
Assistant** section above to be turned on first — that's where the broker is configured, and
saving Device Hub with MQTT off is refused rather than leaving you with a tab whose every
button fails. Once enabled, a **DEVICE HUB** tab appears here and in the iPhone, iPad, Mac,
Apple TV, and Android apps. Nothing about your camera alerts changes.

**Adding devices — use Discover first.** Click **discover** and Sentinel listens to your broker
for a few seconds, then offers what it found. Two things turn up:

- **Devices that announce themselves.** Zigbee2MQTT, Tasmota, ESPHome, and Shelly all publish
  a Home Assistant discovery message describing themselves. These come back complete — name,
  topics, payloads, brightness range — and are ready to add as-is. You do *not* need Home
  Assistant installed for this; Sentinel just reads the same announcements.
- **Devices found by their topics.** Anything that published something recognisable during the
  scan (e.g. a Tasmota `stat/<name>/POWER`) is offered as a best guess.

Nothing is added until you click **add** on it. **review** opens the add form pre-filled, so you
can check or change anything before saving. Devices already in the hub are marked as such.

**Adding a device by hand.** Click **+ add device** if you know the topics. The two that matter:

| Field | What it is |
|---|---|
| **Command Topic** | Where the device listens for commands, e.g. `cmnd/kitchen/POWER` (Tasmota) or `zigbee2mqtt/kitchen/set` (Zigbee2MQTT). |
| **State Topic** | Where it reports what it's currently doing, e.g. `stat/kitchen/POWER`. Leave blank only if the device never reports — and turn on **Optimistic** if so. |

**Payload Schema** is `raw` when the payload is just the text `ON` or `OFF` (Tasmota, ESPHome),
or `json` when it's an object like `{"state":"ON"}` (Zigbee2MQTT, Home Assistant's JSON light
schema). For `json`, **State Value Key** names the key holding ON/OFF — `state` for
Zigbee2MQTT, `POWER` for Tasmota. Dotted paths like `StatusSTS.POWER` work for nested payloads.

**Brightness.** Turn on **Supports brightness** for a slider. JSON devices usually carry
brightness on the same command topic, so leave the brightness topics blank. Tasmota-style
devices need their own **Brightness Command Topic** (`cmnd/<name>/Dimmer`). **Brightness Scale**
is the device's own value for full brightness — 255 for most Zigbee bulbs, 254 for Zigbee2MQTT,
100 for Tasmota. The slider is always 0–100 and Sentinel converts for you.

**Availability.** If a device publishes a last-will/availability topic (e.g. Tasmota's
`tele/<name>/LWT`), fill it in — that's what Sentinel trusts to decide whether the device is
reachable. A device *without* one is judged by silence instead, and **State Timeout** controls
how long it can go quiet before showing as unavailable. Devices with an availability topic
ignore that timeout entirely, so a lamp that's simply been on all day is never wrongly marked
offline.

**Who can do what.** Anyone signed in can switch and dim devices — that's the point of the tab
for the rest of the household. Adding, editing, deleting, and running a discovery scan are
**admin-only**, because those point a device at an arbitrary MQTT topic.

**Wall display.** Click **wall display** in the tab's toolbar for a version of the hub made for a
tablet mounted on a wall. The dashboard's top bar and the add, discover, edit and delete controls
go away, a clock takes their place, and each device becomes a big tile, grouped by room. The whole
tile of a light or plug is its switch — tap it. Dimmable lights get a wide slider, and gates,
locks and doorbells get large open/stop/close, lock/unlock or press buttons. Sensors show their
readings large. The screen is kept awake while the wall display is up, where the browser allows
it, and **full screen** hides the browser itself on a desktop or Android tablet; an iPad has no
such button, so add the page to the home screen instead, which is already full screen. The choice
is remembered on that device, so a reload comes straight back to the wall display; bookmark
`/#wall` (or add that address to the home screen) and it opens there directly. **exit** in the
top-right corner, or the Escape key, returns to the normal grid, which is still where devices are
added, edited, arranged and deleted. The iPad and Android apps have the same thing: the **Wall
Display** button in their Device Hub opens it full screen, hiding the tab bar, and the app
reopens straight onto it next launch until you tap **Exit**.

**Apple TV is control-only.** Devices are added and configured from the dashboard, iPhone, Mac,
or Android; the Apple TV app shows them as cards you click to switch, and adjusts brightness
with left/right on the remote. Typing an MQTT topic with the Siri remote isn't worth it.

**A note on broker security.** Device Hub commands travel over the same broker as everything
else. If you're using the built-in broker, it listens on your whole LAN — set **Username** and
**Password** under the MQTT section so switching your lights isn't open to anything else on the
network. When those are blank the built-in broker stays open to anonymous connections, exactly
as it always has. For an external broker reachable off-LAN, turn on **Use TLS** as well.

**Troubleshooting.** If a tile says *not confirmed*, the command was published but the device
never echoed its new state back — usually the Command Topic is right and the State Topic is
wrong, or the device is unplugged. If a tile says *state unknown*, nothing has ever arrived on
its State Topic: check the topic, or turn on **Optimistic** for a device that genuinely never
reports. If the toolbar says *broker disconnected*, nothing can be controlled at all — check
the MQTT section's broker settings first.

## 13b. The ALARM tab — a home alarm built from your sensors

The Device Hub already reads sensors: a door contact, a motion sensor, a water-leak sensor. The
Alarm turns a set of them into a home alarm that is armed and disarmed as one - from the
dashboard, the iPhone, the Mac, Android, Windows and the Apple TV - with an exit delay, an entry
delay, a PIN, a siren, and the cameras taking a look the moment it goes off.

On by default (**Settings → ALARM → Enabled** hides it everywhere). It needs **MQTT** and the
**Device Hub** (sections 13 and 13a) turned on to hear its sensors; until they are, the tab shows
an empty state saying so.

**What you need.** Sensors that report over MQTT. The cheapest and best-supported are Zigbee
ones - an Aqara or Sonoff door contact costs about $10-20 and runs a year or two on a coin cell -
read through **Zigbee2MQTT**, a free program that runs next to Sentinel and republishes every
Zigbee message on your broker. Its devices show up in the Device Hub's **discover** scan
already named, with open/closed and battery readings. Z-Wave (via zwave-js), Shelly, ESPHome and
a Konnected board reusing an old wired alarm's door contacts all work the same way, because
the alarm only ever sees a Device Hub device.

**Adding a sensor.** Add the device on the Device Hub tab first (discover finds Zigbee2MQTT
ones by itself), then on the Alarm tab click **+ add sensor**, pick the device, and say what it
guards:

| Zone | What it means |
|---|---|
| **entry door** | The way in and out. Opening it while armed starts the **entry delay** instead of the siren, so whoever came in can disarm. |
| **perimeter** | Windows and other doors. Instant when armed. |
| **interior motion** | Motion inside. Instant, but by default only watched in **Away** - people at home walk around. |
| **24-hour** | Water leak, smoke, tamper. Watched around the clock, armed or not. |

Each sensor also says which modes watch it (Home, Night, Away). The defaults follow the zone;
change them per sensor. **Reads the other way round** is for the odd sensor that reports ON
for closed.

**Modes.** *Disarmed*; *Home* (doors and windows watch, motion inside is ignored, arms at
once); *Night* (the same sensors as Home, kept separate so a later schedule can move between
them); *Away* (everything watches, after the **exit delay**). Arming refuses if something is
open and tells you what - **arm anyway** skips those sensors until you disarm. A door still open
when the exit delay ends is skipped the same way, with a notification, rather than setting the
siren off behind you.

**When it goes off.** The alarm marks itself *triggered* and, all at once: switches on every
device listed under **Switch on when triggered** (a siren, a strobe, every lamp - any Device Hub
device that can be switched; a plug with a lamp on it is a fine stand-in for testing), sends a
push to everyone's phones, and takes a snapshot on the chosen cameras (or all of them) through
the same AI pipeline as a motion trigger, so the alert on your phone says what was in the frame.
The siren devices switch off after the **siren time** or when the alarm is disarmed, whichever
is first; the alarm itself stays triggered until someone disarms it. **Panic** does all of this
on demand, whatever mode the house is in. **Test** (admin) does it briefly - siren for five
seconds, one notification, the cameras - without changing the mode.

**PIN.** Set one under **settings** on the tab (4-8 digits). With a PIN set, disarming needs it
- on the dashboard, in the apps, everywhere; arming never does unless you tick **ask for the PIN
to arm as well**. Five wrong PINs in a row lock it out for five minutes and notify everyone.
Without a PIN, anyone signed in can disarm - fine for a household where the login is the
lock. An admin can reset a forgotten PIN; anyone else changing it needs the old one.

**Batteries and health.** Every sensor tile shows its battery and Zigbee signal as the sensor
last reported them, when it was last heard from and when it last opened. A sensor at or below
**Low battery at** is flagged and everyone is told once; one silent for longer than **Offline
after** (a day, by default - battery sensors check in at least hourly) is flagged offline the
same way. The status card says **ready to arm** only when every sensor an Away arm would watch
is closed, reporting, and online, and lists what is wrong otherwise.

**Activity** (the button under the sensors, or the toolbar in the apps) is every arm, disarm,
trigger, skipped sensor, wrong PIN, low battery and outage, newest first, with who did it.

**On your phone.** The iPhone and Android apps have an **Alarm widget** for the Home Screen
(and the iPhone's Lock Screen) showing armed/disarmed and what's open; tapping it opens the
Alarm tab. It shows the last state the app saw, so it is as fresh as the last time the app was
open or an alarm notification arrived. On iPhone, Mac and iPad you can also say **"Arm the
Sentinel Core alarm"** or **"Is Sentinel Core armed"** to the assistant, or use them in
Shortcuts and on the Action button. Disarming is never by voice - it needs the PIN.

**Who can do what.** Anyone signed in can arm, disarm (with the PIN) and press panic - that is
what the household does with an alarm. Adding sensors, the delays, sirens, cameras and the PIN
are **admin-only**.

**What it is not.** A monitored, certified alarm. Nothing here calls anyone; it tells your
phones and rings whatever you wired up. Keep your real smoke and CO detectors as they are - a
smoke sensor here is a second voice, not a replacement.

## 14. Apple HomeKit

Off by default. When enabled, each camera appears in Apple's **Home** app as a motion sensor,
so your iPhone gets a native notification the moment an alert-worthy event happens — no
Telegram account, no email, and no Home Assistant in between.

**What you get.** Motion alerts out of the box. Turn on **live video in home** (below) and
every camera can also be watched live in Home, Control Center and on an Apple TV. Recording into
iCloud (HomeKit Secure Video) isn't included; the dashboard keeps doing the recording.

**Setting it up.**

1. Open **SETTINGS → APPLE HOMEKIT** in the dashboard and turn **enabled** on, then **save**.
2. Wait a few seconds — a QR code appears, with the numeric pairing code beneath it.
3. On your iPhone, open **Home** → **+** → **Add Accessory**, and scan the code. (If the
   camera won't focus on your screen, tap "More options…" and type the numeric code instead.)
4. Sentinel Core appears as a bridge, with a motion sensor for each camera.

That's it — no install step. The companion service HomeKit needs (the "sidecar") is set up
automatically, and until you turn the toggle on it stays completely off your network: nothing
advertised, nothing to find. If the settings section says the sidecar isn't running, Node.js
was missing when the app was installed; see [DEPLOYMENT.md](DEPLOYMENT.md) section 8a.

**Camera identity is durable.** Cameras from the Blue Iris camera mapping are registered before
the HomeKit bridge publishes. Any other camera is learned on its first alert and saved in
`homekit-bridge/persist/cameras.json`, then restored before every later publish. This keeps
HomeKit accessory IDs stable across restarts and prevents the first motion event from racing
Apple Home's accessory synchronization.

**Your Device Hub devices in Home.** Turn on **include device hub** in the same settings section
and every device from the
[Device Hub](#13a-the-device-hub-tab--controlling-lights--other-mqtt-devices) becomes a real
HomeKit accessory too, so
Apple Home can switch your MQTT lights and plugs and use them in Home automations — *when a
person is seen at the gate after sunset, turn on the porch light* is then a Home automation
rather than something you have to build here. Each Device Hub kind maps to the HomeKit service
that fits it:

| Device Hub kind | In Apple Home |
| --- | --- |
| `light` | Lightbulb (with a brightness slider when the device reports brightness) |
| `switch`, `button` | Switch |
| `outlet` | Outlet |
| `fan` | Fan |
| `lock` | Lock |
| `cover`, `gate`, `garage` | Garage Door — or a Switch, if the device is momentary |
| `sensor` | *not bridged* — a read-only MQTT sensor carries arbitrary measurements, and there's no honest generic HomeKit service for "some number" |

A **momentary** device (a pulse relay: a gate remote, a doorbell push) deliberately becomes a
Switch that springs back off a few seconds after you tap it, not a Garage Door. A door tile in
Home promises an open/closed state, and a pulse relay never reports one — it would sit on
"Opening…" forever. The switch is the honest control.

Devices are off by default even when HomeKit is on, because turning them on changes the shape of
an already-paired bridge. Turning HomeKit itself off takes the devices off the network too — they
ride on the same pairing. If a device's MQTT availability topic goes quiet, its tile shows
**No Response** rather than cheerfully reporting "off" for something that's unplugged.

**Live video in Home.** Turn on **live video in home** in the same settings section and every
camera on the CAMERAS tab becomes a real HomeKit camera under the Sentinel Core bridge, with a
live view and a snapshot tile. No re-pairing is needed; the cameras simply appear. Opening one in
Home starts an ffmpeg on this server that re-encodes the camera to the size Home asked for
(small tiles come from the camera's low-res sub stream, full screen from the main stream) and
stops as soon as you close it. Each person watching costs roughly one CPU core while they watch,
and it reads through go2rtc, so it doesn't take another connection from the camera.

When an alert fires for a camera whose name matches the camera's name on the CAMERAS tab, that
camera's own motion sensor trips too, and Home puts a snapshot in the notification. The older
motion-sensor tiles stay as they were, so automations built on them keep working; if you get two
notifications for one event, turn notifications off on the old sensor tile.

Audio is sent when the camera has audio turned on; two-way talk isn't supported.

If you just turned **live video in home** on and no cameras appear, reload the dashboard
(Cmd+Shift+R / Ctrl+Shift+R) and save the setting again. A browser still holding the settings
page from before an update doesn't know about the checkbox, so the save quietly leaves it off.

**Using Home away from home (setting up a home hub).** On your home Wi‑Fi, Home talks to the
Sentinel Core bridge directly. Away from home — on cellular, at work — it can only reach the
bridge through a **home hub**: an Apple TV or HomePod that stays in the house and relays for you.
Without one, cameras, sensors and Device Hub devices all show **No Response** as soon as you leave
Wi‑Fi, and motion notifications stop. Nothing in Sentinel Core can stand in for the hub; it's an
Apple requirement for every HomeKit accessory.

To check, open Home on your iPhone → **⋯** → **Home Settings → Home Hubs & Bridges**. You should
see a **Home Hubs** section above **Bridges**, with your Apple TV or HomePod marked **Connected**.
If the page shows only **Bridges**, your home has no hub. To make an Apple TV the hub:

1. On the Apple TV, open **Settings → Users and Accounts** and check it's signed in to iCloud
   with the same Apple ID that owns the home in your iPhone's Home app.
2. Open **Settings → AirPlay and Apple Home**. Under **Apple Home**, **Room** must name a room,
   shown as *Living Room (Home)* — room, then home. **"Select a Room"** means the Apple TV isn't
   in any home, which is the usual reason it isn't acting as a hub: choose a room. If no rooms are
   offered, go back to step 1.
3. Wait a minute (or restart it from **Settings → System → Restart**), then check
   **Home Hubs & Bridges** on the iPhone again.

Choosing a room for the *bridge* in the Home app on the iPhone doesn't do this; the room has to
be picked on the Apple TV itself. To test, turn Wi‑Fi off on the iPhone and open a camera.

**What triggers a notification.** Only events that would also have alerted Email/Telegram —
the same judgement described in
[section 15](#15-why-didnt-i-get-an-alert-rate-limiting--suppression-explained). Raw
trigger-zone motion does *not* fire HomeKit on its own; if it did, every passing car and moving
shadow would become a push notification. The sensor stays "detected" for 10 seconds and then
resets, which is what Home uses to decide a notification is warranted.

To get notified, make sure notifications are enabled for the accessory in the Home app itself
(tap the sensor → settings → **Status and Notifications**) — Apple keeps that switch on the
phone, not here.

**If the sidecar isn't running**, the settings section says so plainly and nothing else breaks:
alerts keep flowing to email, Telegram, MQTT and the Feed exactly as before. HomeKit is purely
an additional output, never a suppression layer.

**To unpair**, remove the bridge from the Home app on your iPhone. Turning **enabled** off here
just stops sending motion; it doesn't undo the pairing.

**If Home says “Accessory Not Responding” while the dashboard says paired**, first remove the
old Sentinel Core bridge from Apple Home. Then use **Settings → Apple HomeKit → Reset Pairing**.
The HomeKit sidecar restarts with fresh controller keys while retaining the known camera list;
wait for the new QR code and add it again. The settings panel also shows the HAP port,
advertiser, and most recent motion sent, which separates pairing trouble from an alert that
never reached HomeKit.

## 15. Why didn't I get an alert? (rate limiting & suppression, explained)

There are several independent layers that can each suppress a notification. If something
didn't alert when you expected it to, it's almost always one of these:

1. **The AI didn't think it was worth telling you about.** Every analysis includes a
   yes/no judgment call; if the AI says no, nothing downstream even considers alerting.
2. **Minimum Confidence** (Email/Telegram settings) — even when the AI does recommend a
   notification, if it isn't confident enough, that channel skips it. Different channels can
   have different thresholds.
3. **Quiet Hours** (Settings, if enabled) — during the window you configure, the effective
   Minimum Confidence for Email/Telegram is raised to whichever is higher: the channel's own
   setting, or Quiet Hours' own Minimum Confidence. It's a floor, never a ceiling — it can only
   make the bar harder to clear during that window, never easier, and it never fully mutes a
   channel the way a phone's do-not-disturb would.
4. **Duplicate Cooldown** (Email/Telegram settings, per-camera-per-category) — once a
   given kind of event (e.g. "vehicle at gate") has alerted for a camera, the same kind of
   event won't alert again on that camera until the cooldown expires. This is what stops one
   car sitting at the gate from spamming you repeatedly. A different kind of event (e.g. a
   person showing up while that vehicle is still there) still alerts normally.
5. **Gate-closed suppression** (only applies to the `gate` profile specifically) — when the
   gate is reported closed, a person or vehicle that's clearly settled on the inside/camera
   side is expected and doesn't alert by itself. Anyone on the outside/road side, an active
   delivery, a newly-left package, or an animal is still independently alert-worthy even with
   the gate closed. A single still image usually can't prove a vehicle is "arriving" vs.
   "already parked," so this logic is deliberately lenient toward vehicles — only a vehicle in
   a clearly settled resting spot is suppressed.
6. **Trigger zone rate limiting** (Cameras tab → zone editor, per zone — separate from the two above,
   and it applies before the AI is even involved) — "Seconds between triggers" and "Max
   triggers per minute" limit how often *the zone itself* fires at all, regardless of what the
   AI would have said about any particular frame.
7. **Zone coverage** — a trigger zone only watches inside the polygon you drew. If someone
   stood just outside the drawn shape, nothing fires — check the zone shape in the TRIGGERS
   tab if a spot never seems to trigger.
8. **Wrong prompt profile assigned** — if a trigger zone or Blue Iris alert is pointed at a
   profile whose questions don't match what's actually in frame (e.g. a driveway camera using
   the chicken-coop profile), you may get an analysis that never flags anything as
   alert-worthy simply because it's asking the wrong questions.
9. **Repeat triggers from one camera** (Settings → Advanced → Repeat Alerts, on by default) —
   within 90 seconds, one camera only notifies again if what's in frame has actually changed, so
   the second and third triggers of a single arrival stay quiet. A frame can also be stood down
   in the queue before it is ever analysed, when a newer frame from the same camera overtakes it;
   that shows in EVENTS as `superseded`. See
   [section 6c](#6c-one-arrival-not-four-alerts--repeat-triggers-from-one-camera), which also
   covers how to turn both off.

Note that license plate recognition ([section 10](#10-license-plate-recognition--known-vehicles))
is *not* in this list on purpose — a known or unknown plate never suppresses or forces an
alert, it only annotates one that was already going to fire.

## 16. Self-monitoring

Watches for the three ways the bridge can silently stop protecting you: Ollama becoming
unreachable, the alert queue backing up faster than it's processed, or the disk running out of
room. It only messages you (via the same Telegram bot) when the state actually *changes* — not
on every check — so a momentary blip doesn't page you, but real degradation gets caught before
you'd otherwise notice by just... not getting alerts. It also tells you when things recover, if
**Notify On Recovery** is on.

**Warn Below Free Space (GB)** (default 10, 0 turns it off) is the odd one out, because it is
the only one that will not fix itself. Ollama comes back and queues drain; a full disk does not
un-fill. Clips for confirmed motion are kept permanently by design, so free space only ever goes
down until you prune it — which means the warning is worth acting on the first time you see it,
not waiting to see whether it clears. The default leaves several days of room at the rate a busy
camera actually accumulates clips, and is set above the point where scheduled recordings start
refusing to run, so you hear about it before something else breaks first.

**AI speed.** Settings → **AI Speed** (on the web dashboard, iPhone, Mac, Android and Windows)
shows how long each camera snapshot waits for the AI's verdict, per model: the average, slowest
and count for the last 24 hours, the 7-day average, and the latest few with their camera. That
time runs from the snapshot arriving to the verdict, so time spent queued behind other snapshots
counts. Where Ollama reports it, each one also splits the AI's own time into loading the model,
reading the image and prompt, and writing the answer. Two settings here warn you, by push, email
and Telegram, at most once every 12 hours each:

- **Warn When The AI Is (x) Slower** (default 2): the median of a model's last 5 snapshots is
  more than this many times its median for the rest of the week. It needs 20 earlier snapshots of
  that model before it has a normal to compare against.
- **Warn When The AI Nears Its Time Limit (%)** (default 80): one of the last 5 took this share
  of `Ollama:RequestTimeoutSeconds` (300 s by default). Past the limit the analysis is abandoned
  and the alert fails.

Both only look at a model that has answered in the last hour, and 0 turns either off.

## 16a. Spider webs and insects on the lens

**On by default**, unlike the other outbound-message features — this is advice about your own
cameras sent to your own address, and the problem it names otherwise goes unnoticed for months.

A camera's own infrared light draws moths, moths draw spiders, and both end up sitting close
enough to the lens to be huge, white, out of focus, and never quite still. Motion fires all night
on an empty driveway. **No threshold fixes this**: at that distance a single strand of silk covers
about as many pixels as a person at the gate does, so any size or sensitivity setting that ignores
the web also ignores people. The fix is physical — a broom — and this exists to tell you when it's
worth going out with one.

If the broom isn't practical on some camera, [Pause triggers
overnight](#pausing-a-camera-overnight) on that camera's zone screen is the fallback: it stops the
flood by not watching during those hours, which also means not seeing anything real. It trades the
problem rather than solving it, so reach for it second.

Each morning it looks at the night just gone and speaks up only when a camera was **busy after
dark, quiet in daylight, and the AI found almost nothing real in any of it**. It sends through
whichever of **Email** and **Telegram** you already have configured, and says nothing at all if
neither is set up.

The four thresholds under **Settings → Nuisance Advisor**:

- **Triggers to speak up (per night)** — how many dusk-to-dawn triggers make a night worth
  mentioning. Default 60. Below this it's just a night, whatever caused it.
- **Most that may be real (%)** — if the AI confirmed more than this share of the night's
  triggers as a person, vehicle, package, or animal, something was genuinely happening and
  nothing is sent. Default 10. A camera behind a web typically confirms none at all.
- **Night-to-day busyness** — how many times busier the dark hours must be than the daylight
  either side. Default 3. This is what stops a camera pointed at a busy road — which triggers all
  day and wants its zone redrawn, not a broom — from being blamed on spiders.
- **Remind again after (days)** — default 3, per camera. A web left alone is still there
  tomorrow, so this repeats; clear it on the morning you're told and you'll hear nothing more.

## 17. Bug reports

Off by default. When enabled, both the bridge and the dashboard automatically email a
developer address (fixed, not something you set) whenever something in the code hits an
internal error — not routine stuff like a camera being temporarily unreachable, but genuine
bugs: unhandled exceptions caught in the bridge's processing loop, the dashboard's trigger-zone
detection, and similar. Each report includes which process and part of the code it came from,
the error message, and the technical details (stack trace) needed to actually fix it.

It reuses whichever SMTP account is already configured under **Email** — there's no separate
mail setup for this, and if Email isn't configured, bug reports simply can't send (nothing
else breaks). A repeating error only emails once per hour rather than once per occurrence, so a
persistent issue doesn't flood the inbox.

## 18. Where your data lives

- `SentinelCore/data/images/YYYY-MM-DD/` — saved Blue Iris alert snapshots (if
  **Save Images** is on)
- `SentinelCore/data/events.db` — SQLite history of every Blue Iris alert
- `SentinelCore.Web/data/cameras.db` — your added cameras
- `SentinelCore.Web/data/triggers.db` — trigger zone configs and trigger events
- `SentinelCore.Web/data/organizer.db` — the Organizer's notes, events, reminders and boards, and
  `organizer-automations.db` beside it for [board automations](#6ac-board-automations--cards-that-add-and-move-themselves)
- `SentinelCore.Web/data/family-files/` — the FILES tab: `library/` (the files themselves, unless
  **Library Folder** points elsewhere), `trash/`, `drives.json` (the backup drives, passwords
  included), `index.json` (cached checksums) and `state.json` (last backup and duplicate results)
- `SentinelCore.Web/data/media.db` — the MOVIES tab's libraries, catalog, everyone's watched
  state, plays and My Lists (the films themselves stay in your own folders), with
  `media-downloads.db` beside it for the download history
- `SentinelCore.Web/data/music.db`, `podcasts.db` and `audio.db` — the MUSIC and PODCASTS tabs:
  libraries and everyone's plays, loves and playlists; shows, episodes, progress, Up Next and
  bookmarks; and the speakers, wake-up alarms and what each device was last playing. Downloaded
  episodes go in `SentinelCore.Web/data/podcasts/` unless **Download Folder** points elsewhere
- Recorded clips live alongside the trigger event data
- `homekit-bridge/persist/` — HomeKit pairing keys and this bridge's identity, if you're using
  HomeKit. Deleting it unpairs every iPhone and forces re-pairing with a new code, so it's
  worth keeping if you ever move the install to another machine.

Retention cleanup runs automatically according to **Retention Days** in Bridge settings; it
removes old images but not the `events.db` history rows themselves.

## 19. Troubleshooting

**A setting I just changed doesn't seem to be doing anything (Cameras/Triggers).** Zone and
camera config changes are picked up within about ten seconds of saving — give it a moment,
then check the browser actually reloaded the page (a stale cached page is a common cause of
"it's not showing up").

**I'm not seeing a toggle/field that should be there.** Hard-refresh the browser
(Ctrl+Shift+R / Cmd+Shift+R) — the dashboard is a plain static page with no build step, so a
cached old copy is the usual culprit.

**No image on a Feed card.** Either **Save Images** is off in Bridge settings, or the image
failed to save for that particular alert — the AI's text analysis is still recorded either
way.

**A clip never appears on the EVENTS tab.** Clips only show up once the "seconds after
trigger" portion has finished recording — check back after that many seconds. Also confirm
**Save a video clip around each trigger** was on *before* the trigger happened; it can't
retroactively record footage that wasn't being captured yet.

**A camera stopped triggering and nothing else changed.** Most often the camera itself has
gone off the network — powered down, rebooted into a bad state, or lost its link — and trigger
detection cannot say so from the dashboard. The server keeps trying to reconnect and records
why each attempt failed, so the journal is the fastest answer:

```
journalctl -u sentinelcore-web --since today | grep "Trigger zone detection ffmpeg"
```

A line ending `(Error opening input: No route to host)` or `(... Connection refused)` means
the camera is unreachable rather than misconfigured — check power and network before touching
any zone settings. Reconnection is automatic and backs off to one attempt a minute, so a camera
that comes back is picked up within a minute without restarting the service.

**The bot won't answer me on Telegram.** It only responds to the exact Chat ID configured in
Telegram settings — confirm that's actually your chat, not a different one.

**License plate recognition never shows a plate.** Check camera resolution and angle first —
a general vision model needs the plate to be sharp and roughly frontal to read it at all. Also
confirm the toggle is actually on for the specific profile that camera uses, not just that
Known Vehicles has entries.

**No devices show up in Home Assistant.** Confirm Home Assistant's own MQTT integration is
configured and pointed at the same broker this app is publishing to, and that its discovery
prefix matches **Discovery Prefix** in Settings (both default to `homeassistant`, so this
usually only matters if either side was customized). Discovery messages are only published the
first time each camera sends an event after startup, so a camera needs at least one processed
event before it appears.

For anything that looks like the software itself is unhealthy (not starting, crashing,
unreachable), see the Troubleshooting section of [DEPLOYMENT.md](DEPLOYMENT.md).
