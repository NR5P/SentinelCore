#!/usr/bin/env bash
# One-command install for Sentinel Core: builds everything, installs all three systemd
# services, and starts them.
#
#   ./scripts/install-linux.sh
#
# Services installed:
#   sentinelcore          the alert pipeline           (port 5080)
#   sentinelcore-web      the dashboard                (port 3320)
#   sentinelcore-homekit  Apple Home sidecar, optional (needs Node.js)
#
# The HomeKit sidecar is installed whenever Node.js is present, but it stays completely off the
# network until HomeKit is switched on in the dashboard - installing this shouldn't put an
# unpaired accessory on anyone's network uninvited. If Node isn't installed, it's skipped and
# everything else still works.
#
# Services run in place from this checkout (bin/Release), which is the same layout deploy.sh
# rebuilds into - so updating is "git pull && ./scripts/deploy.sh" with nothing to re-copy.
#
# Override any of these if your setup differs:
#   APP_USER=someone INSTALL_DIR=/srv/sentinel MAIN_PORT=5080 WEB_PORT=3320 ./scripts/install-linux.sh

set -euo pipefail

SCRIPT_DIR=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
ROOT_DIR=$(cd -- "$SCRIPT_DIR/.." && pwd)

APP_USER=${APP_USER:-$(id -un)}
INSTALL_DIR=${INSTALL_DIR:-$ROOT_DIR}
MAIN_PORT=${MAIN_PORT:-5080}
WEB_PORT=${WEB_PORT:-3320}

# ---------------------------------------------------------------------------
# Dependencies
# ---------------------------------------------------------------------------
# Nothing here is installed without asking first (or ASSUME_YES=1 for unattended runs) -
# this touches the whole machine, not just this directory.

missing=()
command -v dotnet  >/dev/null 2>&1 || missing+=("dotnet")
command -v ffmpeg  >/dev/null 2>&1 || missing+=("ffmpeg")
command -v node    >/dev/null 2>&1 || missing+=("node")
command -v ollama  >/dev/null 2>&1 || missing+=("ollama")

describe_dependency() {
  case "$1" in
    dotnet) echo ".NET 10 SDK      - required, the app is built and run with it" ;;
    ffmpeg) echo "ffmpeg           - required for live view, trigger zones and clip recording" ;;
    node)   echo "Node.js 22+      - only for Apple HomeKit support; skippable" ;;
    ollama) echo "Ollama           - local AI vision. Skippable if you'll use a cloud model instead" ;;
  esac
}

