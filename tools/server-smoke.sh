#!/usr/bin/env bash
# Чи працює щойно зібраний образ: запустити, дочекатися відповіді /health, прибрати за собою.
# bash tools/server-smoke.sh ОБРАЗ
set -eu
name="gymbooking-smoke-$$"
docker run -d --name "$name" -p 127.0.0.1:0:8080 \
  -e Auth__SigningKey="smoke-test-only-0123456789-abcdefghij" "$1" > /dev/null
trap 'docker rm -f "$name" > /dev/null' EXIT
address=$(docker port "$name" 8080/tcp | head -n 1)

for attempt in $(seq 1 30); do
  if curl -fsS "http://$address/health" 2> /dev/null; then
    echo " (спроба $attempt)"
    exit 0
  fi
  sleep 1
done

echo "Сервер не відповів за 30 секунд. Його журнал:"
docker logs "$name"
exit 1
