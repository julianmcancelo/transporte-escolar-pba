using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Xml.Linq;
using TransporteEscolar.Domain.Habilitaciones;
using TransporteEscolar.Web.Models;
using TransporteEscolar.Web.Persistence;
using TransporteEscolar.Web.Services;

namespace TransporteEscolar.Web.Tests;

public sealed class DynamoDbPersistenciaTests
{
    [Fact]
    public void HabilitacionesWebService_SemillaIdempotenteYComparteCambiosEntreInstancias()
    {
        var store = new FakeTransporteDynamoStore();

        var instancia1 = new HabilitacionesWebService(store);
        var instancia2 = new HabilitacionesWebService(store);

        Assert.Equal(4, instancia2.Listar().Count);

        var creada = instancia1.Crear(
            new CrearHabilitacionInput(
                "M-000123/2026",
                TipoTramite.Nueva,
                "Pérez, Juan Carlos",
                "20-30111222-3",
                "Av. 25 de Mayo 100, Lanús",
                "jperez@correo.com",
                TipoTitular.PersonaFisica,
                AlcanceServicio.Comunal,
                "Lanús",
                null,
                new DateOnly(2026, 3, 2),
                new DateOnly(2026, 12, 18),
                "AF 555 ZZ",
                "Mercedes-Benz Sprinter",
                2023,
                19,
                new DateOnly(2027, 5, 1),
                new DateOnly(2027, 5, 1),
                Enum.GetValues<TipoDocumento>(),
                PresentarInmediatamente: false),
            "admin@transporte.gba.gob.ar");

        Assert.Equal("hab-0005", creada.Id);
        Assert.Equal(EstadoHabilitacion.BORRADOR, creada.Estado);

        var recuperada = instancia2.ObtenerPorId("hab-0005");
        Assert.NotNull(recuperada);
        Assert.Equal("M-000123/2026", recuperada.NumeroExpediente);
        Assert.Equal("Pérez, Juan Carlos", recuperada.TitularNombre);
        Assert.Single(recuperada.Unidades);
        Assert.Equal("AF 555 ZZ", recuperada.Unidades[0].Dominio);
        Assert.Equal(13, recuperada.Checklist.Count);
        Assert.Single(recuperada.Auditoria);
    }

    [Fact]
    public void HabilitacionesWebService_RoundTripCompletoChecklistVinculosTransicionesEImpresion()
    {
        var store = new FakeTransporteDynamoStore();
        var s1 = new HabilitacionesWebService(store);

        var creada = s1.Crear(
            new CrearHabilitacionInput(
                "P-000777/2026",
                TipoTramite.Renovacion,
                "Transportes Lanús S.R.L.",
                "30-71122334-9",
                "Margarita Weild 1200, Lanús",
                "contacto@transportelanus.com.ar",
                TipoTitular.PersonaJuridica,
                AlcanceServicio.Comunal,
                "Lanús",
                null,
                new DateOnly(2026, 3, 2),
                new DateOnly(2026, 12, 18),
                "AG 777 AA",
                "Iveco Daily",
                2024,
                21,
                new DateOnly(2027, 6, 1),
                new DateOnly(2027, 6, 1),
                [TipoDocumento.DniOEstatutos],
                PresentarInmediatamente: false),
            "operador");

        var s2 = new HabilitacionesWebService(store);
        Assert.Equal(12, s2.MarcarTodosDocumentosPresentados(creada.Id, "operador"));
        Assert.True(s2.ActualizarVinculos(
            creada.Id,
            ["Gómez, Juan", "Rodríguez, Luis"],
            ["Sosa, Ana"],
            ["ESCUELA PRIMARIA N° 1", "INSTITUTO SAN JOSÉ"],
            "operador"));

        Assert.True(s2.EjecutarAccion(creada.Id, AccionHabilitacion.Presentar, null, "operador"));
        Assert.True(s2.EjecutarAccion(creada.Id, AccionHabilitacion.TomarRevision, null, "revisor"));
        Assert.True(s2.EjecutarAccion(creada.Id, AccionHabilitacion.DictamenFavorable, "Cumple requisitos", "revisor"));
        Assert.True(s2.EjecutarAccion(creada.Id, AccionHabilitacion.EmitirResolucion, null, "revisor"));
        Assert.True(s2.EjecutarAccion(creada.Id, AccionHabilitacion.Notificar, null, "admin"));

        var s3 = new HabilitacionesWebService(store);
        var habilitada = s3.ObtenerPorId(creada.Id);
        Assert.NotNull(habilitada);
        Assert.Equal(EstadoHabilitacion.HABILITADA, habilitada.Estado);
        Assert.Equal("168-0005", habilitada.NumeroLicencia);
        Assert.Equal(2, habilitada.ConductoresAsignados?.Count);
        Assert.Single(habilitada.CeladoresAsignados!);
        Assert.Equal(2, habilitada.ColegiosAsignados?.Count);

        var codigo = $"{habilitada.Id.ToUpperInvariant()}-2026";
        Assert.True(s3.RegistrarImpresionCredencial(habilitada.Id, codigo, habilitada.NumeroLicencia!, "admin"));

        var porCodigo = new HabilitacionesWebService(store).ObtenerPorCodigoVerificacion(codigo);
        Assert.NotNull(porCodigo);
        Assert.Contains(porCodigo.Auditoria, a => a.Accion == "Impresión de credencial");
    }

