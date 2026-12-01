-- =====================================================================
-- 20261201_desepla3_certif_id.sql
--
-- Motivo:
--   Las líneas de inseminación de una declaración de servicio (DESEPLA3,
--   TIPO = 'insem') solo guardaban el HBA del toro (HARDB). La pantalla de
--   declaración identificaba el certificado de semen por ese HBA, así que:
--
--     * un certificado sin HBA no se podía agregar (el clic no hacía nada);
--     * dos certificados con el mismo HBA (varias cargas del mismo toro, o
--       "NO INDICA") se confundían: se mostraba el nombre de otro toro y el
--       stock se descontaba o devolvía al primer certificado con ese HBA.
--
--   CERTIF_ID guarda el CERTIFSEMEN.ID del que salen las dosis de la línea.
--
-- Naturaleza del cambio:
--   Agrega una columna nullable. No modifica ni borra datos. Idempotente.
--   Las líneas existentes quedan con CERTIF_ID = NULL y la app las sigue
--   resolviendo por HBA, como antes; al editar y guardar una declaración
--   vieja se completa el CERTIF_ID de sus líneas.
--   La app también ejecuta este ALTER al arrancar
--   (EnsureDeclaracionSchemaAsync en Server/Program.cs).
--
-- Reversión (solo si se vuelve a un build anterior y se quiere quitar):
--   ALTER TABLE `DESEPLA3` DROP COLUMN IF EXISTS `CERTIF_ID`;
--   (los builds anteriores ignoran la columna, no hace falta quitarla)
-- =====================================================================

ALTER TABLE `DESEPLA3`
    ADD COLUMN IF NOT EXISTS `CERTIF_ID` INT(11) NULL DEFAULT NULL;
