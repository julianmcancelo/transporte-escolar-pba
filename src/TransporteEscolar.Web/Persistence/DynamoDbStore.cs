using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;

namespace TransporteEscolar.Web.Persistence;

public interface ITransporteDynamoStore
{
    string NombreTabla { get; }
    IReadOnlyList<T> Listar<T>(string pk);
    T? Obtener<T>(string pk, string sk);
    void Guardar<T>(string pk, string sk, T entidad);
    void GuardarEnLote<T>(string pk, IEnumerable<(string Sk, T Entidad)> items);
    int SiguienteSecuencia(string nombreSecuencia, int baseInicial, int incremento = 1);
    bool IntentarMarcarSemilla(string claveSemilla);
    IReadOnlyList<string> ListarXmlClavesProteccion();
    void GuardarXmlClaveProteccion(string friendlyName, string xml);
}

public sealed class DynamoDbStore : ITransporteDynamoStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly IAmazonDynamoDB _client;

    public DynamoDbStore(IAmazonDynamoDB client, string nombreTabla)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        ArgumentException.ThrowIfNullOrWhiteSpace(nombreTabla);
        NombreTabla = nombreTabla.Trim();
    }

    public string NombreTabla { get; }

    public IReadOnlyList<T> Listar<T>(string pk)
    {
        var resultados = new List<T>();
        Dictionary<string, AttributeValue>? startKey = null;

        do
        {
            var req = new QueryRequest
            {
                TableName = NombreTabla,
                ConsistentRead = true,
                KeyConditionExpression = "PK = :pk",
                ExpressionAttributeValues = new Dictionary<string, AttributeValue>
                {
                    [":pk"] = new AttributeValue { S = pk }
                },
                ExclusiveStartKey = startKey
            };

            var resp = _client.QueryAsync(req).GetAwaiter().GetResult();
            if (resp.Items is not null)
            {
                foreach (var item in resp.Items)
                {
                    if (item.TryGetValue("Payload", out var payloadAttr) && !string.IsNullOrWhiteSpace(payloadAttr.S))
                    {
                        var deserializado = JsonSerializer.Deserialize<T>(payloadAttr.S, JsonOptions);
                        if (deserializado is not null)
                        {
                            resultados.Add(deserializado);
                        }
                    }
                }
            }

            startKey = resp.LastEvaluatedKey is { Count: > 0 } ? resp.LastEvaluatedKey : null;
        }
        while (startKey is not null);

        return resultados;
    }

    public T? Obtener<T>(string pk, string sk)
    {
        var req = new GetItemRequest
        {
            TableName = NombreTabla,
            ConsistentRead = true,
            Key = new Dictionary<string, AttributeValue>
            {
                ["PK"] = new AttributeValue { S = pk },
                ["SK"] = new AttributeValue { S = sk }
            }
        };

        var resp = _client.GetItemAsync(req).GetAwaiter().GetResult();
        if (resp.Item is null || !resp.Item.TryGetValue("Payload", out var payloadAttr) || string.IsNullOrWhiteSpace(payloadAttr.S))
        {
            return default;
        }

        return JsonSerializer.Deserialize<T>(payloadAttr.S, JsonOptions);
    }

    public void Guardar<T>(string pk, string sk, T entidad)
    {
        var json = JsonSerializer.Serialize(entidad, JsonOptions);
        var req = new PutItemRequest
        {
            TableName = NombreTabla,
            Item = new Dictionary<string, AttributeValue>
            {
                ["PK"] = new AttributeValue { S = pk },
                ["SK"] = new AttributeValue { S = sk },
                ["Payload"] = new AttributeValue { S = json },
                ["UpdatedAt"] = new AttributeValue { S = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture) }
            }
        };

        _client.PutItemAsync(req).GetAwaiter().GetResult();
    }

    public void GuardarEnLote<T>(string pk, IEnumerable<(string Sk, T Entidad)> items)
    {
        var lista = items.ToList();
        if (lista.Count == 0)
        {
            return;
        }

        GuardarEnLoteAsync(pk, lista).GetAwaiter().GetResult();
    }

    private async Task GuardarEnLoteAsync<T>(string pk, IReadOnlyList<(string Sk, T Entidad)> items)
    {
        var ahora = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);

        foreach (var chunk in items.Chunk(25))
        {
            var pendientes = chunk.Select(item => new WriteRequest
            {
                PutRequest = new PutRequest
                {
                    Item = new Dictionary<string, AttributeValue>
                    {
                        ["PK"] = new AttributeValue { S = pk },
                        ["SK"] = new AttributeValue { S = item.Sk },
                        ["Payload"] = new AttributeValue { S = JsonSerializer.Serialize(item.Entidad, JsonOptions) },
                        ["UpdatedAt"] = new AttributeValue { S = ahora }
                    }
                }
            }).ToList();

            var intento = 0;
            while (pendientes.Count > 0)
            {
                intento++;
                var req = new BatchWriteItemRequest
                {
                    RequestItems = new Dictionary<string, List<WriteRequest>>
                    {
                        [NombreTabla] = pendientes
                    }
                };

                try
                {
                    var resp = await _client.BatchWriteItemAsync(req);
                    if (resp.UnprocessedItems is not null &&
                        resp.UnprocessedItems.TryGetValue(NombreTabla, out var noProcesados) &&
                        noProcesados.Count > 0)
                    {
                        pendientes = noProcesados;
                    }
                    else
                    {
                        pendientes = [];
                        break;
                    }
                }
                catch (ProvisionedThroughputExceededException) when (intento <= 8)
                {
                    // Reintenta con backoff exponencial respetando el tope Always Free (20 WCU).
                }

                if (intento > 8)
                {
                    throw new InvalidOperationException("Se excedió el límite de reintentos al escribir en lote en DynamoDB.");
                }

                var delayMs = Math.Min(3200, 100 * (1 << (intento - 1)));
                await Task.Delay(delayMs);
            }
        }
    }

    public int SiguienteSecuencia(string nombreSecuencia, int baseInicial, int incremento = 1)
    {
        if (incremento < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(incremento), "El incremento debe ser mayor o igual a 1.");
        }

        var req = new UpdateItemRequest
        {
            TableName = NombreTabla,
            Key = new Dictionary<string, AttributeValue>
            {
                ["PK"] = new AttributeValue { S = "META" },
                ["SK"] = new AttributeValue { S = $"SEQ#{nombreSecuencia}" }
            },
            UpdateExpression = "SET Valor = if_not_exists(Valor, :base) + :inc",
            ExpressionAttributeValues = new Dictionary<string, AttributeValue>
            {
                [":base"] = new AttributeValue { N = baseInicial.ToString(CultureInfo.InvariantCulture) },
                [":inc"] = new AttributeValue { N = incremento.ToString(CultureInfo.InvariantCulture) }
            },
            ReturnValues = ReturnValue.UPDATED_NEW
        };

        var resp = _client.UpdateItemAsync(req).GetAwaiter().GetResult();
        if (resp.Attributes is not null &&
            resp.Attributes.TryGetValue("Valor", out var valAttr) &&
            int.TryParse(valAttr.N, NumberStyles.Integer, CultureInfo.InvariantCulture, out var numero))
        {
            return numero;
        }

        throw new InvalidOperationException($"No se pudo obtener el siguiente valor de la secuencia '{nombreSecuencia}'.");
    }

    public bool IntentarMarcarSemilla(string claveSemilla)
    {
        var req = new PutItemRequest
        {
            TableName = NombreTabla,
            Item = new Dictionary<string, AttributeValue>
            {
                ["PK"] = new AttributeValue { S = "META" },
                ["SK"] = new AttributeValue { S = claveSemilla },
                ["MarkedAt"] = new AttributeValue { S = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture) }
            },
            ConditionExpression = "attribute_not_exists(PK)"
        };

        try
        {
            _client.PutItemAsync(req).GetAwaiter().GetResult();
            return true;
        }
        catch (ConditionalCheckFailedException)
        {
            return false;
        }
    }

    public IReadOnlyList<string> ListarXmlClavesProteccion()
    {
        var xmls = new List<string>();
        Dictionary<string, AttributeValue>? startKey = null;

        do
        {
            var req = new QueryRequest
            {
                TableName = NombreTabla,
                ConsistentRead = true,
                KeyConditionExpression = "PK = :pk",
                ExpressionAttributeValues = new Dictionary<string, AttributeValue>
                {
                    [":pk"] = new AttributeValue { S = "DPKEY" }
                },
                ExclusiveStartKey = startKey
            };

            var resp = _client.QueryAsync(req).GetAwaiter().GetResult();
            if (resp.Items is not null)
            {
                foreach (var item in resp.Items)
                {
                    if (item.TryGetValue("Xml", out var xmlAttr) && !string.IsNullOrWhiteSpace(xmlAttr.S))
                    {
                        xmls.Add(xmlAttr.S);
                    }
                }
            }

            startKey = resp.LastEvaluatedKey is { Count: > 0 } ? resp.LastEvaluatedKey : null;
        }
        while (startKey is not null);

        return xmls;
    }

    public void GuardarXmlClaveProteccion(string friendlyName, string xml)
    {
        var sk = string.IsNullOrWhiteSpace(friendlyName) ? Guid.NewGuid().ToString("N") : friendlyName.Trim();
        var req = new PutItemRequest
        {
            TableName = NombreTabla,
            Item = new Dictionary<string, AttributeValue>
            {
                ["PK"] = new AttributeValue { S = "DPKEY" },
                ["SK"] = new AttributeValue { S = sk },
                ["Xml"] = new AttributeValue { S = xml },
                ["UpdatedAt"] = new AttributeValue { S = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture) }
            }
        };

        _client.PutItemAsync(req).GetAwaiter().GetResult();
    }
}
