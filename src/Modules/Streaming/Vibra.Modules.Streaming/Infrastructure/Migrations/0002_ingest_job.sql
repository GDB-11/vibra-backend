-- Trabajos de ingesta de audio (VIBR2-1201; estados en la decisión 018 de vibra-docs).

CREATE TABLE streaming."IngestJob" (
    "IngestJobId"   bigint      GENERATED ALWAYS AS IDENTITY,
    "IngestJobCode" uuid        NOT NULL DEFAULT gen_random_uuid(),
    "TrackId"       bigint      NOT NULL,
    -- Objeto en R2: uploads/{UploadKey}.flac
    "UploadKey"     uuid        NOT NULL,
    "Status"        text        NOT NULL,
    -- Solo los trabajos fallidos tienen mensaje; se muestra al administrador.
    "ErrorMessage"  text        NULL,
    -- Veces que el worker ha tomado el trabajo.
    "AttemptCount"  integer     NOT NULL DEFAULT 0,
    -- Instante de negocio (TimeProvider): cuándo se tomó por última vez.
    "StartedAt"     timestamptz NULL,
    "CreatedAt"     timestamptz NOT NULL DEFAULT now(),
    "UpdatedAt"     timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_ingest_job PRIMARY KEY ("IngestJobId"),
    CONSTRAINT ux_ingest_job_ingest_job_code UNIQUE ("IngestJobCode"),
    CONSTRAINT ux_ingest_job_upload_key UNIQUE ("UploadKey"),
    CONSTRAINT fk_ingest_job_track_id FOREIGN KEY ("TrackId")
        REFERENCES catalog."Track" ("TrackId") ON DELETE RESTRICT,
    CONSTRAINT ck_ingest_job_status
        CHECK ("Status" IN ('AwaitingUpload', 'Queued', 'Processing', 'Succeeded', 'Failed')),
    CONSTRAINT ck_ingest_job_error_message
        CHECK (("Status" = 'Failed') = ("ErrorMessage" IS NOT NULL)),
    CONSTRAINT ck_ingest_job_error_message_length CHECK (char_length("ErrorMessage") BETWEEN 1 AND 500),
    CONSTRAINT ck_ingest_job_attempt_count CHECK ("AttemptCount" >= 0),
    CONSTRAINT ck_ingest_job_started_at CHECK ("Status" <> 'Processing' OR "StartedAt" IS NOT NULL)
);

CREATE INDEX ix_ingest_job_track_id ON streaming."IngestJob" ("TrackId");

-- Un solo trabajo en cola o en proceso por pista. Las subidas sin confirmar no bloquean.
CREATE UNIQUE INDEX ux_ingest_job_track_id_active ON streaming."IngestJob" ("TrackId")
    WHERE "Status" IN ('Queued', 'Processing');

-- La cola del worker.
CREATE INDEX ix_ingest_job_pending ON streaming."IngestJob" ("IngestJobId")
    WHERE "Status" IN ('Queued', 'Processing');

CREATE TRIGGER trg_ingest_job_updated_at BEFORE UPDATE ON streaming."IngestJob"
    FOR EACH ROW EXECUTE FUNCTION streaming.set_updated_at();
