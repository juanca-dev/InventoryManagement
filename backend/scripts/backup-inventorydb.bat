@echo off
REM Respaldo diario de InventoryDB. Pensado para programarse con el Programador
REM de tareas de Windows (SQL Server Express no trae SQL Server Agent).
REM Ajusta -S con el nombre real de tu servidor si no es carlosmadrid\SQLEXPRESS.

if not exist "C:\InventoryBackups" mkdir "C:\InventoryBackups"

sqlcmd -S carlosmadrid\SQLEXPRESS -U sa -P TU_CONTRASENA_AQUI -i "C:\InventoryManagement\backend\scripts\backup-inventorydb.sql"

REM Borra respaldos con mas de 30 dias para no llenar el disco.
forfiles /p "C:\InventoryBackups" /s /m *.bak /d -30 /c "cmd /c del @path" 2>nul

echo Respaldo completado: %date% %time%
