# Contexto Funcional Integral — Plataforma de Habilitaciones de Transporte Escolar (PBA)

Este documento describe la arquitectura funcional, reglas normativas, roles, flujos de usuario (web y móvil), contratos de API y controles de seguridad de la plataforma **Transporte Escolar PBA** (Dirección General de Movilidad y Transporte — Municipio de Lanús / Provincia de Buenos Aires).

---

## 1. Marco Normativo (`Resolución N° 122/2018 SSTRANSPMIYSPGP`)

- **Cupo de unidades (Art. 6):** hasta 2 unidades por titular persona física; sin límite para persona jurídica.
- **Antigüedad y vida útil (Arts. 8 y 10):** ingreso máximo de 16 años y vida útil máxima de 22 años.
- **Requisitos documentales (Anexo I, Art. 4, incisos `a` a `m`):** checklist obligatorio de 13 requisitos para habilitar.
- **Licencia Art. 10 (Anexo III):** identificador municipal/provincial asignado al emitir la habilitación.
- **Protección de datos personales (Ley 25.326):** la verificación pública por QR oculta datos personales sensibles del titular.

---

## 2. Roles y Matriz de Permisos

| Rol | Alcance Jurisdiccional | Capacidades Principales |
| :--- | :--- | :--- |
| **`SuperAdmin`** | Toda la Provincia (puede cambiar de partido y ver `__TODOS__`) | Administración total de usuarios, partidos, padrón, notificaciones push, expedientes, resoluciones y configuración de servidor en app móvil. |
| **`AdminPartido`** | Solo su partido asignado | Gestión de usuarios de su partido, padrón, notificaciones push, revisión y resolución de expedientes. |
| **`Revisor`** | Solo su partido asignado | Revisión de expedientes, checklist documental Art. 4, observaciones, dictamen favorable y asignación de vínculos (choferes/celadores/colegios). |
| **`Operador`** | Solo su partido asignado | Carga inicial de solicitudes, edición de padrón (personas/vehículos/colegios) y consulta de expedientes. No puede emitir dictámenes ni resoluciones. |
| **`Consulta`** | Solo su partido asignado | Solo lectura de expedientes y padrón; sin permisos de mutación, impresión oficial ni envío de correos. |
| **`Contribuyente`** | Solo sus propios expedientes (por CUIT/CUIL) | Acceso exclusivo al Portal del Transportista (`/MiHabilitacion`, credencial, constancia, descarga de resolución PDF y app Android). |

---

## 3. Máquina de Estados de Habilitaciones

```text
BORRADOR → PRESENTADA → EN_REVISION → OBSERVADA (vuelve a PRESENTADA)
                                    → DICTAMEN_FAVORABLE → RESOLUCION_EMITIDA → HABILITADA
                                                                                   ├→ SUSPENDIDA
                                                                                   ├→ VENCIDA
                                                                                   └→ FINALIZADA
```

Cada transición registra un evento inmutable en `Auditoria` con usuario, fecha UTC, estado anterior, estado nuevo y motivo.

---

## 4. Módulos Web (`src/TransporteEscolar.Web`)

1. **Tablero (`/Index`):** indicadores KPI, avance por etapa, padrón vigente y accesos rápidos.
2. **Habilitaciones (`/Habilitaciones/Index`, `Crear`, `Detalle`):**
   - Alta guiada por pasos con validación de patentes argentinas (Mercosur y modelo anterior) y control de antigüedad.
   - Detalle con pestañas (Resumen, Documentación Art. 4 con HTMX, Designación de choferes/celadores/colegios, Unidades, Historial) y emisión/subida de Resolución PDF en S3.
3. **Credencial CR80 (`/Habilitaciones/Credencial/{id}`):**
   - Estética oficial frente/dorso con giro 3D interactivo, chapa patente, QR público, microtexto de seguridad e impresión CR80 con auditoría.
4. **Constancia y Confirmación (`/Habilitaciones/Constancia/{id}`, `Confirmacion/{id}`):** comprobante imprimible con QR de verificación y envío por correo electrónico (Resend).
5. **Verificación Pública (`/Verificar/{codigo}`):** consulta pública por QR sin autenticación y sin exposición de PII.
6. **Padrón (`/Personas`, `/Vehiculos`, `/Colegios`):** gestión geolocalizada de establecimientos educativos y padrón de titulares/unidades filtrado por partido.
7. **Portal del Transportista (`/MiHabilitacion`, `/Cuenta/AccesoContribuyente`):** ingreso por DNI/CUIT + OTP de 6 dígitos enviado por correo.
8. **Notificaciones Push (`/Notificaciones`):** envío de avisos generales o dirigidos por DNI/CUIT hacia la app Android.

