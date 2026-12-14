# Cadena de confianza de firma digital

## Cómo se usa

1. El funcionario firma el PDF de la resolución por fuera del sistema (token o Firmar.gob.ar).
2. Se carga el PDF firmado en el expediente.
3. El sistema valida la firma solo: que el documento no se haya modificado, que el certificado
   venga de la cadena oficial (AC Raíz) y que no esté revocado. La app muestra quién firmó.

Lo único que hay que configurar es esta carpeta. Sin los certificados oficiales, toda firma figura como "No confiable".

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

## Opcional

Nada de esto hace falta para que funcione:

- `FIRMA_DIGITAL_EXIGIR=true`: rechaza resoluciones sin firma digital válida. Por defecto `false`: acepta el PDF y avisa.
- `FIRMA_DIGITAL_FIRMANTES=20123456789,27123456780`: control extra para aceptar solo a ciertos funcionarios por CUIL.
  Si no se define, se acepta cualquier firma válida de la cadena oficial.
- `FIRMA_DIGITAL_OCSP=false`: no consulta la revocación en línea.

Un PDF con la firma rota o modificado después de firmarse se rechaza siempre.
