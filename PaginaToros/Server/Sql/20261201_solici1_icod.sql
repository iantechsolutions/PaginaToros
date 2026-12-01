-- =====================================================================
-- 20261201_solici1_icod.sql
--
-- Motivo:
--   La solicitud de inspección no guardaba el inspector. Al imprimirla, la
--   app lo deducía de un resultado de inspección (RESIN1) con el mismo número
--   que la solicitud. Resultados y solicitudes ya no comparten numeración, así
--   que ese número puede ser de un resultado de OTRO establecimiento (p. ej. la
--   solicitud 009745 de TECKA salía con el inspector del resultado 009745 de
--   PIEDRA BLANCA). En 2026, 42 de 102 coincidencias eran de otro establecimiento.
--
--   ICOD guarda el INSPECT.ICOD elegido en la solicitud (autoseleccionado por la
--   zona del establecimiento, editable).
--
-- Naturaleza del cambio:
--   Agrega una columna nullable. No modifica ni borra datos. Idempotente.
--   Las solicitudes existentes quedan con ICOD = NULL y la impresión usa el
--   resultado del mismo número solo si es del mismo establecimiento; si no, el
--   inspector de la zona del establecimiento.
--   La app también ejecuta este ALTER al arrancar
--   (EnsureDeclaracionSchemaAsync en Server/Program.cs).
--
-- Reversión (solo si se vuelve a un build anterior y se quiere quitar):
--   ALTER TABLE `SOLICI1` DROP COLUMN IF EXISTS `ICOD`;
--   (los builds anteriores ignoran la columna, no hace falta quitarla)
-- =====================================================================

ALTER TABLE `SOLICI1`
    ADD COLUMN IF NOT EXISTS `ICOD` VARCHAR(6) NULL DEFAULT NULL;
