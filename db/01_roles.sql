-- =============================================================================
-- 01_roles.sql
-- Definición de roles y permisos mínimos para el sistema de Habilitaciones de
-- Transporte Escolar (PostgreSQL 16).
-- Ningún rol posee privilegios sobre catálogos pg_* ni permisos de DROP.
-- =============================================================================

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'hab_app') THEN
        CREATE ROLE hab_app NOLOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOINHERIT;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'tareas_escritura') THEN
        CREATE ROLE tareas_escritura NOLOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOINHERIT;
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'tareas_lectura') THEN
        CREATE ROLE tareas_lectura NOLOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOINHERIT;
    END IF;
END
$$;

-- Revocar privilegios por defecto en el esquema public
REVOKE ALL ON SCHEMA public FROM PUBLIC;
REVOKE ALL ON ALL TABLES IN SCHEMA public FROM PUBLIC;

-- Acceso al esquema public para los roles de aplicación
GRANT USAGE ON SCHEMA public TO hab_app, tareas_escritura, tareas_lectura;

-- -----------------------------------------------------------------------------
-- hab_app: rol principal de la aplicación web/API
-- Permisos CRUD operativos sin DROP ni acceso administrativo.
-- -----------------------------------------------------------------------------
GRANT SELECT, INSERT, UPDATE, DELETE ON
    usuarios,
    partidos,
    habilitaciones,
    documentos,
    vehiculos,
    observaciones,
    correlativos,
    parametros_ciclo
TO hab_app;

-- eventos_auditoria es append-only: solo SELECT e INSERT
GRANT SELECT, INSERT ON eventos_auditoria TO hab_app;

-- Uso de secuencias para columnas IDENTITY / SERIAL
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO hab_app;

-- -----------------------------------------------------------------------------
-- tareas_escritura: rol para procesos batch/tareas programadas de actualización
-- Solo SELECT/UPDATE en habilitaciones e INSERT en eventos_auditoria.
-- -----------------------------------------------------------------------------
GRANT SELECT, UPDATE ON habilitaciones TO tareas_escritura;
GRANT INSERT ON eventos_auditoria TO tareas_escritura;
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO tareas_escritura;

-- -----------------------------------------------------------------------------
-- tareas_lectura: rol de solo lectura para reportes (RPTE)
-- -----------------------------------------------------------------------------
GRANT SELECT ON ALL TABLES IN SCHEMA public TO tareas_lectura;
