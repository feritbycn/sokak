#!/bin/bash
# Street Kings online sunucusunu kurar ya da günceller (Ubuntu/Debian, root).
#   sudo bash kur.sh              -> adres: IP'niz.sslip.io (alan adı gerekmez)
#   sudo bash kur.sh oyun.site.com -> kendi alan adınız
# Kendi Node'unu /opt/streetkings içine koyar; sunucudaki diğer programlara dokunmaz.
set -euo pipefail
HAM=https://raw.githubusercontent.com/feritbycn/sokak/main/oyun/sunucu
D=/opt/streetkings; dur() { echo "HATA: $1" >&2; exit 1; }
[ "$(id -u)" = 0 ] || dur "root gerekli: sudo bash kur.sh"
command -v apt-get >/dev/null || dur "Bu betik yalnızca Ubuntu/Debian içindir."
ALAN=${1:-}; if [ -z "$ALAN" ]; then IP=$(curl -4fsS https://api.ipify.org) || dur "Sunucunun IP adresi bulunamadı."; ALAN="${IP//./-}.sslip.io"; fi
for p in 80 443; do S=$(ss -ltnpH "sport = :$p" || true); if [ -n "$S" ] && ! grep -q caddy <<<"$S"; then dur "$p portunu başka bir program kullanıyor: $(grep -o '"[^"]*"' <<<"$S" | head -1). Ona dokunmadım. Sunucuyu elle ekleyin: wss isteklerini 127.0.0.1:8787 adresine yönlendirin (README)."; fi; done
if ss -ltnH 'sport = :8787' | grep -q . && ! systemctl is-active -q streetkings; then dur "8787 portu dolu."; fi
apt-get update -qq; apt-get install -y -qq curl ca-certificates gnupg xz-utils >/dev/null
mkdir -p $D
if [ ! -x $D/node/bin/node ]; then
  case $(uname -m) in x86_64) A=x64;; aarch64) A=arm64;; *) dur "Desteklenmeyen işlemci";; esac
  T=$(mktemp -d); N=https://nodejs.org/dist/latest-v22.x; curl -fsS $N/SHASUMS256.txt -o $T/s; F=$(awk "/linux-$A.tar.xz\$/{print \$2}" $T/s); curl -fsS $N/$F -o $T/$F; (cd $T && grep " $F\$" s | sha256sum -c - >/dev/null) || dur "Node dosyası bozuk indi."; mkdir -p $D/node; tar -xJf $T/$F -C $D/node --strip-components=1; rm -rf "$T"
fi
B=$(cd "$(dirname "${BASH_SOURCE[0]:-.}")" && pwd)
if [ -f "$B/sunucu.cjs" ]; then cp "$B/sunucu.cjs" $D/sunucu.cjs; else curl -fsS $HAM/sunucu.cjs -o $D/sunucu.cjs.yeni && mv $D/sunucu.cjs.yeni $D/sunucu.cjs; fi
chmod 644 $D/sunucu.cjs
cat > /etc/systemd/system/streetkings.service <<U
[Unit]
Description=Street Kings online sunucusu
After=network.target
[Service]
ExecStart=$D/node/bin/node $D/sunucu.cjs
Environment=PORT=8787 HOST=127.0.0.1 VERI=/var/lib/streetkings
DynamicUser=yes
StateDirectory=streetkings
Restart=always
RestartSec=2
NoNewPrivileges=yes
ProtectSystem=strict
ProtectHome=yes
PrivateTmp=yes
MemoryMax=400M
[Install]
WantedBy=multi-user.target
U
systemctl daemon-reload; systemctl enable -q streetkings; systemctl restart streetkings
if ! command -v caddy >/dev/null; then
  curl -fsSL https://dl.cloudsmith.io/public/caddy/stable/gpg.key | gpg --dearmor --yes -o /usr/share/keyrings/caddy-stable-archive-keyring.gpg
  curl -fsSL https://dl.cloudsmith.io/public/caddy/stable/debian.deb.txt -o /etc/apt/sources.list.d/caddy-stable.list; chmod o+r /usr/share/keyrings/caddy-stable-archive-keyring.gpg /etc/apt/sources.list.d/caddy-stable.list
  apt-get update -qq; apt-get install -y -qq caddy >/dev/null
fi
printf '%s {\n\treverse_proxy 127.0.0.1:8787\n}\n' "$ALAN" > /etc/caddy/streetkings.caddy
grep -q 'import /etc/caddy/streetkings.caddy' /etc/caddy/Caddyfile || printf '\nimport /etc/caddy/streetkings.caddy\n' >> /etc/caddy/Caddyfile
caddy validate --config /etc/caddy/Caddyfile --adapter caddyfile >/dev/null 2>&1 || dur "Caddy ayarı geçersiz: caddy validate --config /etc/caddy/Caddyfile"
systemctl enable -q caddy; systemctl reload-or-restart caddy
if command -v ufw >/dev/null && ufw status | grep -q 'Status: active'; then ufw allow 80/tcp >/dev/null; ufw allow 443/tcp >/dev/null; fi
K=""; [ "$ALAN" = localhost ] && K=-k
for i in $(seq 1 30); do if curl -fsS $K "https://$ALAN/saglik" 2>/dev/null; then echo; echo "HAZIR. Oyunun sunucu adresi: wss://$ALAN"; exit 0; fi; sleep 2; done
dur "Sunucu çalışıyor ama https://$ALAN dışarıdan açılmadı. VPS panelinde 80 ve 443 portlarını açın, sonra betiği yeniden çalıştırın."
