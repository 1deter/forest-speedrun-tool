#!/bin/sh
# The forestclaude user's only command (authorized_keys forces it): a fixed,
# read-only list of checks for the project's tooling (session-start.py,
# watch-deploy.py, the bot queue). Anything else is refused. Installed and
# wired by claude-ops-setup.sh; runs as root through one sudoers line.
set -eu
DOCKER=/usr/bin/docker
CMD="${SSH_ORIGINAL_COMMAND:-}"
set -- $CMD
case "${1:-}" in
  ps)
    "$DOCKER" ps -a --filter name=forest --format '{{.Names}}: {{.Status}}' ;;
  inspect)
    case "${2:-}" in forest-site|forest-bot) ;; *) echo "refused: container" >&2; exit 2 ;; esac
    "$DOCKER" inspect -f '{{.State.StartedAt}} {{.State.Running}}' "$2" ;;
  logs)
    case "${2:-}" in forest-site|forest-bot) ;; *) echo "refused: container" >&2; exit 2 ;; esac
    N="${3:-200}"
    case "$N" in ''|*[!0-9]*) echo "refused: line count" >&2; exit 2 ;; esac
    [ "$N" -le 2000 ] || N=2000
    "$DOCKER" logs --tail "$N" "$2" 2>&1 ;;
  bot-queue)
    "$DOCKER" exec forest-bot dotnet /srv/current/forest-bot.dll queue ;;
  *)
    echo "refused: allowed are ps | inspect <forest-site|forest-bot> | logs <forest-site|forest-bot> [N] | bot-queue" >&2
    exit 2 ;;
esac
