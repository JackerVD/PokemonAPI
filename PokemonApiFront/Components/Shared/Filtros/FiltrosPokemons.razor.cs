using Microsoft.AspNetCore.Components;

namespace PokemonApiFront.Components.Shared.Filtros;

public partial class FiltrosPokemons
{
    [Parameter] public string Busqueda { get; set; } = string.Empty;
    [Parameter] public EventCallback<string> BusquedaChanged { get; set; }

    [Parameter] public Tipo? TipoPrincipal { get; set; }
    [Parameter] public EventCallback<Tipo?> TipoPrincipalChanged { get; set; }

    [Parameter] public Tipo? TipoSecundario { get; set; }
    [Parameter] public EventCallback<Tipo?> TipoSecundarioChanged { get; set; }

    [Parameter] public string EstadoMovimientos { get; set; } = "todos";
    [Parameter] public EventCallback<string> EstadoMovimientosChanged { get; set; }

    [Parameter] public string Orden { get; set; } = "nombre";
    [Parameter] public EventCallback<string> OrdenChanged { get; set; }

    [Parameter] public bool Ascendente { get; set; } = true;
    [Parameter] public EventCallback<bool> AscendenteChanged { get; set; }

    [Parameter] public int Resultados { get; set; }
    [Parameter] public int Total { get; set; }
    [Parameter] public EventCallback OnLimpiar { get; set; }

    private readonly Dictionary<string, string> _opcionesOrden = new()
    {
        ["nombre"] = "Nombre",
        ["salud"] = "Salud",
        ["ataque"] = "Ataque",
        ["defensa"] = "Defensa",
        ["velocidad"] = "Velocidad"
    };

    private bool HayFiltrosActivos =>
        !string.IsNullOrWhiteSpace(Busqueda)
        || TipoPrincipal is not null
        || TipoSecundario is not null
        || EstadoMovimientos != "todos"
        || Orden != "nombre"
        || !Ascendente;

    private async Task CambiarEstadoMovimientos(ChangeEventArgs args)
    {
        await EstadoMovimientosChanged.InvokeAsync(
            args.Value?.ToString() ?? "todos");
    }
}