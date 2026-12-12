-- Catalog: búsqueda sin distinguir tildes (decisión 018 de vibra-docs, VIBR2-1192).
-- Sustituye los índices de 0001: las consultas deben usar catalog.immutable_unaccent
-- sobre la columna para aprovechar los nuevos.

CREATE EXTENSION IF NOT EXISTS unaccent;

-- unaccent() no es IMMUTABLE y no se puede usar en un índice. Con el diccionario y su
-- esquema fijos, el resultado solo depende del texto.
CREATE FUNCTION catalog.immutable_unaccent(text) RETURNS text
LANGUAGE sql IMMUTABLE PARALLEL SAFE STRICT AS
$$ SELECT public.unaccent('public.unaccent'::regdictionary, $1) $$;

DROP INDEX catalog.ix_artist_name_trgm;
DROP INDEX catalog.ix_album_title_trgm;
DROP INDEX catalog.ix_track_title_trgm;
DROP INDEX catalog.ix_artist_name_fts;
DROP INDEX catalog.ix_album_title_fts;
DROP INDEX catalog.ix_track_title_fts;

CREATE INDEX ix_artist_name_trgm ON catalog."Artist"
    USING gin (catalog.immutable_unaccent("Name") gin_trgm_ops);
CREATE INDEX ix_album_title_trgm ON catalog."Album"
    USING gin (catalog.immutable_unaccent("Title") gin_trgm_ops);
CREATE INDEX ix_track_title_trgm ON catalog."Track"
    USING gin (catalog.immutable_unaccent("Title") gin_trgm_ops);

CREATE INDEX ix_artist_name_fts ON catalog."Artist"
    USING gin (to_tsvector('simple', catalog.immutable_unaccent("Name")));
CREATE INDEX ix_album_title_fts ON catalog."Album"
    USING gin (to_tsvector('simple', catalog.immutable_unaccent("Title")));
CREATE INDEX ix_track_title_fts ON catalog."Track"
    USING gin (to_tsvector('simple', catalog.immutable_unaccent("Title")));
