# Cadena de confianza de firma digital

El sistema valida la firma digital de las resoluciones contra los certificados de esta carpeta.
Sin ellos, toda firma figura como "No confiable".

Descargá estos archivos de las páginas oficiales y guardalos acá, con extensión `.crt`:

| Archivo sugerido | Certificado | Dónde se publica |
| --- | --- | --- |
| `ac-raiz-2007.crt` | AC Raíz de la República Argentina 2007 | argentina.gob.ar/firmadigital/acraiz |
| `ac-raiz-2016.crt` | AC Raíz de la República Argentina 2016 | argentina.gob.ar/firmadigital/acraiz |
| `ac-onti-2020.crt` | AC ONTI 2020 | AC ONTI > Descargas y tutoriales |
| `ac-onti.crt` | AC ONTI | AC ONTI > Descargas y tutoriales |
| `ac-modernizacion-pfdr.crt` | AC Modernización-PFDR (Firmar.gob.ar) | AC ONTI > Descargas y tutoriales |

Antes de confiar en un certificado raíz, compará su huella SHA-256
(`openssl x509 -in ac-raiz-2016.crt -noout -fingerprint -sha256`) con la que publica la AC Raíz.

Los certificados autofirmados se toman como raíz; el resto, como intermedios.
Se puede usar otra carpeta con la variable `FIRMA_DIGITAL_CADENA_DIR`.

## Variables de entorno

- `FIRMA_DIGITAL_EXIGIR=true`: rechaza resoluciones sin firma digital válida. Por defecto `false`: acepta el PDF y avisa.
- `FIRMA_DIGITAL_FIRMANTES=20123456789,27123456780`: CUIL de los funcionarios que pueden firmar resoluciones (opcional).
- `FIRMA_DIGITAL_OCSP=false`: no consulta la revocación en línea.

Un PDF con la firma rota o modificado después de firmarse se rechaza siempre.
