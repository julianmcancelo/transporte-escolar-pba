<div align="center">

# Plataforma de Habilitaciones de Transporte Escolar

**Dirección General de Movilidad y Transporte · Provincia de Buenos Aires**

[![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-Razor%20Pages%20%2B%20HTMX-00699C?style=for-the-badge&logo=dotnet&logoColor=white)](https://learn.microsoft.com/aspnet/core/razor-pages/)
[![Kotlin](https://img.shields.io/badge/Android-Kotlin%20%2B%20Compose-7F52FF?style=for-the-badge&logo=kotlin&logoColor=white)](mobile/mi-habilitacion)
[![AWS Serverless](https://img.shields.io/badge/Cloud-Serverless-FF9900?style=for-the-badge&logo=amazonaws&logoColor=white)](#arquitectura)
[![Normativa](https://img.shields.io/badge/Normativa-Res.%20122%2F2018%20PBA-1E6B44?style=for-the-badge)](#marco-normativo)
[![WCAG 2.2 AA](https://img.shields.io/badge/Accesibilidad-WCAG%202.2%20AA-00507A?style=for-the-badge)](#seguridad-y-accesibilidad)

<br />

[Descripción](#descripción-general) ·
[Funcionalidades](#funcionalidades-principales) ·
[Arquitectura](#arquitectura) ·
[Puesta en marcha](#puesta-en-marcha-local) ·
[Normativa](#marco-normativo) ·
[Seguridad](#seguridad-y-accesibilidad)

</div>

---

## Descripción general

Plataforma integral —web y móvil— para la gestión administrativa, verificación pública y seguimiento de habilitaciones de transporte escolar en la Provincia de Buenos Aires, diseñada conforme a la **Resolución N° 122/2018 SSTRANSPMIYSPGP (Anexos I, II y III)**.

> [!NOTE]
> El sistema separa las vistas administrativas de las del transportista: los contribuyentes acceden únicamente a sus propios expedientes, credenciales, resoluciones y notificaciones.

---

## Funcionalidades principales

### Plataforma Web (`ASP.NET Core 9` + `HTMX`)

| Módulo | Descripción |
| :--- | :--- |
| **Tablero y flujo de trámites** | Máquina de estados completa (`BORRADOR` → `PRESENTADA` → `EN_REVISION` → `OBSERVADA` / `DICTAMEN_FAVORABLE` → `RESOLUCION_EMITIDA` → `HABILITADA` → `SUSPENDIDA` / `VENCIDA` / `FINALIZADA`) con auditoría inmutable. |
| **Asistente de carga guiado** | Alta paso a paso de expedientes, búsqueda en padrón, validación de patentes argentinas (formato anterior y Mercosur), control de antigüedad vehicular y checklist documental Art. 4. |
| **Resoluciones y Credencial CR80** | Emisión y resguardo de resoluciones PDF, envío por correo electrónico, credencial oficial frente/dorso, constancia imprimible y verificación pública por código QR sin exposición de datos personales (Ley 25.326). |
| **Portal del Transportista** | Acceso simplificado por DNI o CUIT/CUIL mediante código temporal de 6 dígitos enviado por correo electrónico. |
| **Notificaciones Push** | Panel administrativo para enviar avisos generales o dirigidos por DNI/CUIT directamente a la aplicación móvil. |
| **Mapa geolocalizado** | Visualización de establecimientos educativos y barrios del distrito sobre cartografía oficial. |

### Aplicación Móvil Android — **Mi Habilitación** (`mobile/mi-habilitacion`)

| Pantalla | Funcionalidad |
| :--- | :--- |
| **Ingreso seguro** | Acceso con DNI o CUIT/CUIL mediante código OTP de 6 dígitos, o correo y contraseña, con sesión persistente vía JWT. |
| **Mis habilitaciones** | Listado de expedientes del titular con estado vigente, Licencia Art. 10, vencimiento, barra de avance documental y chapas patentes argentinas. |
| **Verificación pública QR en vivo** | Generación nativa del código QR y consulta en tiempo real del estado vigente de la habilitación. |
| **Constancia QR imprimible** | Credencial oficial completa dentro de la aplicación con exportación e impresión directa a PDF mediante el servicio nativo de Android. |
| **Visor de Resoluciones PDF** | Descarga autenticada y lectura página por página del documento oficial dentro de la aplicación. |
| **Documentación Art. 4** | Apartado dedicado con filtros por requisitos *Todos*, *Pendientes* y *Presentados*. |
| **Notificaciones** | Alertas nativas en tiempo real y en segundo plano ante cambios de estado, emisión de resoluciones y avisos oficiales. |

---

## Arquitectura

```mermaid
flowchart LR
    Web[Portal Web Razor Pages + HTMX] --> API[Backend .NET 9 + API REST JWT]
    App[App Android Kotlin + Compose] --> API
    API --> Domain[TransporteEscolar.Domain - Res. 122/2018]
    API --> DB[(Base de datos)]
    API --> Docs[(Almacenamiento PDF)]
    API --> Mail[Servicio de Correo OTP / Resoluciones]
```

### Estructura del repositorio

```text
TransporteEscolar/
├── src/
│   ├── TransporteEscolar.Domain/          # Reglas puras Res. 122/2018 (sin dependencias externas)
│   ├── TransporteEscolar.Application/     # Casos de uso y contratos
│   ├── TransporteEscolar.Infrastructure/  # Persistencia EF Core / PostgreSQL
│   └── TransporteEscolar.Web/             # Aplicación web ASP.NET Core 9 y API REST
├── mobile/
│   └── mi-habilitacion/                   # Aplicación Android nativa (Kotlin + Jetpack Compose)
├── tests/
│   ├── TransporteEscolar.Domain.Tests/    # Pruebas unitarias de dominio
│   └── TransporteEscolar.Web.Tests/       # Pruebas de integración web, seguridad y API
├── servicios/
│   ├── go-tareas/                         # Tareas programadas en Go
│   └── rust-documentos/                   # Servicio auxiliar de documentos en Rust
├── db/                                    # Esquema y roles de PostgreSQL
├── docker/                                # Archivos de contenedores
└── scripts/                               # Scripts de automatización y despliegue
```

---

## Puesta en marcha local

### Requisitos
- **.NET 9 SDK** para ejecutar la plataforma web y las pruebas.
- **Android Studio** (JDK 21 y Android SDK 35) para compilar o ejecutar la aplicación móvil.

### 1. Ejecutar la plataforma web
```bash
dotnet run --project src/TransporteEscolar.Web/TransporteEscolar.Web.csproj --urls http://localhost:5080
```
Abrir `http://localhost:5080` en el navegador. Las variables de entorno y credenciales deben configurarse según el entorno local o productivo.

### 2. Ejecutar las pruebas automatizadas
```bash
dotnet test tests/TransporteEscolar.Domain.Tests/TransporteEscolar.Domain.Tests.csproj
dotnet test tests/TransporteEscolar.Web.Tests/TransporteEscolar.Web.Tests.csproj
```

### 3. Compilar la aplicación Android
Abrir la carpeta `mobile/mi-habilitacion` desde **Android Studio**, o compilar desde la terminal:
```bash
cd mobile/mi-habilitacion
./gradlew :app:assembleDebug
```

---

## Marco normativo

Implementa las reglas principales de la **Resolución N° 122/2018 SSTRANSPMIYSPGP**:

- **Cupo de unidades (Art. 6):** hasta 2 unidades para persona física; sin límite para persona jurídica.
- **Antigüedad y vida útil (Arts. 8 y 10):** ingreso máximo de 16 años y vida útil máxima de 22 años.
- **Requisitos documentales (Anexo I, Art. 4, incisos `a` a `m`):** control integral de los 13 requisitos obligatorios.
- **Identificador de licencia (Art. 10 y Anexo III):** código de partido seguido de numeración correlativa.
- **Viajes especiales (Anexo I, Art. 3):** límite de distancia y proporción de adultos acompañantes por alumnos.

---

## Seguridad y accesibilidad

- **Protección HTTP:** `Content-Security-Policy` con nonce por solicitud, `X-Frame-Options: DENY`, `X-Content-Type-Options: nosniff`, `Referrer-Policy`, protección CSRF y limitación de tasa en rutas sensibles.
- **Autenticación y aislamiento:** cookies `HttpOnly` / `SameSite=Lax` (`Secure` en producción) para la web, tokens JWT para la API móvil y aislamiento estricto de rutas por rol.
- **Accesibilidad:** cumplimiento de pautas **WCAG 2.2 AA** con navegación por teclado, contraste adecuado y soporte para reducción de movimiento.