    [Fact]
    public void PadronService_PersistePersonasVehiculosYColegiosEnLoteConDeduplicacion()
    {
        var store = new FakeTransporteDynamoStore();
        var padron1 = new PadronService(store);

        var persona = padron1.CrearPersona(new CrearPersonaPadronInput(
            "Laura",
            null,
            "Gómez",
            "35230531",
            "27352305319",
            TipoTitular.PersonaFisica,
            RolPadron.Conductor,
            new DateOnly(1990, 4, 15),
            "Chubut 3051",
            "Lanús Oeste",
            "Lanús",
            "laura@correo.com",
            "1144445555",
            "D2",
            new DateOnly(2028, 4, 15)));

        var vehiculo = padron1.CrearVehiculo(new CrearVehiculoPadronInput(
            "AF 321 XY",
            "Mercedes-Benz",
            "Sprinter 416",
            2022,
            null,
            null,
            19,
            new DateOnly(2027, 3, 1),
            "La Caja",
            "POL-999",
            new DateOnly(2027, 3, 1),
            new DateOnly(2026, 9, 1),
            persona.Id));

        var insertados = padron1.CrearColegiosEnLote(
        [
            new CrearColegioPadronInput("06000100", "ESCUELA N° 1", "Primario", "Av. 25 de Mayo 131", "Lanús Oeste", "Lanús", null, -34.7061, -58.3915),
            new CrearColegioPadronInput("06000100", "ESCUELA N° 1 DUPLICADA", "Primario", "Otra calle", "Lanús Oeste", "Lanús", null, -34.7062, -58.3916),
            new CrearColegioPadronInput("06000200", "JARDÍN N° 905", "Inicial", "Ejército de los Andes 2100", "Valentín Alsina", "Lanús", null, -34.6850, -58.4120)
        ]);

        Assert.Equal(2, insertados);

        var padron2 = new PadronService(store);
        var buscada = padron2.BuscarPersonaPorDniCuit("35.230.531");
        Assert.NotNull(buscada);
        Assert.Equal(persona.Id, buscada.Persona.Id);

        var vehiculoRecuperado = padron2.ObtenerVehiculoPorDominio("AF321XY");
        Assert.NotNull(vehiculoRecuperado);
        Assert.Equal(vehiculo.Id, vehiculoRecuperado.Id);

        var colegios = padron2.ListarColegios();
        Assert.Equal(2, colegios.Count);
        Assert.Contains(colegios, c => c.Cue == "06000200" && c.Localidad == "Valentín Alsina");
    }

    [Fact]
    public void UsuariosService_SemillaIdempotenteCreaAutenticaYCambiaRol()
    {
        var store = new FakeTransporteDynamoStore();
        var u1 = new UsuariosService(store);
        var u2 = new UsuariosService(store);

        Assert.Equal(3, u2.Listar().Count);
        Assert.NotNull(u2.Autenticar("admin@transporte.gba.gob.ar", "Admin2026!"));

        var (exito, error, creado) = u1.Crear("Nuevo Operador", "operador@lanus.gob.ar", RolesSistema.Revisor, "ClaveSegura2026!");
        Assert.True(exito, error);
        Assert.NotNull(creado);

        var (cambioOk, _) = u2.CambiarRol(creado.Id, RolesSistema.Administrador);
        Assert.True(cambioOk);

        var u3 = new UsuariosService(store);
        var autenticado = u3.Autenticar("operador@lanus.gob.ar", "ClaveSegura2026!");
        Assert.NotNull(autenticado);
        Assert.Equal(RolesSistema.Administrador, autenticado.Rol);
    }

