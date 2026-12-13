namespace TransporteEscolar.Web.Models;

/// <summary>
/// Catálogo curado de marcas y modelos habituales para transporte escolar y utilitarios en Argentina.
/// </summary>
public static class CatalogoVehiculos
{
    public static readonly IReadOnlyDictionary<string, string[]> ModelosPorMarca =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Mercedes-Benz"] =
            [
                "Sprinter 311 CDI", "Sprinter 315 CDI", "Sprinter 415 CDI", "Sprinter 416 CDI",
                "Sprinter 515 CDI", "Sprinter 516 CDI", "Sprinter 517 CDI", "Vito Tourer", "LO 915", "LO 916"
            ],
            ["Renault"] =
            [
                "Master L1H1", "Master L2H2", "Master L3H2", "Master Minibús", "Trafic", "Kangoo"
            ],
            ["Ford"] =
            [
                "Transit Minibús", "Transit Van Mediana", "Transit Van Larga", "Transit Chasis",
                "EcoSport", "Ranger", "Courier"
            ],
            ["Iveco"] =
            [
                "Daily 35C15", "Daily 45-170", "Daily 50C17", "Daily 55C17", "Daily 70C17", "Daily Minibús"
            ],
            ["Peugeot"] =
            [
                "Boxer 330M", "Boxer 350LH", "Boxer Minibús", "Expert", "Partner"
            ],
            ["Fiat"] =
            [
                "Ducato Combinato", "Ducato MaxiCargo", "Ducato Minibús", "Scudo", "Doblo", "Fiorino"
            ],
            ["Citroën"] =
            [
                "Jumper L2H2", "Jumper L3H2", "Jumper Minibús", "Jumpy", "Berlingo"
            ],
            ["Volkswagen"] =
            [
                "Crafter 35", "Crafter 50", "Transporter", "Caravelle", "Amarok"
            ],
            ["Toyota"] =
            [
                "Hiace Commuter", "Hiace Wagon", "Hiace Furgón", "Hilux", "SW4"
            ],
            ["Hyundai"] =
            [
                "H1 12 Pasajeros", "H1 Full", "Staria", "County"
            ],
            ["Kia"] =
            [
                "Carnival", "Besta", "Pregio"
            ],
            ["Agrale"] =
            [
                "MA 8.5", "MA 9.2", "MA 10.0", "MT 12.0"
            ],
            ["Chevrolet"] =
            [
                "Spin 7 Asientos", "Express", "S10", "Trailblazer"
            ],
            ["Nissan"] =
            [
                "NV350 Urvan", "Frontier", "NV200"
            ]
        };

    public static IReadOnlyList<string> Marcas => ModelosPorMarca.Keys.ToList();
}