if [[ ${#missing[@]} -gt 0 ]]; then
  echo "The following are not installed:"
  for dep in "${missing[@]}"; do echo "  - $(describe_dependency "$dep")"; done
  echo

  if [[ "${ASSUME_YES:-0}" == "1" ]]; then
    reply=y
  elif [[ ! -t 0 ]]; then
    # No terminal to prompt on, and no explicit consent - don't silently change the machine.
    echo "Not running interactively. Re-run with ASSUME_YES=1 to install these automatically," >&2
    echo "or install them yourself and run this again." >&2
    exit 1
  else
    read -r -p "Install them now? This uses sudo and changes system packages. [y/N] " reply
  fi

  if [[ "$reply" =~ ^[Yy]$ ]]; then
    apt_packages=()
    for dep in "${missing[@]}"; do
      case "$dep" in
        dotnet) apt_packages+=("dotnet-sdk-10.0") ;;
        ffmpeg) apt_packages+=("ffmpeg") ;;
      esac
    done

    if [[ ${#apt_packages[@]} -gt 0 ]]; then
      echo "==> Installing: ${apt_packages[*]}"
      sudo apt-get update
      sudo apt-get install -y "${apt_packages[@]}"
    fi

    # Node comes from NodeSource rather than apt - distro packages are often far too old for
    # the HomeKit library, which needs 22+.
    if [[ " ${missing[*]} " == *" node "* ]]; then
      echo "==> Installing Node.js LTS (NodeSource)"
      curl -fsSL https://deb.nodesource.com/setup_lts.x | sudo -E bash -
      sudo apt-get install -y nodejs
    fi

    if [[ " ${missing[*]} " == *" ollama "* ]]; then
      echo "==> Installing Ollama"
      curl -fsSL https://ollama.com/install.sh | sh
    fi
  else
    echo "Skipping dependency install."
  fi
fi

# .NET is the one hard requirement - without it there's nothing to build.
if ! command -v dotnet >/dev/null 2>&1; then
  echo "dotnet is still not available. Install the .NET 10 SDK and run this again." >&2
  exit 1
fi
DOTNET_PATH=$(command -v dotnet)

# ---------------------------------------------------------------------------
# An ffmpeg that can't read cameras. NVIDIA's Jetson package repository ships its own ffmpeg and
# pins itself above Ubuntu's, so a plain `apt-get install ffmpeg` on a Jetson gets it - and it is
# built with --disable-network and without the segment muxer: it can't open an RTSP stream, and
# every trigger zone died on "Option not found" (the first Jetson install, 2026-12-02). Judged by
# what the binary can do rather than where it came from, so any other cut-down build is caught too.
# ---------------------------------------------------------------------------
ffmpeg_reads_cameras() {
  ffmpeg -hide_banner -protocols 2>/dev/null | grep -qE '^[[:space:]]*rtsp$' &&
    ffmpeg -hide_banner -muxers 2>/dev/null | grep -qE '^[[:space:]]*E[[:space:]]+segment[[:space:]]'
}

if command -v ffmpeg >/dev/null 2>&1 && ! ffmpeg_reads_cameras; then
  echo "The installed ffmpeg ($(command -v ffmpeg)) can't open network camera streams - it was built"
  echo "without RTSP support (NVIDIA's Jetson ffmpeg is). Live view still works through go2rtc, but"
  echo "trigger zones and clip recording need a full build."
  if command -v apt-get >/dev/null 2>&1 && apt-cache madison ffmpeg 2>/dev/null | grep -qE 'ubuntu|debian'; then
    if [[ "${ASSUME_YES:-0}" == "1" ]]; then
      reply=y
    elif [[ ! -t 0 ]]; then
      reply=n
      echo "Not running interactively - re-run with ASSUME_YES=1 to switch ffmpeg automatically." >&2
    else
      read -r -p "Switch to your distribution's full ffmpeg (and keep it on updates)? [y/N] " reply
    fi
    if [[ "$reply" =~ ^[Yy]$ ]]; then
      echo "==> Installing the distribution's ffmpeg"
      # Above every other source (1001 also allows going down from NVIDIA's higher version number),
      # for ffmpeg only - NVIDIA's other packages stay exactly as they were.
      sudo tee /etc/apt/preferences.d/sentinelcore-ffmpeg >/dev/null <<'PIN'
# Written by Sentinel Core's installer. Sentinel Core needs an ffmpeg that can open RTSP camera
# streams; NVIDIA's Jetson ffmpeg is built without network support. Delete this file to undo.
Package: ffmpeg
Pin: release o=Ubuntu
Pin-Priority: 1001

Package: ffmpeg
Pin: release o=Debian
Pin-Priority: 1001
PIN
      sudo apt-get update && sudo apt-get install -y --allow-downgrades ffmpeg
      hash -r
    fi
  fi
  if ffmpeg_reads_cameras; then
    echo "    ffmpeg can read camera streams now"
  else
    echo "WARNING: ffmpeg still can't open RTSP camera streams - trigger zones and clip recording won't" >&2
    echo "         work until a full ffmpeg build is installed." >&2
  fi
fi

if ! command -v ffmpeg >/dev/null 2>&1; then
  echo "WARNING: ffmpeg is not installed. Live view, trigger zones and clip recording won't work." >&2
fi

if ! command -v ollama >/dev/null 2>&1; then
  echo "WARNING: Ollama is not installed. Either install it and run 'ollama pull gemma4:e2b-it-qat'," >&2
  echo "         or configure a cloud vision provider in the dashboard's setup wizard." >&2
else
  # Ollama runs llama.cpp's llama-server, whose RAM prompt cache defaults to 8 GB. Camera images
  # never hit it, so it grows ~400 MB per alert until a 16 GB box runs out of memory every few
  # hours (the media box, 2026-10). Ollama passes its environment to llama-server; this turns
  # the cache off. Same file as core/systemd/ollama-cache-ram.conf - see docs/DEPLOYMENT.md.
  if systemctl cat ollama.service >/dev/null 2>&1; then
    echo "==> Turning off Ollama's RAM prompt cache"
    sudo mkdir -p /etc/systemd/system/ollama.service.d
    printf '[Service]\nEnvironment="LLAMA_ARG_CACHE_RAM=0"\n' | sudo tee /etc/systemd/system/ollama.service.d/cache-ram.conf >/dev/null
    # Under 12 GB (an 8 GB Jetson Orin Nano, GPU sharing that memory): one model, one request at
    # a time, 8-bit KV cache. Same as release/dist-install-linux.sh.
    if (( $(awk '/^MemTotal:/ { print int($2 / 1024) }' /proc/meminfo) < 12288 )); then
      echo "==> Low-memory machine: limiting Ollama to one model and an 8-bit KV cache"
      printf '[Service]\nEnvironment="OLLAMA_MAX_LOADED_MODELS=1"\nEnvironment="OLLAMA_NUM_PARALLEL=1"\nEnvironment="OLLAMA_FLASH_ATTENTION=1"\nEnvironment="OLLAMA_KV_CACHE_TYPE=q8_0"\n' \
        | sudo tee /etc/systemd/system/ollama.service.d/sentinelcore-low-memory.conf >/dev/null
    fi
    sudo systemctl daemon-reload
    sudo systemctl restart ollama
  fi
  for _ in $(seq 30); do ollama list >/dev/null 2>&1 && break; sleep 1; done
  if ! ollama list 2>/dev/null | grep -q '^gemma4:e2b-it-qat'; then
    echo "==> Downloading the gemma4:e2b-it-qat vision model (about 4.3 GB)"
    ollama pull gemma4:e2b-it-qat || echo "WARNING: 'ollama pull gemma4:e2b-it-qat' failed - run it by hand before the first alert." >&2
  fi
fi

# Node is only needed for HomeKit. Missing Node is a skip, not a failure.
NODE_PATH=""
if command -v node >/dev/null 2>&1; then
  NODE_PATH=$(command -v node)
fi

echo "==> Installing from $INSTALL_DIR as user $APP_USER"

echo "==> Clearing stale build servers (works around an intermittent CLR crash seen here before)"
dotnet build-server shutdown >/dev/null 2>&1 || true

echo "==> Building (Release)"
dotnet build "$ROOT_DIR" -c Release

# appsettings.json is untracked live configuration (the dashboard writes every credential into
# it); a fresh clone has only the checked-in, secret-free appsettings.defaults.json. Create the
# live file before either service starts, because the dashboard reads it too. Never overwrite one.
if [[ ! -f "$INSTALL_DIR/SentinelCore/appsettings.json" ]]; then
  echo "==> Creating SentinelCore/appsettings.json from appsettings.defaults.json"
  cp "$INSTALL_DIR/SentinelCore/appsettings.defaults.json" "$INSTALL_DIR/SentinelCore/appsettings.json"
fi

if [[ "${SKIP_TESTS:-0}" != "1" ]]; then
  echo "==> Running tests"
  dotnet test "$ROOT_DIR" -c Release
else
  echo "==> Skipping tests (SKIP_TESTS=1)"
fi

if [[ -n "$NODE_PATH" ]]; then
  echo "==> Installing HomeKit sidecar dependencies"
  (cd "$ROOT_DIR/homekit-bridge" && npm install --omit=dev --no-audit --no-fund)
else
  echo "==> Skipping HomeKit sidecar (Node.js not found - install Node 22+ and re-run to add it)"
fi

install_unit() {
  local name=$1
  echo "==> Installing $name"
  sed -e "s|__DOTNET_PATH__|$DOTNET_PATH|g" \
      -e "s|__NODE_PATH__|$NODE_PATH|g" \
      -e "s|__APP_USER__|$APP_USER|g" \
      -e "s|__INSTALL_DIR__|$INSTALL_DIR|g" \
      -e "s|__MAIN_PORT__|$MAIN_PORT|g" \
      -e "s|__WEB_PORT__|$WEB_PORT|g" \
      "$ROOT_DIR/systemd/$name.service" | sudo tee "/etc/systemd/system/$name.service" >/dev/null
}

install_unit sentinelcore
install_unit sentinelcore-web
[[ -n "$NODE_PATH" ]] && install_unit sentinelcore-homekit

sudo systemctl daemon-reload
sudo systemctl enable --now sentinelcore
sudo systemctl enable --now sentinelcore-web
[[ -n "$NODE_PATH" ]] && sudo systemctl enable --now sentinelcore-homekit

sleep 3
echo
echo "==> Status"
systemctl --no-pager --lines=0 status sentinelcore sentinelcore-web 2>/dev/null | grep -E "●|Active:" || true
[[ -n "$NODE_PATH" ]] && (systemctl --no-pager --lines=0 status sentinelcore-homekit 2>/dev/null | grep -E "●|Active:" || true)

echo
echo "==> Health checks"
curl -s -o /dev/null -w "main app     ($MAIN_PORT): %{http_code}\n" "http://127.0.0.1:$MAIN_PORT/health/live" || echo "main app     ($MAIN_PORT): unreachable"
curl -s -o /dev/null -w "web dashboard($WEB_PORT): %{http_code}\n" "http://127.0.0.1:$WEB_PORT/api/health" || echo "web dashboard($WEB_PORT): unreachable"

cat <<NEXT

==> Done. Open the dashboard at http://<this-machine's-LAN-IP>:$WEB_PORT
    The setup wizard walks through the rest (API key, vision backend, cameras, notifications).

    Two things this script deliberately does NOT do, because they depend on your network:

    1. Firewall. These ports are LAN-only by design - never expose them to the internet:
         sudo ufw allow from <your-subnet>/24 to any port $MAIN_PORT proto tcp
         sudo ufw allow from <your-subnet>/24 to any port $WEB_PORT proto tcp
       Plus, only if you turn HomeKit on (iPhones connect to this port directly):
         sudo ufw allow from <your-subnet>/24 to any port 51826 proto tcp

    2. Passwordless restarts, so ./scripts/deploy.sh doesn't prompt each time.
       See docs/DEPLOYMENT.md, "Passwordless restarts".

    HTTPS is already on, at the same address on port 3443 - the app generated its own
    certificate on first startup, no setup needed. Browsers still show a warning until you
    trust that certificate's authority on each device; see docs/DEPLOYMENT.md 14a for the
    one-time steps per platform, or to point this at a real domain certificate instead.
NEXT
