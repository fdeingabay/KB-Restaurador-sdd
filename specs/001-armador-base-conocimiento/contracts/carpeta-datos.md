# Contrato: carpeta de datos (respaldo y portabilidad)

Es la interfaz que el restaurador usa fuera de la aplicación: copiarla respalda todo, copiarla de
vuelta restaura (FR-037, AC-44, AC-45). Vive en `Infrastructure`.

## Ubicación y contenido

```text
<carpeta del .exe>/                 # AppContext.BaseDirectory
├── KbRestaurador.exe
├── *.dll                           # nativas (SQLite, WPF); research R-10
└── datos/
    ├── kb.sqlite                   # base (data-model.md)
    ├── kb.sqlite-wal, kb.sqlite-shm   # pueden existir con la app abierta o tras un corte
    ├── .bloqueo                    # una sola instancia (research R-08); vacío
    └── recursos/
        └── <sha256>.json           # recurso crudo, nombrado por su hash
```

- Nada se escribe fuera de `datos/` (ni `%APPDATA%`, ni `%TEMP%`, ni el registro).
- Los `*.tmp` de `recursos/` son descargas a medio guardar: no cuentan y se borran al reanudar.

## Garantías

| Garantía | Cómo | Verifica |
|---|---|---|
| Copiar `datos/` con la app cerrada respalda todo | todo dato vive ahí; checkpoint del WAL al cerrar | AC-44, AC-45 |
| Copiar la carpeta de la app a otra máquina funciona | rutas relativas a `AppContext.BaseDirectory`; nada absoluto guardado | AC-44 |
| Un corte no pierde nada confirmado | WAL + `synchronous=FULL` + una transacción por dato | AC-46 |
| Sin permiso de escritura: se informa y no se habilita nada | sondeo al iniciar | FR-037 |
| Una sola instancia por carpeta | `.bloqueo` con `FileShare.None` | FR-035 |
