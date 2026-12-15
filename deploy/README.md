# Guía de despliegue en el VPS

La API queda en <https://vibra-api.rxlink.xyz>. Esta guía cubre la instalación desde cero (pasos 0 a 8), la publicación de versiones nuevas, la operación diaria y los problemas habituales.

- `<ip>` es la IP pública del servidor.
- **`[PC]`** se ejecuta en tu equipo, en la raíz de `vibra-backend`.
- **`[deploy]`** se ejecuta en el servidor como el administrador `deploy` (tiene `sudo` sin contraseña).
- **`[vibra]`** se ejecuta en el servidor como `vibra`, el usuario sin privilegios que corre la aplicación. No tiene contraseña ni `sudo`.

### Clave SSH

SSH solo prueba por sí mismo las claves con nombre estándar (`~/.ssh/id_ed25519`, por ejemplo). Si la del servidor tiene otro nombre (como `~/.ssh/hetzner_sprintmodus`), `ssh` y `scp` responden `Permission denied (publickey)`. Pásala con `-i ~/.ssh/<clave>` o, mejor, declárala una vez en `~/.ssh/config` `[PC]`:

```
Host <ip>
    IdentityFile ~/.ssh/<clave>
    IdentitiesOnly yes
```

Después ejecuta `chmod 600 ~/.ssh/config`. Los comandos de esta guía suponen que lo has hecho. `IdentitiesOnly` evita que SSH ofrezca otras claves y sume intentos fallidos.

Entra siempre por SSH con el usuario que toque (`ssh vibra@<ip>`), no con `su`: los servicios de usuario necesitan una sesión real. El acceso de `root` por SSH está desactivado. Varios intentos fallidos seguidos pueden hacer que `fail2ban` bloquee tu IP.

## Cómo encaja todo

```
cliente ──443──▶ Traefik (k3s, TLS) ──▶ nodo:5080 ──▶ vibra-api (Podman) ──▶ vibra-postgres (Podman)
   └────────────────── audio y portadas ──▶ Worker de Cloudflare ──▶ R2
```

| Pieza | Qué hace | Por qué así |
|---|---|---|
| Traefik de k3s | Recibe los puertos 80 y 443, pone el certificado y reenvía | El servidor se comparte con Sprintmodus y su Traefik ya ocupa esos puertos |
| `vibra-api` | La API, en un contenedor de Podman sin root | Si la comprometen, el atacante queda en un usuario sin privilegios |
| `vibra-postgres` | La base de datos, sin puertos publicados | Solo la API puede hablar con ella |
| Worker y R2 | Sirven audio y portadas con URL firmadas | Los bytes de audio nunca pasan por la API |
| GitHub Actions y GHCR | Prueban, construyen y guardan la imagen | El servidor no compila nada: tiene poca memoria |