    [Fact]
    public void UsuariosYDashboard_FiltranYPersistenPorPartido()
    {
        var store = new FakeTransporteDynamoStore();
        var usuarios = new UsuariosService(store);

        var (ok, err, creado) = usuarios.Crear("Operador Avellaneda", "avellaneda@transporte.gba.gob.ar", RolesSistema.Revisor, "ClaveSegura2026!", "Avellaneda");
        Assert.True(ok, err);
        Assert.NotNull(creado);
        Assert.Equal("Avellaneda", creado.Partido);

        var (okCambio, _) = usuarios.CambiarPartido(creado.Id, "Lomas de Zamora");
        Assert.True(okCambio);

        var recargado = new UsuariosService(store).Autenticar("avellaneda@transporte.gba.gob.ar", "ClaveSegura2026!");
        Assert.NotNull(recargado);
        Assert.Equal("Lomas de Zamora", recargado.Partido);

        var hab = new HabilitacionesWebService(store);
        var soloLanus = hab.Listar(partido: "Lanus");
        Assert.Single(soloLanus);
        Assert.Equal("hab-0001", soloLanus[0].Id);

        var dashQuilmes = hab.ObtenerDashboard("Quilmes");
        Assert.Equal(1, dashQuilmes.TotalHabilitaciones);
        Assert.Equal(0, hab.ObtenerDashboard("Avellaneda").TotalHabilitaciones);
    }

    [Fact]
    public void DynamoDbDataProtectionXmlRepository_GuardaYRecuperaClavesXml()
    {
        var store = new FakeTransporteDynamoStore();
        var repo1 = new DynamoDbDataProtectionXmlRepository(store);

        repo1.StoreElement(new XElement("key", new XAttribute("id", "k1"), new XElement("masterKey", "abc")), "key-1");
        repo1.StoreElement(new XElement("key", new XAttribute("id", "k2"), new XElement("masterKey", "def")), "key-2");

        var repo2 = new DynamoDbDataProtectionXmlRepository(store);
        var elementos = repo2.GetAllElements();

        Assert.Equal(2, elementos.Count);
        Assert.Contains(elementos, e => e.Attribute("id")?.Value == "k1");
        Assert.Contains(elementos, e => e.Attribute("id")?.Value == "k2");
    }

    private sealed class FakeTransporteDynamoStore : ITransporteDynamoStore
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, string>> _particiones = new();
        private readonly ConcurrentDictionary<string, int> _secuencias = new();
        private readonly ConcurrentDictionary<string, byte> _semillas = new();
        private readonly ConcurrentDictionary<string, string> _dpKeys = new();

        public string NombreTabla => "TransporteEscolarTest";

        public IReadOnlyList<T> Listar<T>(string pk)
        {
            if (!_particiones.TryGetValue(pk, out var tabla))
            {
                return [];
            }

            return tabla.Values
                .Select(json => JsonSerializer.Deserialize<T>(json, JsonOptions)!)
                .ToList();
        }

        public T? Obtener<T>(string pk, string sk)
        {
            if (!_particiones.TryGetValue(pk, out var tabla) || !tabla.TryGetValue(sk, out var json))
            {
                return default;
            }

            return JsonSerializer.Deserialize<T>(json, JsonOptions);
        }

        public void Guardar<T>(string pk, string sk, T entidad)
        {
            var tabla = _particiones.GetOrAdd(pk, _ => new ConcurrentDictionary<string, string>());
            tabla[sk] = JsonSerializer.Serialize(entidad, JsonOptions);
        }

        public void GuardarEnLote<T>(string pk, IEnumerable<(string Sk, T Entidad)> items)
        {
            var tabla = _particiones.GetOrAdd(pk, _ => new ConcurrentDictionary<string, string>());
            foreach (var (sk, entidad) in items)
            {
                tabla[sk] = JsonSerializer.Serialize(entidad, JsonOptions);
            }
        }

        public int SiguienteSecuencia(string nombreSecuencia, int baseInicial, int incremento = 1)
        {
            return _secuencias.AddOrUpdate(
                nombreSecuencia,
                _ => baseInicial + incremento,
                (_, actual) => actual + incremento);
        }

        public bool IntentarMarcarSemilla(string claveSemilla) => _semillas.TryAdd(claveSemilla, 1);

        public IReadOnlyList<string> ListarXmlClavesProteccion() => _dpKeys.Values.ToList();

        public void GuardarXmlClaveProteccion(string friendlyName, string xml)
        {
            var key = string.IsNullOrWhiteSpace(friendlyName) ? Guid.NewGuid().ToString("N") : friendlyName;
            _dpKeys[key] = xml;
        }
    }
}
