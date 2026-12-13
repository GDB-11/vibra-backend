-- History: código público de cada reproducción, para listarlas con cursor (VIBR2-1210).

-- El valor por defecto es volátil: cada fila existente recibe un código distinto.
ALTER TABLE history."PlayEvent"
    ADD COLUMN "PlayEventCode" uuid NOT NULL DEFAULT gen_random_uuid();

ALTER TABLE history."PlayEvent"
    ADD CONSTRAINT ux_play_event_play_event_code UNIQUE ("PlayEventCode");
