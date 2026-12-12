-- Catalog: imagen de artista (decisiones 003 y 018 de vibra-docs, VIBR2-1179).
-- Imágenes en R2: artists/{ImageKey}/{width}.jpg. Sin ImageKey, el artista no tiene imagen.

ALTER TABLE catalog."Artist" ADD COLUMN "ImageKey" uuid NULL;
