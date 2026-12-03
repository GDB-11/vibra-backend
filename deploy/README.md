# Despliegue en el VPS de Hetzner

La API queda en <https://vibra-api.rxlink.xyz>. El servidor se comparte con Sprintmodus, que corre en k3s: su Traefik ocupa los puertos 80 y 443. Vibra corre aparte, con Podman sin root.

```
cliente ──443──▶ Traefik (k3s) ──▶ nodo:5080 ──▶ vibra-api (Podman) ──▶ vibra-postgres (Podman)
```

El audio y las portadas los sirve el Worker de Cloudflare. No se despliegan Valkey ni `Vibra.Worker`: todavía no se usan.

## 0. Comprobar el servidor (solo lectura)

```bash
head -3 /etc/os-release; uname -m; free -m; df -h /; swapon --show
sudo ss -ltnp | grep -E ':(80|443|5080)\b'; sudo ufw status verbose
sudo kubectl get nodes -o wide; sudo kubectl top node
sudo kubectl -n kube-system get svc traefik -o jsonpath='{.spec.externalTrafficPolicy}{"\n"}'
```

Se necesita Debian 13 x86_64, el puerto 5080 libre y al menos 900 MB en `available`. Si no hay memoria, amplía el servidor antes.

## 1. Imagen

GitHub Actions publica `ghcr.io/gdb-11/vibra-backend:sha-<7>` al integrar en `main`. El paquete es privado: crea un token clásico solo con `read:packages`.

## 2. DNS (Hostinger)

Registro `A`, nombre `vibra-api`, valor la IP pública del servidor, TTL 300. Sin `AAAA`. No toques los demás registros. Antes del paso 4 debe resolver:

```bash
curl -s 'https://dns.google/resolve?name=vibra-api.rxlink.xyz&type=A'
```

## 3. Servidor y primer arranque

Como administrador:

```bash
sudo apt update && sudo apt install -y podman podman-compose uidmap passt
sudo adduser --disabled-password --gecos "" vibra
sudo loginctl enable-linger vibra
sudo install -d -m 700 -o vibra -g vibra /home/vibra/.ssh
# añade tu clave pública a /home/vibra/.ssh/authorized_keys (propietario vibra, modo 600)
sudo ufw allow from 10.42.0.0/16 to any port 5080 proto tcp    # solo los pods de k3s
```

No abras el 5080 a nadie más.

Desde tu equipo, en la raíz de `vibra-backend`:

```bash
ssh vibra@<ip> 'mkdir -p vibra'
scp -r deploy/. ../vibra-db/seeds/0001_the_new_abnormal.sql vibra@<ip>:vibra/
```

Como `vibra` (entra por SSH, no con `su`):

```bash
cd ~/vibra && cp .env.example .env && chmod 600 .env
nano .env        # rellena todo menos Streaming__SigningKey y borra esa línea
```

Copia la clave de streaming desde tu equipo sin mostrarla:

```bash
dotnet user-secrets list --project src/Vibra.Api \
  | sed -n 's/^Streaming:SigningKey = /Streaming__SigningKey=/p' \
  | ssh vibra@<ip> 'cat >> vibra/.env'
```

De vuelta en el servidor:

```bash
podman login ghcr.io -u GDB-11 --authfile ~/.config/containers/auth.json
podman-compose up -d
podman logs -f vibra-api          # aplica las migraciones al arrancar; Ctrl+C para salir
curl -i -H 'Host: vibra-api.rxlink.xyz' http://localhost:5080/v1/me     # 401
podman exec -i vibra-postgres psql -U vibra -d VibraDB -v ON_ERROR_STOP=1 < 0001_the_new_abnormal.sql    # una sola vez
systemctl --user enable --now podman-restart.service
mkdir -p ~/.config/systemd/user && cp systemd/* ~/.config/systemd/user/
systemctl --user daemon-reload && systemctl --user enable --now vibra-backup.timer
./backup.sh
```

## 4. HTTPS (administrador)

1. **IP real del cliente.** Si el paso 0 mostró `Cluster`, Traefik ve una IP interna y todos compartirían el mismo límite. Añade a `valuesContent` en `k8s/traefik-config.yaml` del repositorio de Sprintmodus que usa el servidor (y en su gemelo), o su `deploy.sh` lo deshará:

   ```yaml
   service:
     spec:
       externalTrafficPolicy: Local
   ```

   Aplícalo con ese `deploy.sh`. Traefik se reinicia: corte breve de Sprintmodus. Comprueba `https://sprintmodus.com`.
2. Crear la ruta:

   ```bash
   cd /home/vibra/vibra/k8s
   sed "s/__NODE_IP__/<INTERNAL-IP del nodo>/" vibra-edge.yaml | sudo kubectl apply -f -
   sudo kubectl -n kube-system logs deploy/traefik --since=3m | grep -iE 'acme|certificate'
   ```

## 5. Verificar desde fuera

```bash
curl -i https://vibra-api.rxlink.xyz/v1/me      # 401 con certificado válido
curl -I http://vibra-api.rxlink.xyz/v1/me       # redirige a https
curl -m 5 http://<ip>:5080/                     # DEBE fallar
curl -I https://sprintmodus.com                 # 200
```

Registra una cuenta, lista pistas, pide `/v1/tracks/{id}/stream` y descarga la URL con `Range: bytes=0-99` (206), sin pegarla en ningún sitio. Con más de 20 intentos de inicio de sesión en un minuto debe responder 429; desde otra red (datos móviles), no. Reinicia el servidor una vez y comprueba que todo vuelve solo.

## 6. Cerrar el registro

Hasta que exista Billing, **cualquier cuenta escucha las pistas completas**. Cuando hayas creado las tuyas:

```bash
sudo kubectl apply -f close-registration.yaml
for p in v1/auth/register V1/AUTH/REGISTER v1/auth/register/ v1/auth/%72egister; do
  curl -s -o /dev/null -w "$p -> %{http_code}\n" -X POST -H 'Content-Type: application/json' -d '{}' "https://vibra-api.rxlink.xyz/$p"
done                                            # todas 403; un 400 significa que el bloqueo se puede saltar
```

## 7. Operación

- **Actualizar:** `./backup.sh`, cambia `VIBRA_TAG` en `.env`, `podman-compose pull && podman-compose up -d`.
- **Volver atrás:** la etiqueta anterior. Las migraciones no se deshacen.
- **Registros:** `podman logs -f vibra-api`.
- **Nunca** `podman-compose down -v`: borra la base de datos.
- Las copias están en el mismo disco: descárgalas de vez en cuando o usa instantáneas de Hetzner.
- El dominio `rxlink.xyz` caduca en junio de 2027. Cambiarlo implica el DNS, `AllowedHosts` (`compose.yaml`), el host de los Ingress y el ajuste `VIBRA_API_BASE_URL` de iOS.
