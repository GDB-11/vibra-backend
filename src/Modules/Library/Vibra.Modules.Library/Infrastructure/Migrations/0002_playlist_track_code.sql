-- Library: código público de cada entrada de una lista (VIBR2-1210).
-- Una pista puede repetirse, así que la entrada necesita su propio identificador en la API.

-- El valor por defecto es volátil: cada fila existente recibe un código distinto.
ALTER TABLE library."PlaylistTrack"
    ADD COLUMN "PlaylistTrackCode" uuid NOT NULL DEFAULT gen_random_uuid();

ALTER TABLE library."PlaylistTrack"
    ADD CONSTRAINT ux_playlist_track_playlist_track_code UNIQUE ("PlaylistTrackCode");

ALTER TABLE library."PlaylistTrack"
    ADD CONSTRAINT ck_playlist_track_position CHECK ("Position" >= 0);

ALTER TABLE library."Playlist"
    ADD CONSTRAINT ck_playlist_name CHECK (char_length("Name") BETWEEN 1 AND 100);
