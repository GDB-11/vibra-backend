# Vibra Backend

API ASP.NET Core 11 de Vibra.

## Requisitos

- .NET SDK 11 **con el targeting pack de ASP.NET Core**. Sin él, la compilación falla con `NETSDK1226`. En Arch está en el AUR: `aspnet-targeting-pack-bin` (misma versión que `dotnet-sdk-bin`).
- Podman 5+. Las pruebas de integración usan Testcontainers.
- Python 3 (lo usa `export-openapi.sh`).

## Estructura

| Carpeta | Contenido |
|---|---|
| `src/Vibra.Api` | Host HTTP |
| `src/Vibra.Worker` | Worker de ingesta: valida los FLAC subidos, genera sus vistas previas y publica las pistas |
| `src/Modules/<Módulo>/` | Un proyecto por módulo, con las carpetas `Domain`, `Application`, `Infrastructure` y `Api` |
| `src/Shared/` | Contrato de errores, `FunctionalController` y `BaseDatabaseService` |
| `tests/` | Pruebas de arquitectura, de la base compartida, de las migraciones y de los módulos Identity y Catalog |

## Compilar y probar

```bash
dotnet build
dotnet test
dotnet run --project src/Vibra.Api     # http://localhost:5080
./scripts/export-openapi.sh            # genera artifacts/openapi/openapi.json (3.1.x)
```

Para probar la API, abre <http://localhost:5080/scalar> (documento en `/openapi/v1.json`). Solo existe en el entorno `Development`.

Testcontainers necesita el socket de Podman. Si no lo detecta:

```bash
systemctl --user enable --now podman.socket
echo "docker.host=unix://$XDG_RUNTIME_DIR/podman/podman.sock" >> ~/.testcontainers.properties
```

En Podman sin root, `exec` puede fallar en contenedores de Testcontainers (`crun: ... oom_score_adj: Permission denied`) y la espera por defecto no termina nunca. Usa una estrategia de espera que no dependa de `exec` (ver `PostgresFixture`).

## Base de datos y caché locales

El archivo de composición (PostgreSQL 18 + Valkey) vive en el repositorio `vibra-db`, carpeta `compose/`.

1. Requisitos: Podman con `podman compose`, .NET SDK 11.
2. Levantar los servicios (ver `vibra-db/README.md` para el `.env`):

   ```bash
   cd ../vibra-db/compose
   cp .env.example .env          # edita las contraseñas
   podman compose --env-file .env up -d
   ```

3. Registrar las cadenas de conexión como secretos de usuario (desde `src/Vibra.Api`; el proyecto ya tiene `UserSecretsId`):

   ```bash
   dotnet user-secrets set "ConnectionStrings:Postgres" "Host=localhost;Port=5432;Database=VibraDB;Username=vibra;Password=<POSTGRES_PASSWORD>"
   dotnet user-secrets set "ConnectionStrings:Valkey" "localhost:6379,password=<VALKEY_PASSWORD>"
   ```

4. Registrar la clave que firma los JWT (obligatoria: sin una de al menos 32 caracteres, la API no arranca). Genera una aleatoria:

   ```bash
   dotnet user-secrets set "Jwt:SigningKey" "$(openssl rand -base64 48)" --project src/Vibra.Api
   ```

   En despliegue, usa la variable de entorno `Jwt__SigningKey`. Cambiarla invalida los JWT emitidos; los tokens de renovación siguen sirviendo. `Jwt:Issuer` y `Jwt:Audience` están en `appsettings.json`. Ejecuta este comando desde la raíz del repositorio.

5. Detener: `podman compose --env-file .env down` (añade `-v` para borrar los datos).

Los secretos nunca se versionan; `appsettings*.json` no contiene credenciales.

## Autenticación (decisión 007)

| Endpoint | Éxito | Errores esperados |
|---|---|---|
| `POST /v1/auth/register` | 201 con tokens | 400, 409 (correo ya registrado) |
| `POST /v1/auth/login` | 200 con tokens | 400, 401 |
| `POST /v1/auth/refresh` | 200 con tokens nuevos | 400, 401 |
| `GET /v1/me` | 200 con la cuenta | 401, 500 |