No se despliega Valkey: todavía no se usa. El worker de ingesta es opcional (ver [Ingesta de audio](#ingesta-de-audio)).

**Es un entorno de desarrollo y no hay copias de seguridad**, por decisión: romperlo es aceptable. Si se pierde el disco o el volumen `postgres-data`, se pierden las cuentas y los datos. El catálogo y los planes se recrean con las [semillas](#semillas). `backup.sh` y `systemd/` quedan en la carpeta, pero no se instalan.

---

## Instalación desde cero

### 0. Comprobar el servidor

`[deploy]` Solo lee; no cambia nada.

```bash
head -3 /etc/os-release; uname -m; free -m; df -h /; /usr/sbin/swapon --show
sudo ss -ltnp | grep -E ':(80|443|5080)\b'; sudo ufw status verbose
sudo kubectl get nodes -o wide
sudo kubectl -n kube-system get svc traefik -o jsonpath='{.spec.externalTrafficPolicy}{"\n"}'
```

| Comprobación | Qué se espera |
|---|---|
| Sistema | Debian 13, `x86_64` (la imagen se construye para esa arquitectura) |
| Memoria | Unos 500 MB en `available` y swap activa. En reposo, Vibra usa unos 100 MB; sus límites suman 640 MB |
| Puerto 5080 | Libre |
| `ufw` | Activo, con entrada denegada salvo 22, 80 y 443 |
| `INTERNAL-IP` del nodo | Apúntala: es `<ip-del-nodo>` en el paso 6 |
| `externalTrafficPolicy` | Si es `Cluster`, haz el paso 6.1 |

Con 4 GB compartidos el margen es pequeño. Si el servidor empieza a usar mucha swap, la solución es ampliarlo.

### 1. Publicar la imagen

Al integrar en `main`, el flujo `.github/workflows/publish.yml` ejecuta las pruebas y, solo si pasan, publica `ghcr.io/gdb-11/vibra-backend:sha-<7>`, donde `<7>` son los primeros siete caracteres del commit.

Comprueba en la pestaña **Actions** de GitHub que la ejecución está en verde y copia la etiqueta del resumen. Una etiqueta por commit permite saber qué código corre y volver a una versión anterior.

El paquete se puede descargar sin credenciales. Si lo haces privado, `[vibra]` necesitará un token clásico solo con `read:packages`:

```bash
podman login ghcr.io -u <usuario-de-github> --authfile ~/.config/containers/auth.json
```

### 2. DNS

En Hostinger (hPanel → `rxlink.xyz` → DNS) crea un registro `A`: nombre `vibra-api`, valor `<ip>`, TTL 300. No añadas `AAAA` ni toques los demás registros.

```bash
curl -s 'https://dns.google/resolve?name=vibra-api.rxlink.xyz&type=A'    # [PC]
```

Debe devolver `<ip>` **antes del paso 6**: Let's Encrypt comprueba el dominio por HTTP y limita los intentos fallidos.

### 3. Preparar el servidor

`[deploy]`

```bash
sudo apt update && sudo apt install -y podman podman-compose uidmap passt
```

`podman` ejecuta los contenedores; `podman-compose` lee `compose.yaml`; `uidmap` y `passt` permiten usuarios y red sin root.

```bash
sudo adduser --disabled-password --gecos "" vibra
sudo loginctl enable-linger vibra
```

El primero crea el usuario de la aplicación, sin contraseña. El segundo mantiene sus procesos al cerrar la sesión y los arranca con el servidor; sin él, la API se apagaría al desconectarte.

Da acceso por SSH a `vibra` copiando la misma clave pública autorizada para `deploy`:

```bash
sudo install -d -m 700 -o vibra -g vibra /home/vibra/.ssh
sudo install -m 600 -o vibra -g vibra ~/.ssh/authorized_keys /home/vibra/.ssh/authorized_keys
```

```bash
sudo ufw allow from 10.42.0.0/16 to any port 5080 proto tcp
```

Solo los pods de k3s (`10.42.0.0/16`), es decir, Traefik, pueden llegar a la API. **No abras el 5080 a nadie más**: se saltaría el TLS y permitiría falsificar la IP del cliente.

### 4. Archivos y secretos

`[PC]` Copia la configuración y las semillas:

```bash
ssh vibra@<ip> 'mkdir -p vibra'
scp -r deploy/. ../vibra-db/seeds/*.sql vibra@<ip>:vibra/
```

`[vibra]` Crea el `.env`, legible solo por ese usuario:

```bash
cd ~/vibra && cp .env.example .env && chmod 600 .env
nano .env
```

| Variable | Valor |
|---|---|
| `VIBRA_TAG` | La etiqueta del paso 1 |
| `POSTGRES_PASSWORD` | `openssl rand -hex 32`. Solo hexadecimal: va dentro de la cadena de conexión |
| `Jwt__SigningKey` | `openssl rand -base64 48`. Nueva, distinta de la de desarrollo |
| `Streaming__SigningKey` | Borra la línea; se añade abajo |
| `Streaming__CdnBaseUrl` e `Images__BaseUrl` | La URL del Worker, sin barra final |
| `Billing__DemoMode` | `true` para registrar transacciones de StoreKit; ver el paso 8 |

`[PC]` La clave de streaming debe ser **la misma** que la del Worker. Así se copia sin mostrarla:

```bash
dotnet user-secrets list --project src/Vibra.Api \
  | sed -n 's/^Streaming:SigningKey = /Streaming__SigningKey=/p' \
  | ssh vibra@<ip> 'cat >> vibra/.env'
```

Guarda una copia del `.env` en tu gestor de contraseñas. Nunca lo versiones ni lo pegues en un chat. `POSTGRES_PASSWORD` solo se aplica al crear la base: cambiarla después en el `.env` no cambia la de PostgreSQL.

### 5. Primer arranque

`[vibra]`

```bash
cd ~/vibra
podman-compose up -d
podman logs -f vibra-api        # Ctrl+C para dejar de mirar
```

`up -d` descarga las imágenes, crea la red y el volumen, arranca PostgreSQL, espera a que esté sano y arranca la API. La API aplica las migraciones al arrancar; si una falla, no arranca. Los avisos sobre `DataProtection-Keys` no afectan: las sesiones usan JWT.

```bash
curl -i -H 'Host: vibra-api.rxlink.xyz' http://localhost:5080/v1/me     # 401
```

Un `401` es correcto: la API responde y exige sesión. La cabecera `Host` hace falta porque la API solo acepta su nombre público (`AllowedHosts`).

Carga las [semillas](#semillas), en orden y **una sola vez** cada una:

```bash
cd ~/vibra
for f in 0001_the_new_abnormal.sql 0002_plans.sql; do
  podman exec -i vibra-postgres psql -U vibra -d VibraDB -v ON_ERROR_STOP=1 < "$f" || break
done
```

Activa el arranque automático tras un reinicio y comprueba la política y los límites de memoria:

```bash
systemctl --user enable --now podman-restart.service
podman inspect -f '{{.Name}} {{.HostConfig.RestartPolicy.Name}} {{.HostConfig.Memory}}' vibra-api vibra-postgres
```

Los dos deben mostrar `always` y un límite distinto de 0.

### 6. HTTPS

#### 6.1 Conservar la IP real del cliente

Con `externalTrafficPolicy: Cluster`, Traefik ve una IP interna y todos los usuarios compartirían el mismo límite de peticiones. `Local` conserva la IP original. La API solo confía en `X-Forwarded-For` cuando llega desde la red interna (`Proxy__TrustedNetworks__0`).

Este cambio afecta al Traefik que también usa Sprintmodus. `[deploy]`

```bash
sudo KUBE_EDITOR=nano kubectl -n kube-system edit helmchartconfig traefik
```

Dentro de `valuesContent`, al mismo nivel que `additionalArguments:`, con espacios y sin tabuladores:

```yaml
service:
  spec:
    externalTrafficPolicy: Local
```

```bash
sudo kubectl -n kube-system get svc traefik -o jsonpath='{.spec.externalTrafficPolicy}{"\n"}'   # Local
curl -I https://sprintmodus.com                                                                # 200
```

**Hazlo permanente:** añade esas líneas a `k8s/traefik-config.yaml` en `sprintmodus-deploy` y `sprintmodus-infrastructure`. Si no, el `deploy.sh` de Sprintmodus deshará el cambio.

#### 6.2 Crear la ruta pública

`k8s/vibra-edge.yaml` crea el espacio de nombres `vibra`, un servicio que apunta fuera del clúster (al puerto 5080 del nodo), la redirección a HTTPS, HSTS, un límite general por IP y las dos entradas. Al crearlas, Traefik pide el certificado.

`[PC]` El manifiesto se envía desde tu equipo. No apliques con `sudo` archivos guardados en `/home/vibra`: quien controlara ese usuario podría cambiarlos y ganar control del clúster.

```bash
sed "s/__NODE_IP__/<ip-del-nodo>/" deploy/k8s/vibra-edge.yaml | ssh deploy@<ip> 'sudo kubectl apply -f -'
```

`[deploy]` Un minuto después:

```bash
sudo kubectl -n kube-system logs deploy/traefik --since=3m | grep -iE 'acme|certificate|error'
```

Debe aparecer `Server responded with a certificate`. Si falla, revisa el DNS y lee el error. **No reapliques ni reinicies Traefik una y otra vez**: Let's Encrypt limita los intentos.

### 7. Verificar

`[PC]`

```bash
curl -i https://vibra-api.rxlink.xyz/v1/me      # 401 con certificado válido
curl -I http://vibra-api.rxlink.xyz/v1/me       # 301 a https
curl -m 5 http://<ip>:5080/                     # DEBE fallar por tiempo de espera
curl -I https://sprintmodus.com                 # 200
```

Después comprueba el recorrido completo: registra una cuenta, inicia sesión, lista `/v1/tracks`, pide `/v1/tracks/{id}/stream` y descarga la URL devuelta con `Range: bytes=0-99`. Debe responder `206`. No pegues la URL firmada ni los tokens en ningún sitio.

Límite de inicio de sesión:

```bash
for i in $(seq 25); do
  curl -s -o /dev/null -w '%{http_code}\n' -H 'Content-Type: application/json' \
    -d '{"email":"nadie@example.com","password":"incorrecta"}' https://vibra-api.rxlink.xyz/v1/auth/login
done | sort | uniq -c       # unas 20 veces 401 y el resto 429
```

Mientras tu red recibe `429`, otra red (datos móviles) debe seguir recibiendo `401`. Si también recibe `429`, la IP real no está llegando: revisa el paso 6.1.

Conviene reiniciar el servidor una vez (`sudo reboot`, también corta Sprintmodus) y comprobar que ambas aplicaciones vuelven solas.

### 8. Cerrar el registro

Con `Billing__DemoMode=true`, **cualquier cuenta puede darse acceso a las pistas completas** enviando una transacción inventada. Crea las cuentas que necesites y ciérralo enseguida. `[PC]`

```bash
ssh deploy@<ip> 'sudo kubectl apply -f -' < deploy/k8s/close-registration.yaml
for p in v1/auth/register V1/AUTH/REGISTER v1/auth/register/ v1/auth/%72egister; do
  curl -s -o /dev/null -w "$p -> %{http_code}\n" -X POST -H 'Content-Type: application/json' -d '{}' "https://vibra-api.rxlink.xyz/$p"
done
```

Todas deben responder `403`. Un `400` significa que esa variante se salta el bloqueo. Para reabrir el registro, `[deploy]`:

```bash
sudo kubectl -n vibra delete ingressroute/close-registration middleware/deny-all
```

### Conectar un Mac

En `vibra-ios`, con una compilación Debug, cambia el ajuste `VIBRA_API_BASE_URL` en Xcode → Build Settings, o:

```bash
xcodebuild -scheme Vibra -destination 'platform=iOS Simulator,name=<simulador>' -skipPackagePluginValidation \
  VIBRA_API_BASE_URL=https://vibra-api.rxlink.xyz build
```

---

## Ingesta de audio

Opcional. El worker (`vibra-worker`) valida los FLAC que sube un administrador, genera su vista previa de 30 s, registra el audio y publica la pista. Sin configurarlo, la API funciona igual y los endpoints `/v1/ingest-jobs` responden 403.

1. `[PC]` En Cloudflare, crea un token de API de R2 con permiso **Object Read & Write** solo sobre el bucket `vibra-music`. Anota el identificador de clave, la clave secreta y la URL S3 de la cuenta.
2. `[vibra]` Completa en `~/vibra/.env` las variables `ObjectStorage__*` y `Admin__UserCodes__0` (el `id` que devuelve `GET /v1/me` con tu cuenta). No pegues las claves en chats ni las versiones.
3. `[PC]` Copia el `compose.yaml` nuevo: `scp deploy/compose.yaml vibra@<ip>:vibra/`
4. `[vibra]` Arranca con el perfil `ingest`:

   ```bash
   cd ~/vibra
   podman pull ghcr.io/gdb-11/vibra-backend-worker:<VIBRA_TAG>
   podman-compose --profile ingest up -d
   podman logs vibra-worker        # "Worker de ingesta iniciado."
   ```

Con la ingesta activada, añade `--profile ingest` a los comandos `podman-compose up` y `down` de las secciones siguientes, y descarga también la imagen del worker al publicar una versión.

El paquete `vibra-backend-worker` de GHCR es nuevo: si la descarga responde `denied` o `unauthorized`, dale la misma visibilidad que al paquete `vibra-backend`.

## Publicar versiones nuevas

### Estrategia

```
rama ──▶ PR (pruebas) ──▶ main ──▶ imagen sha-<7> ──▶ despliegue manual ──▶ comprobación
```

| Decisión | Motivo |
|---|---|
| `main` siempre se puede desplegar | Todo entra por PR con las pruebas en verde |
| Se despliega una etiqueta concreta, nunca `latest` | Se sabe qué corre y se puede volver atrás |
| La publicación es automática; el despliegue, manual | El servidor se comparte y GitHub no necesita ninguna clave de acceso a él |
| Un corte breve en cada despliegue | Hay una sola instancia, y solo una debe migrar a la vez. Despliega cuando nadie esté usando la demo |

Si los despliegues llegan a ser frecuentes, el siguiente paso sería un trabajo de GitHub Actions con aprobación manual que entre por SSH con una clave exclusiva y limitada a ejecutar la actualización.

### Antes de integrar

1. `dotnet build` y `dotnet test`.
2. **Esquema:** escribe la migración nueva en `vibra-db`, ejecuta `./scripts/sync-db.sh` y sigue las reglas de abajo.
3. **Contrato:** si cambió un endpoint o un DTO, ejecuta `./scripts/export-openapi.sh` y abre la PR en `vibra-contracts`.
4. **Configuración:** una variable nueva se añade a `compose.yaml` y a `.env.example`.

### Compatibilidad

Las apps instaladas no se actualizan a la vez que la API.

- Dentro de `/v1`, solo cambios compatibles: endpoints nuevos, campos opcionales nuevos en las peticiones y campos nuevos en las respuestas.
- Quitar o renombrar un campo, cambiar su tipo, exigir uno nuevo o añadir un valor a un enumerado que el cliente no tolere rompe a los clientes. Eso va en `/v2` o se coordina con la app.
- La API rechaza campos desconocidos: **publica la API antes** que la versión de la app que envía un campo nuevo.

### Migraciones

Solo avanzan: volver a la imagen anterior no deshace el esquema, y no hay copia que restaurar. Por eso, usa dos versiones para cualquier cambio destructivo:

1. **Ampliar:** añade la columna o tabla nueva, opcional o con valor por defecto, sin quitar nada. El código anterior debe seguir funcionando.
2. **Contraer:** en una versión posterior, cuando la anterior ya no haga falta, elimina lo viejo.

Cada script se ejecuta en su propia transacción. Si falla el tercero de tres, los dos primeros quedan aplicados. Antes de integrar, prueba la migración sobre una base local con datos, no solo vacía.

### Despliegue rápido

Para una versión sin semillas nuevas ni cambios en `compose.yaml` o `k8s/` (si los hay, usa el procedimiento completo de abajo).

1. `[PC]` Calcula la etiqueta y confirma en la pestaña **Actions** que el commit está en verde:

   ```bash
   echo "sha-$(git rev-parse --short=7 origin/main)"
   ```

2. Entra como `vibra`: `ssh vibra@<ip>`. El prompt debe empezar por `vibra@`. **No** uses `deploy` ni `su`: las imágenes y los contenedores son de `vibra`.
3. `[vibra]` Despliega. Sustituye `sha-XXXXXXX` por la etiqueta real del paso 1; `sha-<7>` es un marcador y no se escribe tal cual.

   ```bash
   cd ~/vibra
   df -h / && podman images
   grep '^VIBRA_TAG=' .env                                  # apúntala: es tu vuelta atrás
   TAG=sha-XXXXXXX
   podman pull ghcr.io/gdb-11/vibra-backend:$TAG \
     && sed -i "s/^VIBRA_TAG=.*/VIBRA_TAG=$TAG/" .env \
     && podman-compose down && podman-compose up -d
   grep '^VIBRA_TAG=' .env                                  # comprueba que quedó la etiqueta real
   ```

   Si la descarga falla, no se toca el `.env` ni se para nada.

4. `[vibra]` Comprueba:

   ```bash
   podman ps
   podman inspect -f '{{.ImageName}}' vibra-api             # la etiqueta nueva
   podman logs --since 5m vibra-api                         # sin errores
   curl -s -o /dev/null -w '%{http_code}\n' -H 'Host: vibra-api.rxlink.xyz' http://localhost:5080/v1/me   # 401
   ```

5. Opcional: libera disco con `podman rmi ghcr.io/gdb-11/vibra-backend:<etiqueta-antigua>`. Conserva siempre la anterior hasta confirmar la nueva.

Si algo falla, ver [Volver atrás](#volver-atrás).

### Desplegar (procedimiento completo)

1. Espera a que Actions esté en verde y copia la etiqueta. Si hay una [semilla](#semillas) nueva, cópiala `[PC]`: `scp ../vibra-db/seeds/<archivo>.sql vibra@<ip>:vibra/`
2. Si cambió `compose.yaml`, cópialo `[PC]`: `scp deploy/compose.yaml vibra@<ip>:vibra/`
3. Si cambió `k8s/`, aplícalo como en los pasos 6.2 u 8.
4. `[vibra]` Añade al `.env` las variables nuevas, apunta la etiqueta actual y cambia a la nueva:

   ```bash
   cd ~/vibra
   df -h / && podman images                                 # espacio libre e imágenes guardadas
   grep '^VIBRA_TAG=' .env                                  # apúntala: es tu vuelta atrás
   TAG=sha-XXXXXXX           # sustituye por la etiqueta real
   podman pull ghcr.io/gdb-11/vibra-backend:$TAG \
     && sed -i "s/^VIBRA_TAG=.*/VIBRA_TAG=$TAG/" .env \
     && podman-compose down && podman-compose up -d
   ```

   Primero descarga la imagen, para que el corte sea corto. Si la descarga falla (etiqueta sin publicar o disco lleno), la orden termina ahí: el `.env` no cambia y la API sigue en marcha. No uses `podman-compose pull` para esto: no informa del fallo, así que se pararía la API sin tener la imagen nueva. `down` (sin `-v`) quita los contenedores y conserva los datos.

5. `[vibra]` Comprueba:

   ```bash
   podman ps                                                # los dos en marcha
   podman inspect -f '{{.ImageName}}' vibra-api             # la etiqueta nueva
   podman logs --since 5m vibra-api                         # sin errores
   curl -s -o /dev/null -w '%{http_code}\n' -H 'Host: vibra-api.rxlink.xyz' http://localhost:5080/v1/me   # 401
   ```

6. `[vibra]` Si copiaste una semilla nueva, cárgala ahora, con la API ya arrancada y las migraciones aplicadas (ver [Semillas](#semillas)).

7. `[PC]` Inicia sesión, reproduce una pista y prueba lo nuevo de la versión. Sin token, un endpoint protegido que existe responde `401` (por ejemplo, `curl -i https://vibra-api.rxlink.xyz/v1/plans`).

### Semillas

Están en `vibra-db/seeds/`. No son migraciones: ni la imagen las incluye ni la API las aplica. Cada una se carga a mano, **una sola vez**, después de que la API haya aplicado las migraciones.

| Archivo | Contenido | Para saber si ya está cargada |
|---|---|---|
| `0001_the_new_abnormal.sql` | Álbum de demostración (sus audios deben estar en R2; ver la cabecera del archivo) | `catalog."Album"` tiene filas |
| `0002_plans.sql` | Planes mensual y anual; sin ella, `/v1/plans` responde una lista vacía | `billing."Plan"` tiene filas |
| `0003_previews.sql` | Vistas previas de 30 s de The New Abnormal | Hay filas `Preview` de ese álbum |
| `0008_artist_images.sql` | Imágenes de The Strokes, The Beatles y Procol Harum. Necesita la versión de la API con `catalog."Artist"."ImageKey"` y las semillas `0001`, `0004` y `0005`; antes, sube las imágenes a R2 | Algún `catalog."Artist"` tiene `ImageKey` |
| `NNNN_<álbum>.sql` | Un álbum (artista, pistas y audios); lo genera `vibra-cdn-worker/scripts/nuevo-album.py` o `biblioteca.py`. Antes, sube el audio y las portadas a R2 | El título está en `catalog."Album"` |
| `NNNN_previews.sql` | Vistas previas de 30 s de los álbumes nuevos; la genera `vibra-cdn-worker/scripts/vistas-previas.py`. Va **después** de las semillas de sus álbumes y de subir los AAC a R2 | Las pistas del álbum tienen fila `Preview` |

El orden es el de los números. Una semilla de vistas previas necesita que sus pistas ya existan.

`[vibra]` Comprueba antes de cargar:

```bash
podman exec vibra-postgres psql -U vibra -d VibraDB \
  -c 'select (select count(*) from catalog."Album") as albumes, (select count(*) from billing."Plan") as planes, (select count(*) from streaming."AudioFile" where "Kind" = $$Preview$$) as previas'
```

Carga solo las que falten:

```bash
cd ~/vibra
podman exec -i vibra-postgres psql -U vibra -d VibraDB -v ON_ERROR_STOP=1 < <archivo>.sql
```

Cada semilla va en una transacción: si falla, no deja datos a medias.

Para varias a la vez, en orden y parando en el primer error (el usuario y la base están fijos en `compose.yaml`: `vibra` y `VibraDB`; **no** hay variables `POSTGRES_USER` ni `POSTGRES_DB` en el `.env`):

```bash
cd ~/vibra
for f in 0004_a_whiter_shade_of_pale 0005_magical_mystery_tour 0006_is_this_it 0007_previews; do
  echo "== $f"
  podman exec -i vibra-postgres psql -U vibra -d VibraDB -v ON_ERROR_STOP=1 < $f.sql || break
done
```

Un `INSERT 0 0` en la primera orden de un álbum es normal si su artista ya existe: la semilla lo reutiliza por nombre. Tras cargar, los totales de la comprobación anterior deben coincidir con lo esperado (con los siete archivos actuales: 4 álbumes, 32 pistas y 32 vistas previas).

### Volver atrás

`[vibra]` Repite el punto 4 con la etiqueta anterior. Funciona si las migraciones siguieron la regla de ampliar y contraer. Si el fallo está en una migración, corrige con un commit nuevo; un script ya aplicado no se edita ni se vuelve a ejecutar.

### Actualizar lo demás

- **Imagen base de .NET:** se renueva al construir. Publica con un commit nuevo; volver a lanzar el flujo sobre el mismo commit sobrescribe su etiqueta.
- **PostgreSQL:** una versión menor es cambiar la etiqueta en `compose.yaml`. Una versión mayor exige exportar e importar los datos: no la cambies sin planificarlo.
- **Sistema:** `[deploy]` `sudo apt update && sudo apt upgrade` de vez en cuando.

---

## Operación

| Tarea | `[vibra]` |
|---|---|
| Estado y memoria | `podman ps`, `podman stats --no-stream`, `free -m` |
| Registros | `podman logs -f vibra-api` |
| Reiniciar la API (sin releer el `.env`) | `podman restart vibra-api` |
| Aplicar cambios del `.env` | `podman-compose down && podman-compose up -d` |
| Espacio en disco | `df -h /`, `podman images` |
| Borrar una imagen antigua | `podman rmi <imagen:etiqueta>` (conserva la anterior) |

**Nunca** ejecutes `podman-compose down -v` ni `podman volume rm`: borran la base de datos.

El dominio `rxlink.xyz` caduca en junio de 2027. Cambiarlo implica el DNS, `AllowedHosts` (`compose.yaml`), el host en los dos archivos de `k8s/` y `VIBRA_API_BASE_URL` en iOS.

## Problemas habituales

| Síntoma | Causa probable |
|---|---|
| `Permission denied (publickey)` | SSH no está usando la [clave del servidor](#clave-ssh). No insistas: añade `-v` para ver qué claves ofrece |
| `cd: ~/vibra: No such file or directory`, `podman images` vacío o `no container with name or ID "vibra-api"` | Estás como `deploy`; la aplicación es del usuario `vibra`. Entra con `ssh vibra@<ip>` |
| La API no arranca tras cambiar la etiqueta | Se pegó el marcador `sha-<7>` en el `.env`. Revisa `grep '^VIBRA_TAG=' .env` |
| `podman pull` no encuentra la imagen (`manifest unknown`) | Actions no ha terminado o ha fallado, o la etiqueta está mal escrita |
| Una semilla falla por clave duplicada | Ya estaba cargada; no hay que hacer nada |
| `role "root" does not exist` al cargar una semilla | Se usó `$POSTGRES_USER`, que no existe en el `.env` del servidor y queda vacío. Usa `-U vibra -d VibraDB` |
| `No such file or directory` al cargar una semilla | No se copió al servidor o no estás en `~/vibra` |
| `/v1/plans` devuelve `items` vacío | Falta cargar `0002_plans.sql` |
| `sudo` pide contraseña | Estás como `vibra` o en tu equipo. Entra como `deploy` |
| `400` en el `curl` local a `/v1/me` | Falta la cabecera `Host` |
| `502` o `504` | La API está parada, o falta la regla de `ufw` del puerto 5080 |
| `404` en la URL pública | No se aplicó `vibra-edge.yaml` o el host no coincide |
| Certificado no válido | DNS sin propagar o fallo de Let's Encrypt: mira los registros de Traefik |
| La API se reinicia sin parar | `podman logs vibra-api`: variable que falta o migración fallida |
| `403` al descargar audio | `Streaming__SigningKey` distinta de la del Worker, o URL caducada |
| `429` para todos a la vez | La IP real no llega: paso 6.1 |
| La API no vuelve tras reiniciar | Falta `enable-linger` o `podman-restart.service` |
