#!/bin/bash
set -e

echo "================================================="
echo " AlpSoft Multi-Tenant WhatsApp Gateway Kurulumu  "
echo "================================================="

INSTALL_DIR="/root/app/whatsapp-gateway"
mkdir -p "$INSTALL_DIR"
cd "$INSTALL_DIR"

if ! command -v docker >/dev/null 2>&1; then
    echo "[!] Docker bulunamadi, kuruluyor..."
    curl -fsSL https://get.docker.com | sh
    systemctl enable docker
    systemctl start docker
fi

BASE_URL="https://raw.githubusercontent.com/alperngrpnr/alpsoftservistakip/main/server_deploy/whatsapp-gateway"
curl -sL "${BASE_URL}/docker-compose.yml" -o docker-compose.yml

docker compose up -d
echo ">>> Evolution API v2 (127.0.0.1:8080) baslatildi."
sleep 5
docker compose ps

echo "================================================="
echo " Kurulum Tamam! API sunucusu sadece localhost    "
echo " uzerinden (127.0.0.1:8080) erisime aciktir.     "
echo "================================================="
