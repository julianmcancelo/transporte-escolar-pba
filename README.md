# 🚌 Plataforma de Habilitaciones de Transporte Escolar — PBA / Lanús

[![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![ASP.NET Core Razor Pages](https://img.shields.io/badge/ASP.NET%20Core-Razor%20Pages%20%2B%20HTMX-00699C)](https://learn.microsoft.com/aspnet/core/razor-pages/)
[![AWS Lambda](https://img.shields.io/badge/AWS-Lambda%20%2B%20DynamoDB-FF9900?logo=amazonaws&logoColor=white)](https://aws.amazon.com/lambda/)
[![Normativa](https://img.shields.io/badge/Normativa-Res.%20122%2F2018%20PBA-1E6B44)](#marco-normativo)
[![WCAG 2.2 AA](https://img.shields.io/badge/Accesibilidad-WCAG%202.2%20AA-00507A)](#seguridad-y-accesibilidad)

Sistema administrativo integral para la gestión de habilitaciones de transporte escolar en la Provincia de Buenos Aires (**Dirección General de Movilidad y Transporte · Lanús Gobierno**), diseñado conforme a la **Resolución N° 122/2018 SSTRANSPMIYSPGP (Anexos I, II y III)**.

> 🌐 **Demo en vivo (AWS Lambda + DynamoDB, `us-east-2`):**  
> **https://q3wzswn3vtqo4szp4pdwcbmjja0rigea.lambda-url.us-east-2.on.aws/**

---

## ✨ Funcionalidades principales

- **Tablero operativo y flujo completo de trámites:** máquina de estados (`BORRADOR` → `PRESENTADA` → `EN_REVISION` → `OBSERVADA` / `DICTAMEN_FAVORABLE` → `RESOLUCION_EMITIDA` → `HABILITADA` → `SUSPENDIDA` / `VENCIDA` / `FINALIZADA`) con auditoría inmutable.
- **Asistente guiado de 6 pasos (`/Habilitaciones/Crear`):** carga inteligente de expediente (`L-NNNNNN/AAAA`), búsqueda en padrón con HTMX, vista previa en vivo de **chapa patente argentina** (modelo anterior `ABC 123` hasta 2015 y Mercosur `AA 123 BB` desde 2016), cálculo de antigüedad, designación de choferes/celadores/colegios y checklist documental del Art. 4.
- **Credencial oficial CR80 y verificación pública QR (`/Habilitaciones/Credencial/{id}` y `/Verificar/{codigo}`):** tarjeta frente/dorso interactiva con giro 3D, numeración Art. 10 (`168-XXXX` para Lanús), impresión optimizada y QR SVG verificable sin exponer datos personales (Ley 25.326).
- **Mapa geolocalizado de colegios y barrios (`/Colegios`):** Leaflet con mapa base IGN Argenmap Gris, polígonos de los **41 barrios tradicionales de Lanús**, **26 barrios populares RENABAP**, límites oficiales e importación directa desde **API Georef** (424 establecimientos reales).
- **Padrón unificado y control de acceso por roles:** gestión de titulares, conductores (licencia D2), celadores, flota vehicular y usuarios (`Administrador`, `Revisor`, `Consulta`).

---

## 🏗️ Arquitectura y stack

```text
TransporteEscolar/
├── src/
│   ├── TransporteEscolar.Domain/          # Reglas puras Res. 122/2018 (sin dependencias externas)
│   ├── TransporteEscolar.Application/     # Casos de uso y contratos
│   ├── TransporteEscolar.Infrastructure/  # Persistencia EF Core / PostgreSQL
│   └── TransporteEscolar.Web/             # ASP.NET Core 9 Razor Pages + HTMX + Tailwind + DynamoDB
├── tests/
│   ├── TransporteEscolar.Domain.Tests/    # 65 pruebas unitarias de dominio
│   └── TransporteEscolar.Web.Tests/       # 56 pruebas web, credencial, asistente y persistencia
├── servicios/
│   ├── go-tareas/                         # Tareas batch en Go (vencimientos y exportación RPTE)
│   └── rust-documentos/                   # Servicio Rust para validación y generación de PDF
├── db/                                    # Esquema PostgreSQL 16 y roles de base de datos
├── docker/                                # Dockerfiles y docker-compose
└── scripts/
    ├── deploy-aws-lambda.ps1              # Despliegue Always Free en AWS Lambda + DynamoDB
    └── cleanup-aws-lambda.ps1             # Eliminación completa de recursos en AWS
```

---

## 🚀 Puesta en marcha local

### Requisitos
- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)

### Ejecutar la aplicación web
```bash
dotnet run --project src/TransporteEscolar.Web/TransporteEscolar.Web.csproj --urls http://localhost:5080
```
Abrí **http://localhost:5080** e ingresá con cualquiera de los usuarios de demostración:

| Rol | Correo | Contraseña |
|---|---|---|
| **Administrador** | `admin@transporte.gba.gob.ar` | `Admin2026!` |
| **Revisor** | `revisor@transporte.gba.gob.ar` | `Revisor2026!` |
| **Consulta** | `consulta@transporte.gba.gob.ar` | `Consulta2026!` |

### Ejecutar las pruebas
```bash
dotnet test tests/TransporteEscolar.Domain.Tests/TransporteEscolar.Domain.Tests.csproj
dotnet test tests/TransporteEscolar.Web.Tests/TransporteEscolar.Web.Tests.csproj
```

---

## ☁️ Despliegue en AWS (Always Free · `$0/mes`)

La aplicación está preparada para ejecutarse en **AWS Lambda (`provided.al2023`, `arm64`)** con **Function URL HTTPS** y persistencia en **Amazon DynamoDB** (`STANDARD`, capacidad aprovisionada fija `20 RCU / 20 WCU` sin auto-scaling, dentro de los límites Always Free):

```powershell
# Desplegar o actualizar en AWS (us-east-2)
powershell -ExecutionPolicy Bypass -File scripts/deploy-aws-lambda.ps1

# Eliminar todos los recursos creados en AWS
powershell -ExecutionPolicy Bypass -File scripts/cleanup-aws-lambda.ps1
```

---

## 📜 Marco normativo

Implementa las reglas de la **Resolución N° 122/2018 SSTRANSPMIYSPGP**:
- **Cupo de unidades (Art. 6):** hasta 2 unidades para persona física; sin límite para persona jurídica.
- **Antigüedad y vida útil (Arts. 8 y 10):** ingreso máximo 16 años; vida útil máxima 22 años.
- **Requisitos de presentación (Anexo I, Art. 4, incisos `a` a `m`):** checklist completo de 13 requisitos.
- **Identificador de licencia (Art. 10 y Anexo III):** 3 dígitos de partido (`168` Lanús) + 4 dígitos correlativos.
- **Viajes especiales (Anexo I, Art. 3):** hasta 200 km, 1 adulto cada 10 alumnos (redondeo hacia arriba).

---

## 🔒 Seguridad y accesibilidad

- **CSP estricta con nonce por solicitud**, `X-Frame-Options: DENY`, `X-Content-Type-Options: nosniff`, `Referrer-Policy` y protección CSRF en todos los formularios.
- **Cookies `HttpOnly` + `SameSite=Lax`** y persistencia de claves `DataProtection` en DynamoDB.
- **Accesibilidad WCAG 2.2 AA:** navegación completa por teclado, contraste ≥ 4,5:1, etiquetas explícitas y soporte para `prefers-reduced-motion`.
