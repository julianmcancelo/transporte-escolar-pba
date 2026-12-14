-- Permisos de mínimo privilegio (ejecutar después de 01_roles.sql y 02_esquema.sql)

GRANT USAGE ON SCHEMA public TO hab_app, tareas_escritura, tareas_lectura;

GRANT SELECT, INSERT, UPDATE, DELETE ON
    habilitaciones,
    vehiculos,
    documentos,
    personas,
    vehiculos_padron
TO hab_app;

GRANT SELECT, INSERT ON eventos_auditoria TO hab_app;

GRANT SELECT ON habilitaciones TO tareas_escritura;
GRANT UPDATE (estado, version, actualizado_en) ON habilitaciones TO tareas_escritura;
GRANT INSERT ON eventos_auditoria TO tareas_escritura;

GRANT SELECT ON habilitaciones, vehiculos, personas TO tareas_lectura;