`GET /v1/me` (`getCurrentUser`) requiere sesión y devuelve `{ "id", "email", "displayName" }`; `id` es `UserCode`. Responde 401 sin token, con un token no válido o caducado, o si la cuenta ya no existe. La respuesta no se guarda en caché.

Un 400 agrupa en `errors` todos los mensajes por campo (`body` si falla el cuerpo entero). Las reglas de fortaleza de la contraseña las aplica Identity y solo aparecen cuando el resto de los campos es válido.

```json
{
  "type": "urn:vibra:problem:validation",
  "title": "Solicitud no válida",
  "status": 400,
  "detail": "Revisa los campos indicados.",
  "errors": {
    "email": ["El correo no es válido."],
    "displayName": ["El nombre es obligatorio."]
  },
  "traceId": "..."
}
```

- La entrada es estricta: se rechazan los campos desconocidos o repetidos. El correo de una cuenta nueva necesita un dominio con punto.
- El JWT dura 15 minutos y su `sub` es `UserCode`. Se protege un endpoint con `[Authorize]`.
- Cada token de renovación sirve una vez y dura 30 días. Reutilizar uno revoca todos los de ese inicio de sesión. Solo se guarda su hash. El cliente no debe renovar en paralelo: si se pierde la respuesta, hay que iniciar sesión otra vez.
- Contraseña y bloqueo con los valores predeterminados de Identity: 6 caracteres como mínimo (con mayúscula, minúscula, número y símbolo; máximo 128) y bloqueo de 5 minutos tras 5 fallos.
- **Límite de solicitudes:** los endpoints de `/v1/auth` admiten 20 por minuto e IP (`RateLimiting:Auth:PermitLimit` y `WindowSeconds`); al superarlo responden 429 con `Retry-After`. Los contadores viven en memoria: valen para una sola instancia.
- **Detrás de un proxy:** indica sus redes en `Proxy:TrustedNetworks` (lista CIDR) para leer `X-Forwarded-For` y `X-Forwarded-Proto`. Sin ellas se ignoran las cabeceras.

## Catálogo

Todas las lecturas requieren sesión. Solo muestran las pistas `Ready`; un álbum necesita al menos una, y un artista, un álbum visible o un crédito en una pista `Ready`. Lo oculto responde 404.

| Endpoint | `operationId` | Orden |
|---|---|---|
| `GET /v1/artists` | `listArtists` | Nombre |
| `GET /v1/artists/{id}` | `getArtist` | |
| `GET /v1/artists/{id}/albums` | `listArtistAlbums` (artista principal) | Fecha de salida |
| `GET /v1/albums` | `listAlbums` | Título |
| `GET /v1/albums/{id}` | `getAlbum` | |
| `GET /v1/albums/{id}/tracks` | `listAlbumTracks` | Disco y número |
| `GET /v1/tracks` | `listTracks` | Título |
| `GET /v1/tracks/{id}` | `getTrack` | |

- **Paginación:** `limit` (1 a 50; 20 por defecto) y `cursor`. La respuesta es `{ "items": [...], "nextCursor": "..." }`; `nextCursor` es `null` en la última página. El cursor es opaco y solo sirve para la lista que lo devolvió.
- **Consulta estricta:** un valor no válido o un parámetro desconocido o repetido responde 400. Las rutas de detalle no admiten parámetros.
- **ETag:** cada respuesta 200 lleva uno. Con `If-None-Match` coincidente, la API responde 304. Ahorra transferencia, no consultas a la base.
- **Precios:** `priceCents`, `currency` y `storeProductId` (puede ser `null`).

### Búsqueda

`GET /v1/search?q=` (`search`) devuelve `{ "artists", "albums", "tracks" }`, cada grupo una página `{ items, nextCursor }` con los mismos elementos del catálogo, incluidos `isLocked` e imágenes. No distingue mayúsculas ni tildes (la `ñ` coincide con la `n`). Busca los artistas por nombre, y los álbumes y las pistas por título.

