# Plataforma de Habilitaciones de Transporte Escolar — PBA / Lanús

Sistema administrativo y aplicación móvil nativa para la gestión de habilitaciones de transporte escolar en la Provincia de Buenos Aires (**Dirección General de Movilidad y Transporte · Lanús Gobierno**), diseñado conforme a la **Resolución N° 122/2018 SSTRANSPMIYSPGP (Anexos I, II y III)**.

---

## Descripción general

La plataforma centraliza el ciclo de vida completo de las habilitaciones de transporte escolar, integrando un portal web de gestión municipal con una aplicación móvil para transportistas y un sistema de verificación pública mediante código QR.

---

## Funcionalidades principales

### Plataforma Web (ASP.NET Core 9 Razor Pages + HTMX)
- **Gestión de trámites:** tablero operativo y máquina de estados completa (`BORRADOR`, `PRESENTADA`, `EN_REVISION`, `OBSERVADA`, `DICTAMEN_FAVORABLE`, `RESOLUCION_EMITIDA`, `HABILITADA`, `SUSPENDIDA`, `VENCIDA`, `FINALIZADA`) con registro de auditoría inmutable.
- **Asistente de carga guiado:** alta de expedientes, búsqueda en padrón, validación de patentes argentinas (formato anterior y Mercosur), control de antigüedad vehicular, asignación de personal y establecimientos, y checklist documental del Art. 4.
- **Resoluciones, credenciales y verificación pública:** emisión y resguardo de resoluciones en PDF, envío de notificaciones por correo, generación de credenciales oficiales CR80, constancias imprimibles y verificación pública mediante código QR sin exposición de datos personales (Ley 25.326).
- **Portal del Transportista:** acceso simplificado para contribuyentes mediante DNI o CUIT/CUIL y código de verificación temporal de 6 dígitos enviado por correo electrónico.
- **Notificaciones Push:** panel administrativo para enviar avisos generales o dirigidos por DNI/CUIT a la aplicación móvil.
- **Mapa geolocalizado:** visualización de establecimientos educativos y barrios del distrito.

### Aplicación Móvil Android — Mi Habilitación (`mobile/mi-habilitacion`)
Desarrollada en **Kotlin** con **Jetpack Compose** y **Material 3**:
- **Ingreso seguro:** autenticación mediante DNI o CUIT/CUIL con código temporal de 6 dígitos, o acceso con correo y contraseña.
- **Consulta de expedientes:** visualización de estado, Licencia Art. 10, vencimientos, progreso documental y chapas patentes de las unidades habilitadas.
- **Verificación pública QR en vivo:** generación nativa del código QR y consulta en tiempo real del estado vigente de la habilitación.
- **Constancia QR imprimible:** credencial digital oficial dentro de la aplicación con exportación e impresión directa en PDF mediante el servicio nativo de Android.
- **Visor de Resoluciones PDF:** descarga autenticada y lectura página por página del documento oficial dentro de la aplicación.
- **Documentación Art. 4:** apartado dedicado con filtros por requisitos pendientes y presentados.
- **Notificaciones:** alertas en tiempo real y en segundo plano ante cambios de estado, emisión de resoluciones y avisos oficiales.

---

## Estructura del repositorio

```text
TransporteEscolar/
├── src/
│   ├── TransporteEscolar.Domain/          # Reglas de negocio (Res. 122/2018)
│   ├── TransporteEscolar.Application/     # Casos de uso y contratos
│   ├── TransporteEscolar.Infrastructure/  # Persistencia EF Core / PostgreSQL
│   └── TransporteEscolar.Web/             # Aplicación web ASP.NET Core 9 y API REST
├── mobile/
│   └── mi-habilitacion/                   # Aplicación Android nativa (Kotlin + Compose)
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
- **.NET 9 SDK** para la plataforma web y las pruebas.
- **Android Studio** (JDK 21 y Android SDK 35) para compilar o ejecutar la aplicación móvil.

### Ejecutar la aplicación web
```bash
dotnet run --project src/TransporteEscolar.Web/TransporteEscolar.Web.csproj --urls http://localhost:5080
```
Luego abrir `http://localhost:5080` en el navegador. Las credenciales iniciales y variables de entorno deben configurarse según el entorno local o productivo.

### Ejecutar las pruebas automatizadas
```bash
dotnet test tests/TransporteEscolar.Domain.Tests/TransporteEscolar.Domain.Tests.csproj
dotnet test tests/TransporteEscolar.Web.Tests/TransporteEscolar.Web.Tests.csproj
```

### Compilar la aplicación Android
Abrir la carpeta `mobile/mi-habilitacion` desde Android Studio, o compilar desde la terminal:
```bash
cd mobile/mi-habilitacion
./gradlew :app:assembleDebug
```

---

## Marco normativo

El sistema contempla las disposiciones principales de la **Resolución N° 122/2018 SSTRANSPMIYSPGP**:
- **Cupo de unidades (Art. 6):** hasta 2 unidades para persona física y sin límite para persona jurídica.
- **Antigüedad y vida útil (Arts. 8 y 10):** ingreso máximo de 16 años y vida útil máxima de 22 años.
- **Requisitos documentales (Anexo I, Art. 4, incisos `a` a `m`):** control integral de 13 requisitos obligatorios.
- **Identificador de licencia (Art. 10 y Anexo III):** código de partido seguido de numeración correlativa.
- **Viajes especiales (Anexo I, Art. 3):** límite de distancia y proporción de adultos acompañantes por alumnos.

---

## Seguridad y accesibilidad

- Cabeceras de seguridad HTTP (`Content-Security-Policy` con nonce por solicitud, `X-Frame-Options`, `X-Content-Type-Options`, `Referrer-Policy`), protección CSRF y limitación de tasa en rutas sensibles.
- Autenticación con cookies `HttpOnly` / `SameSite=Lax` para la web, tokens JWT para la API móvil y aislamiento estricto de vistas según rol.
- Diseño accesible conforme a pautas **WCAG 2.2 AA**, con navegación por teclado y contraste adecuado.
