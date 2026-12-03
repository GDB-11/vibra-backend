#!/usr/bin/env bash
# Copia de seguridad de VibraDB. Conserva las 7 más recientes.
set -euo pipefail
umask 077

dir="${BACKUP_DIR:-$HOME/backups}"
mkdir -p "$dir"
file="$dir/vibra-$(date -u +%Y%m%dT%H%M%SZ).dump"

podman exec vibra-postgres pg_dump -U vibra -d VibraDB -Fc > "$file.partial"
# Solo se da por buena una copia que pg_restore puede leer.
podman exec -i vibra-postgres pg_restore --list < "$file.partial" > /dev/null
mv "$file.partial" "$file"

ls -1t "$dir"/vibra-*.dump | tail -n +8 | xargs -r rm --
echo "Copia creada: $file"