| Parámetro | Regla |
|---|---|
| `q` | Obligatorio, de 2 a 100 caracteres sin contar los espacios de los extremos |
| `limit` | Máximo por grupo: 1 a 20; 5 por defecto |
| `type` | `artist`, `album` o `track`: busca solo ese grupo y deja los otros vacíos |
| `cursor` | El `nextCursor` de un grupo; requiere su `type` |

Primero van las coincidencias exactas, después las que empiezan por el texto y después el resto. Con dos caracteres, los índices de trigramas no ayudan y la consulta recorre la tabla: aceptable con el catálogo de la demo.

### Portadas e imágenes de artista

`cover` es una lista de `{ width, url }` con la forma `{Images:BaseUrl}/covers/{CoverKey}/{width}.jpg`. Es `null` si el álbum no tiene portada o no está configurado `Images:BaseUrl`.

`image` sigue la misma forma con `{Images:BaseUrl}/artists/{ImageKey}/{width}.jpg`. Va en el artista dondequiera que aparezca (`/v1/artists`, `album.artist` y `track.artists`) y es `null` si el artista no tiene imagen o no está configurado `Images:BaseUrl`.

| Opción | Valor |
|---|---|
| `Images:BaseUrl` | URL https pública de la CDN de `vibra-images`. Sin valor por defecto |
| `Images:CoverWidths` | `300`, `600` y `800` por defecto. Se usan en portadas y en imágenes de artista |

**Limitación:** los anchos no se guardan por álbum ni por artista, así que todas las imágenes deben existir en los anchos configurados. La ingesta (Sprint 3) tendrá que resolver otros tamaños de origen.

## Reproducción

