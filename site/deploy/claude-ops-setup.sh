#!/bin/sh
# One-time: a locked-down `forestclaude` user for the tooling's read-only VPS
# checks (claude-ops.sh). Its key can run only claude-ops.sh - no shell, no
# forwarding, no pty. Run as the admin user, with the public key as argument:
#
#   sudo sh claude-ops-setup.sh "ssh-ed25519 AAAA... forest-claude@..."
#
# Safe to run again (replaces the key). To revoke: sudo userdel -r forestclaude
# and rm /etc/sudoers.d/forestclaude /usr/local/bin/claude-ops.
set -eu
KEY="${1:?public key}"
HERE="$(cd "$(dirname "$0")" && pwd)"
[ "$(id -u)" = 0 ] || { echo "run with sudo" >&2; exit 1; }
case "$KEY" in ssh-ed25519\ *) ;; *) echo "expected an ssh-ed25519 public key" >&2; exit 1 ;; esac

id forestclaude >/dev/null 2>&1 || useradd --system --create-home --shell /bin/sh forestclaude
install -m 755 -o root -g root "$HERE/claude-ops.sh" /usr/local/bin/claude-ops

cat > /etc/sudoers.d/forestclaude <<'EOF'
Defaults:forestclaude env_keep += "SSH_ORIGINAL_COMMAND"
forestclaude ALL=(root) NOPASSWD: /usr/local/bin/claude-ops
EOF
chmod 440 /etc/sudoers.d/forestclaude
visudo -cf /etc/sudoers.d/forestclaude

H="$(getent passwd forestclaude | cut -d: -f6)"
install -d -m 700 -o forestclaude -g forestclaude "$H/.ssh"
echo "command=\"sudo /usr/local/bin/claude-ops\",restrict $KEY" > "$H/.ssh/authorized_keys"
chown forestclaude:forestclaude "$H/.ssh/authorized_keys"
chmod 600 "$H/.ssh/authorized_keys"
# sshd lets only listed users in (AllowUsers lines add up).
if ! sshd -T 2>/dev/null | grep -qx 'allowusers forestclaude'; then
  echo 'AllowUsers forestclaude' > /etc/ssh/sshd_config.d/60-forestclaude.conf
  sshd -t && systemctl reload ssh
fi
echo "forestclaude ready"
