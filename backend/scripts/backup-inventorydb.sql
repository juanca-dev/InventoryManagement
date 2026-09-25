-- Respaldo completo de InventoryDB con nombre y fecha en el archivo.
-- Ejecutar manualmente en SSMS, o llamado por el .bat programado (ver backup-inventorydb.bat).

DECLARE @backupFile NVARCHAR(500);
SET @backupFile = 'C:\InventoryBackups\InventoryDB_' 
    + CONVERT(NVARCHAR(8), GETDATE(), 112) + '_' 
    + REPLACE(CONVERT(NVARCHAR(8), GETDATE(), 108), ':', '') 
    + '.bak';

BACKUP DATABASE InventoryDB
TO DISK = @backupFile
WITH FORMAT, INIT, COMPRESSION,
NAME = 'InventoryDB - Respaldo completo';
