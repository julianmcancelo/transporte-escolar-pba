-- =============================================================================
-- 02_esquema.sql
-- Esquema relacional para el sistema de Habilitaciones de Transporte Escolar.
-- Motor objetivo: PostgreSQL 16.
-- =============================================================================

-- -----------------------------------------------------------------------------
-- 1. usuarios
-- -----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS usuarios (
    id              BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    email           TEXT NOT NULL UNIQUE,
    nombre          TEXT NOT NULL,
    apellido        TEXT NOT NULL,
    rol             TEXT NOT NULL CHECK (rol IN ('OPERADOR', 'SUPERVISOR', 'ADMIN', 'LECTURA')),
    activo          BOOLEAN NOT NULL DEFAULT TRUE,
    creado_en       TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    actualizado_en  TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- -----------------------------------------------------------------------------
-- 2. partidos
-- Código numérico de 3 dígitos (ej. '001', '045') para cada partido/municipio.
-- -----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS partidos (
    codigo          CHAR(3) PRIMARY KEY CHECK (codigo ~ '^[0-9]{3}$'),
    nombre          TEXT NOT NULL UNIQUE,
    activo          BOOLEAN NOT NULL DEFAULT TRUE
);

-- -----------------------------------------------------------------------------
-- 3. parametros_ciclo
-- Configuración de ciclos lectivos y vigencia.
-- -----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS parametros_ciclo (
    anio            INTEGER PRIMARY KEY CHECK (anio BETWEEN 2000 AND 2100),
    fecha_inicio    DATE NOT NULL,
    fecha_fin       DATE NOT NULL,
    activo          BOOLEAN NOT NULL DEFAULT FALSE,
    CHECK (fecha_inicio < fecha_fin)
);

-- -----------------------------------------------------------------------------
-- 4. correlativos
-- Numeración correlativa por partido y año (0..9999).
-- -----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS correlativos (
    partido         CHAR(3) NOT NULL REFERENCES partidos(codigo),
    anio            INTEGER NOT NULL REFERENCES parametros_ciclo(anio),
    ultimo          INTEGER NOT NULL DEFAULT 0 CHECK (ultimo BETWEEN 0 AND 9999),
    PRIMARY KEY (partido, anio)
);

-- -----------------------------------------------------------------------------
-- 5. habilitaciones
-- -----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS habilitaciones (
    id                      BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    identificador           TEXT UNIQUE,
    numero_expediente       VARCHAR(12) NOT NULL UNIQUE CHECK (numero_expediente ~ '^[A-Z][0-9]{6}/[0-9]{4}$'),
    tipo_tramite            VARCHAR(20) NOT NULL DEFAULT 'Nueva' CHECK (tipo_tramite IN ('Nueva', 'Renovacion')),
    partido                 CHAR(3) NOT NULL REFERENCES partidos(codigo),
    alcance                 TEXT NOT NULL CHECK (alcance IN ('MUNICIPAL', 'INTERCOMUNAL')),
    convenio_municipal      BOOLEAN NOT NULL DEFAULT FALSE,
    estado                  TEXT NOT NULL CHECK (estado IN (
                                'BORRADOR',
                                'EN_REVISION',
                                'OBSERVADA',
                                'HABILITADA',
                                'SUSPENDIDA',
                                'VENCIDA',
                                'ANULADA'
                            )),
    ciclo_inicio            INTEGER NOT NULL,
    ciclo_inicio_siguiente  INTEGER NOT NULL,
    titular_nombre          TEXT NOT NULL,
    titular_cuit            TEXT NOT NULL,
    usuario_responsable_id  BIGINT REFERENCES usuarios(id),
    version                 INTEGER NOT NULL DEFAULT 1 CHECK (version >= 1),
    creado_en               TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    actualizado_en          TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    CONSTRAINT chk_habilitaciones_ciclo
        CHECK (ciclo_inicio < ciclo_inicio_siguiente),

    CONSTRAINT chk_habilitaciones_alcance_convenio
        CHECK (alcance = 'INTERCOMUNAL' OR convenio_municipal),

    CONSTRAINT chk_habilitaciones_identificador_partido
        CHECK (identificador IS NULL OR LEFT(identificador, 3) = partido)
);

CREATE INDEX IF NOT EXISTS idx_habilitaciones_partido_estado
    ON habilitaciones (partido, estado);

-- -----------------------------------------------------------------------------
-- 6. documentos
-- -----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS documentos (
    id                  BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    habilitacion_id     BIGINT NOT NULL REFERENCES habilitaciones(id) ON DELETE CASCADE,
    tipo                TEXT NOT NULL,
    nombre_archivo      TEXT NOT NULL,
    ruta_almacenamiento TEXT NOT NULL,
    hash_sha256         TEXT,
    cargado_por_id      BIGINT REFERENCES usuarios(id),
    creado_en           TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    CONSTRAINT uq_documentos_habilitacion_tipo
        UNIQUE (habilitacion_id, tipo)
);

-- -----------------------------------------------------------------------------
-- 7. vehiculos
-- -----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS vehiculos (
    id                  BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    habilitacion_id     BIGINT NOT NULL REFERENCES habilitaciones(id) ON DELETE CASCADE,
    dominio             TEXT NOT NULL,
    marca               TEXT NOT NULL,
    modelo              TEXT NOT NULL,
    asientos            INTEGER NOT NULL CHECK (asientos > 0),
    anio_inscripcion    INTEGER NOT NULL CHECK (anio_inscripcion BETWEEN 1950 AND 2100),
    creado_en           TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    CONSTRAINT uq_vehiculos_habilitacion_dominio
        UNIQUE (habilitacion_id, dominio)
);

-- -----------------------------------------------------------------------------
-- 8. observaciones
-- -----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS observaciones (
    id                  BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    habilitacion_id     BIGINT NOT NULL REFERENCES habilitaciones(id) ON DELETE CASCADE,
    autor_id            BIGINT REFERENCES usuarios(id),
    detalle             TEXT NOT NULL,
    resuelta            BOOLEAN NOT NULL DEFAULT FALSE,
    creado_en           TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    resuelta_en         TIMESTAMPTZ
);

-- -----------------------------------------------------------------------------
-- 9. eventos_auditoria (append-only)
-- -----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS eventos_auditoria (
    id                  BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    habilitacion_id     BIGINT REFERENCES habilitaciones(id),
    usuario_id          BIGINT REFERENCES usuarios(id),
    tipo_evento         TEXT NOT NULL,
    detalle             JSONB NOT NULL DEFAULT '{}'::JSONB,
    creado_en           TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_eventos_auditoria_habilitacion
    ON eventos_auditoria (habilitacion_id, creado_en);

-- Función y trigger para impedir UPDATE y DELETE en eventos_auditoria
CREATE OR REPLACE FUNCTION fn_eventos_auditoria_inmutable()
RETURNS TRIGGER
LANGUAGE plpgsql
AS $$
BEGIN
    RAISE EXCEPTION 'La tabla eventos_auditoria es de solo inserción (append-only); no se permite %.', TG_OP;
END;
$$;

DROP TRIGGER IF EXISTS trg_eventos_auditoria_inmutable ON eventos_auditoria;
CREATE TRIGGER trg_eventos_auditoria_inmutable
    BEFORE UPDATE OR DELETE ON eventos_auditoria
    FOR EACH ROW
    EXECUTE FUNCTION fn_eventos_auditoria_inmutable();

-- -----------------------------------------------------------------------------
-- 10. personas
-- Padrón de personas vinculadas al transporte escolar (titulares, conductores
-- y celadores).
-- -----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS personas (
    id                      BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    dni_cuit                TEXT NOT NULL UNIQUE,
    tipo_titular            TEXT NOT NULL,
    nombre_razon_social     TEXT NOT NULL,
    domicilio_legal         TEXT,
    correo                  TEXT,
    telefono                TEXT,
    rol_padron              TEXT NOT NULL CHECK (rol_padron IN ('Titular', 'Conductor', 'Celador')),
    licencia_d2_vencimiento DATE,
    libreta_sanitaria       BOOLEAN NOT NULL DEFAULT FALSE,
    antecedentes_ok         BOOLEAN NOT NULL DEFAULT FALSE,
    activo                  BOOLEAN NOT NULL DEFAULT TRUE,
    creado_en               TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    actualizado_en          TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_personas_rol_activo
    ON personas (rol_padron, activo);

CREATE INDEX IF NOT EXISTS idx_personas_nombre
    ON personas (nombre_razon_social);

-- -----------------------------------------------------------------------------
-- 11. vehiculos_padron
-- Padrón de vehículos habilitados o registrados para transporte escolar.
-- -----------------------------------------------------------------------------
CREATE TABLE IF NOT EXISTS vehiculos_padron (
    id                       BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    dominio                  TEXT NOT NULL UNIQUE,
    marca_modelo             TEXT NOT NULL,
    anio_inscripcion         INTEGER NOT NULL CHECK (anio_inscripcion BETWEEN 1950 AND 2100),
    asientos                 INTEGER NOT NULL CHECK (asientos > 0),
    vtv_vencimiento          DATE,
    poliza_vencimiento       DATE,
    desinfeccion_vencimiento DATE,
    titular_id               BIGINT REFERENCES personas(id),
    activo                   BOOLEAN NOT NULL DEFAULT TRUE,
    creado_en                TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    actualizado_en           TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_vehiculos_padron_titular
    ON vehiculos_padron (titular_id);

CREATE INDEX IF NOT EXISTS idx_vehiculos_padron_activo
    ON vehiculos_padron (activo);