`GET /v1/tracks/{id}/stream` (`getTrackStream`) devuelve `{ "url", "expiresAt" }`: una URL firmada de corta duración al archivo completo de la pista, solo si el usuario tiene derecho a ella (ver [Derechos](#derechos)). Los bytes de audio nunca pasan por la API: el cliente los pide a la CDN.

- **Respuestas:** 200, 400 (cualquier parámetro de consulta), 401 (sin sesión válida o si la cuenta ya no existe), 403, 404 (`track-not-found` si la pista no existe o no está lista; `audio-not-available` si el usuario tiene derecho pero falta el archivo completo) y 500.
- **Sin derecho (403):** Problem Details `urn:vibra:problem:playback-locked` con `previewUrl`, una URL firmada a la vista previa AAC de 30 s con la misma vigencia. Si la pista no tiene vista previa, `previewUrl` se omite; nunca se concede el acceso porque falte un archivo.
- **Descargas:** `GET /v1/tracks/{id}/download` (`getTrackDownload`) devuelve `{ "url", "expiresAt", "availableUntil" }`. `availableUntil` es `null` si la pista o su álbum están comprados y el fin del periodo pagado si el acceso viene de la suscripción. Sin derecho responde `403` `urn:vibra:problem:download-locked`, sin vista previa. **Limitación conocida:** el archivo no está cifrado y la app comprueba la caducidad sin conexión con el reloj del dispositivo; no es DRM.
- **Formato de la URL:** `{Streaming:CdnBaseUrl}/{ruta}?exp={segundos Unix}&sig={firma}`, donde `ruta` es `tracks/{FileKey}.flac` o `previews/{FileKey}.m4a` (cada archivo con su propia clave). La firma es base64url (sin relleno) de `HMAC-SHA256(Streaming:SigningKey, "{ruta}\n{exp}")`. El Worker de la CDN debe recalcularla con la misma clave y rechazar con 403 las URL sin firma, alteradas o expiradas.
- **Registros:** nunca se registra una URL firmada completa.

| Opción | Valor |
|---|---|
| `Streaming:CdnBaseUrl` | URL https de la CDN, sin consulta. Obligatoria: la API no arranca sin ella |
| `Streaming:SigningKey` | Secreto de al menos 32 caracteres. Obligatorio. Usa `dotnet user-secrets set "Streaming:SigningKey" "$(openssl rand -base64 48)" --project src/Vibra.Api` o `Streaming__SigningKey` en despliegue |
| `Streaming:UrlLifetime` | Vigencia de la URL, entre 1 minuto y 1 hora. 15 minutos por defecto; debe superar la duración de la pista |

**Vistas previas:** la ingesta genera la de cada pista que procesa. Para las pistas cargadas con semillas se hacen a mano con `vibra-cdn-worker/scripts/vistas-previas.py`, que escribe su propia semilla.

**Limitaciones conocidas:** la URL firmada sigue sirviendo hasta que expira aunque el derecho termine antes. No se pide otra URL al expirar durante la reproducción: lo resuelve el cliente.

## Ingesta de audio

Un administrador sube un FLAC para una pista que ya existe y todavía no tiene audio. Necesita `ffmpeg` y `ffprobe` en el `PATH` del worker (y de las pruebas).

1. `POST /v1/ingest-jobs` (`createIngestJob`) con `{ "trackId" }` devuelve 201 con `uploadUrl`, una URL firmada de 15 minutos.
2. El archivo se sube directamente a R2, sin pasar por la API: `curl -T pista.flac -H 'Content-Type: audio/flac' "$UPLOAD_URL"`.
3. `POST /v1/ingest-jobs/{id}/complete` (`completeIngestUpload`) comprueba el archivo y deja el trabajo en cola.
4. El worker lo valida, genera la vista previa, sube una copia a `tracks/{FileKey}.flac` y la vista previa a `previews/{FileKey}.m4a`, registra los dos `AudioFile` y marca la pista `Ready`. Sin vista previa, la pista no se publica.
5. `GET /v1/ingest-jobs/{id}` (`getIngestJob`) devuelve `status` (`AwaitingUpload`, `Queued`, `Processing`, `Succeeded`, `Failed`) y `errorMessage`.

- **Errores:** 403 si la cuenta no es administradora; 404 `track-not-found` e `ingest-job-not-found`; 409 `track-already-has-audio`, `ingest-job-active`, `upload-missing`, `upload-too-large` e `ingest-job-failed`.
- **Validación:** el archivo debe ser un FLAC (no dentro de Ogg ni con una cabecera ID3 delante), con una sola pista de audio y la duración en la cabecera, y decodificarse entero sin errores.
- **Vista previa:** AAC estéreo de 128 kbps y 30 s como máximo, con fundidos. Empieza en el segundo 30 si la pista dura al menos un minuto; si no, al principio.
- **Reintentos:** un archivo no válido falla a la primera. Un fallo de infraestructura se reintenta hasta 3 veces, con un minuto de espera.

| Opción | Valor |
|---|---|
| `Admin:UserCodes` | Lista de `UserCode` administradores (el `id` de `GET /v1/me`). Vacía: nadie lo es |
| `ObjectStorage:ServiceUrl` | `https://<id-de-cuenta>.r2.cloudflarestorage.com` |
| `ObjectStorage:AccessKeyId` y `SecretAccessKey` | Token de R2 con lectura y escritura solo en `vibra-music`. Secretos |
| `ObjectStorage:Bucket` | `vibra-music` por defecto |
| `Ingest:MaxUploadBytes` | 200 MiB por defecto |
| `Ingest:PollInterval` | Cada cuánto consulta el worker la cola; 5 segundos por defecto |

La API exige `ObjectStorage` solo si hay administradores; el worker, siempre. En local (con las mismas claves en `--project src/Vibra.Api` y `--project src/Vibra.Worker`):

```bash
dotnet user-secrets set "ObjectStorage:ServiceUrl" "https://<id-de-cuenta>.r2.cloudflarestorage.com" --project src/Vibra.Worker
dotnet user-secrets set "ObjectStorage:AccessKeyId" "<clave>" --project src/Vibra.Worker
dotnet user-secrets set "ObjectStorage:SecretAccessKey" "<secreto>" --project src/Vibra.Worker
dotnet user-secrets set "ConnectionStrings:Postgres" "<cadena>" --project src/Vibra.Worker
dotnet run --project src/Vibra.Worker      # con la API ya arrancada: es quien migra
```

**Limitaciones conocidas:** no crea pistas ni reemplaza audio; los objetos de `uploads/` no se borran solos.

## Planes

`GET /v1/plans` (`listPlans`) requiere sesión y devuelve `{ "items": [{ "id", "interval", "priceCents", "currency", "storeProductId" }] }`, del más barato al más caro. `interval` es `Monthly` o `Annual`.

- Los planes y sus precios salen de `billing."Plan"`. En desarrollo se cargan con `seeds/0002_plans.sql` de `vibra-db`; sin filas, `items` va vacío.
- La lista no se pagina (solo hay un plan por intervalo) y no admite parámetros de consulta.
- **Respuestas:** 200, 400 (cualquier parámetro de consulta), 401 y 500.

## Derechos

El backend decide qué puede reproducir cada usuario (decisión 009): con una suscripción activa, o si compró la pista o su álbum. En el código es `IEntitlementService.CanPlayAsync`.

`GET /v1/me/entitlements` (`getEntitlements`) requiere sesión y devuelve:

```json
{
  "hasActiveSubscription": false,
  "subscription": {
    "planId": "<uuid>", "interval": "Monthly", "status": "Expired",
    "currentPeriodEnd": "2026-12-01T10:00:00+00:00", "cancelAtPeriodEnd": false
  },
  "purchasedTrackIds": ["<uuid>"],
  "purchasedAlbumIds": ["<uuid>"]
}
```

- `subscription` es la vigente o, si no la hay, la más reciente. Es `null` solo si el usuario nunca se ha suscrito.
- `status` es `Active`, `Canceled`, `PastDue` o `Expired`. Una suscripción guardada como `Active` cuyo periodo ya terminó se devuelve como `Canceled` si se había cancelado y como `Expired` si no. Solo `Active` da acceso.
- Una pista está desbloqueada si `hasActiveSubscription` es `true`, o si su código o el de su álbum está en lo comprado. Las compras se conservan aunque la suscripción caduque.
- Las dos listas no se paginan, porque la app las necesita enteras para dibujar los candados.
- La respuesta no se guarda en caché y no admite parámetros de consulta.
- **Respuestas:** 200, 400 (cualquier parámetro de consulta), 401 (sin sesión válida o si la cuenta ya no existe) y 500.

## Transacciones de StoreKit

`POST /v1/storekit/transactions` (`registerStoreKitTransaction`) requiere sesión y la cabecera `Idempotency-Key`. Registra la compra o la suscripción con su pago y devuelve lo mismo que `GET /v1/me/entitlements`.

```json
{ "productId": "vibra.plan.monthly", "transactionId": "1000", "expiresDate": "2026-12-05T10:00:00Z" }
```

- `productId` es el `StoreProductId` de un plan, un álbum o una pista visible (hasta 255 caracteres). `transactionId` admite hasta 64. Los dos solo admiten letras y dígitos ASCII, `.`, `_` y `-`.
- `expiresDate` es obligatoria en las suscripciones y nula en las compras; en UTC y como máximo dos años por delante. El importe y la moneda salen del backend.
- **Clave de idempotencia:** un UUID al azar por transacción, el mismo en los reintentos.
- **Repeticiones:** con la misma clave y los mismos datos, o con otra clave para algo ya registrado (restaurar compras), responde 200 sin escribir nada. La misma clave con otros datos, o la de otro usuario, responde 422.
- **Suscripciones:** hay una en curso por usuario; una renovación o un cambio de plan la actualiza. Una fecha anterior a la guardada registra el pago pero no acorta el periodo. Una fecha pasada se admite y la suscripción se lee como `Expired`.
- **Compras:** comprar un álbum teniendo pistas suyas, o una pista de un álbum comprado, se admite sin descuento.

| Respuesta | `type` (`urn:vibra:problem:…`) |
|---|---|
| 400 | `validation` |
| 401 | `unauthorized` |
| 403 | `demo-mode-disabled` |
| 404 | `product-not-found` |
| 409 | `duplicate-purchase`: el usuario ya tiene ese contenido |
| 422 | `idempotency-key-reused` |
| 500 | `unexpected` |

**La app debe dar por terminada la transacción con 200 y también con `duplicate-purchase`**, y volver a leer los derechos. Si solo la terminara con 200, la reenviaría indefinidamente.

### Cancelación

`DELETE /v1/subscriptions/current` (`cancelSubscription`) requiere sesión, marca `cancelAtPeriodEnd` y devuelve los derechos. El acceso dura hasta el fin del periodo; después la suscripción se lee como `Canceled`. Repetirlo no cambia nada. Sin suscripción vigente responde 404 (`no-active-subscription`).

### Modo demo y limitaciones conocidas

| Opción | Valor |
|---|---|
| `Billing:DemoMode` | `true` para aceptar transacciones. Si falta, es `false` y el endpoint responde 403. En desarrollo: `dotnet user-secrets set "Billing:DemoMode" "true" --project src/Vibra.Api` |

- **El backend confía en la app** (decisión 010): con el modo demo activo, cualquier usuario registrado puede darse acceso enviando una transacción inventada. En producción habría que verificar el JWS con la App Store Server API.
- **No hay reembolsos:** los datos de la transacción no permiten expresarlos.
- **La cancelación la comunica la app.** Si el usuario vuelve a activar la renovación, `cancelAtPeriodEnd` sigue en `true` hasta que llega la transacción de la siguiente renovación.

## Biblioteca e historial

Todas las rutas exigen sesión y solo alcanzan los datos del usuario. La lista de otra persona responde `404`, como una que no existe.

| Ruta | Uso |
|---|---|
| `GET`, `POST /v1/me/playlists` | Lista (de la más nueva a la más antigua) y crea listas |
| `GET`, `PUT`, `DELETE /v1/me/playlists/{id}` | Lee, renombra y borra una lista |
| `GET`, `POST /v1/me/playlists/{id}/tracks` | Entradas en orden; añade una pista al final |
| `PUT`, `DELETE /v1/me/playlists/{id}/tracks/{entryId}` | Mueve (`position` desde 0) o quita una entrada |
| `GET /v1/me/likes`, `PUT`, `DELETE /v1/me/likes/{trackId}` | Me gusta; marcar y quitar son idempotentes |
| `GET`, `POST /v1/me/history` | Reproducciones (de la más reciente a la más antigua); registra `trackId` y `playedMs` |

- Una pista puede repetirse en una lista: cada entrada tiene su propio `id`. Una lista admite 1000 entradas (`409` al superarlas).
- Las listas y el historial omiten las pistas que dejan de verse, así que una página puede traer menos elementos que `limit` y aun así tener `nextCursor`. `trackCount` sí las cuenta.
- `playedAt` lo pone el servidor. Registrar una reproducción no exige derechos, porque la vista previa también cuenta.

## Despliegue

Guía del VPS en [`deploy/README.md`](deploy/README.md). La imagen se construye con `Containerfile`.

## Migraciones

La API aplica las migraciones con DbUp al arrancar, en este orden: Identity, Catalog, Streaming, Library, History y Billing. Cada módulo tiene su diario (`public.<módulo>_schemaversions`). Si una falla, la API no arranca.

- Se controla con `Database:MigrateOnStartup` (`true` en `appsettings.json`; si falta, no se migra). DbUp no bloquea entre procesos: solo una instancia debe migrar a la vez.
- El SQL se escribe en `vibra-db`. Para copiarlo aquí:

  ```bash
  ./scripts/sync-db.sh     # VIBRA_DB_DIR cambia el origen (por defecto, ../vibra-db)
  ```

- No edites las copias. Un script ya aplicado no vuelve a ejecutarse: para cambiar el esquema, añade `NNNN_nombre.sql` con el número siguiente.