---

## 5. Aplicación Móvil Android (`mobile/mi-habilitacion` — Kotlin + Compose)

- **Ingreso seguro (`LoginScreen`):**
  1. **Por DNI/CUIT + OTP:** solicita código de 6 dígitos al correo registrado.
  2. **Por Escaneo de QR (Credencial o Constancia de Inicio de Trámite):** escanea el QR con Google Play Services Code Scanner, llama a `POST /api/v1/auth/qr/iniciar`, envía automáticamente el OTP de 6 dígitos al correo del titular y completa el ingreso con 2FA.
  3. **Por Correo y Contraseña:** para personal administrativo/operativo.
- **Mis Habilitaciones (`HomeScreen`):** listado de expedientes, estado, progreso documental, acceso a notificaciones y **configuración de servidor exclusiva para `SuperAdmin` autenticado**.
- **Detalle, Constancia QR, Visor PDF y Documentación Art. 4:** consulta completa del expediente, descarga autenticada de resoluciones PDF (tope 20 MB, almacenamiento en caché dedicada `resoluciones/` que se limpia al cerrar sesión) y verificación QR en vivo.
- **Notificaciones en segundo plano (`NotificacionWorker`):** sincronización periódica con `WorkManager` y visibilidad `VISIBILITY_PRIVATE` en pantalla de bloqueo.

---

## 6. Inventario de API REST (`/api/v1/*`)

| Método | Ruta | Auth | Descripción |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/v1/auth/login` | Pública (Rate Limited) | Login con email y contraseña → JWT (12 h). |
| `POST` | `/api/v1/auth/otp/solicitar` | Pública (Rate Limited + Cooldown) | Solicita OTP de 6 dígitos por DNI/CUIT. |
| `POST` | `/api/v1/auth/qr/iniciar` | Pública (Rate Limited + Cooldown) | Resuelve QR de credencial/constancia y envía OTP de 6 dígitos al titular. |
| `POST` | `/api/v1/auth/otp/verificar` | Pública (Rate Limited) | Valida OTP de 6 dígitos y emite JWT de `Contribuyente`. |
| `GET` | `/api/v1/mi-habilitacion` | Bearer JWT (`ApiAuth`) | Lista habilitaciones visibles para el usuario autenticado. |
| `GET` | `/api/v1/habilitaciones/{id}` | Bearer JWT (`ApiAuth`) | Detalle de una habilitación autorizada. |
| `GET` | `/api/v1/habilitaciones/{id}/resolucion-pdf` | Bearer JWT (`ApiAuth`) | Descarga autenticada del PDF de resolución. |
| `GET` | `/api/v1/habilitaciones/{id}/resolucion-firma` | Bearer JWT (`ApiAuth`) | Valida la firma digital del PDF de resolución (integridad, cadena hasta AC Raíz, revocación, sello de tiempo). Ver `src/TransporteEscolar.Web/cadena-confianza/LEEME.md`. |
| `GET` | `/api/v1/notificaciones` | Bearer JWT (`ApiAuth`) | Avisos oficiales dirigidos al usuario/partido. |
| `GET` | `/api/v1/verificar/{codigo}` | Pública (Rate Limited) | Verificación pública por código QR (sin PII ni búsqueda por ID interno). |

---

## 7. Arquitectura de Persistencia, Despliegue y Seguridad

- **Producción Serverless (AWS `us-east-2`):** AWS Lambda (`linux-arm64`, `provided.al2023`), DynamoDB (`TransporteEscolar`), S3 para resoluciones PDF (cifrado AES256, Block Public Access) y Resend para correos transaccionales.
- **Controles de seguridad activos:**
  - `JWT_SIGNING_KEY` obligatoria (*fail-closed*) fuera de `Development`.
  - Rate limiting por IP en todos los endpoints de autenticación, OTP, QR y verificación pública.
  - Aislamiento estricto por rol y por partido; `Cache-Control: no-store` en vistas autenticadas; CSP con nonce por solicitud; Antiforgery global; `EncryptedSharedPreferences` y `FLAG_SECURE` en Android; R8 habilitado en `release`.
