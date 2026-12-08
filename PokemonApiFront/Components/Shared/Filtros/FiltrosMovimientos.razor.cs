using Microsoft.AspNetCore.Components;

namespace PokemonApiFront.Components.Shared.Filtros
{
    public partial class FiltrosMovimientos
    {
        [Parameter] public string Busqueda { get; set; } = string.Empty;
        [Parameter] public EventCallback<string> BusquedaChanged { get; set; }

        [Parameter] public Tipo? Tipo { get; set; }
        [Parameter] public EventCallback<Tipo?> TipoChanged { get; set; }

        [Parameter] public CategoriaMovimiento? Categoria { get; set; }
        [Parameter] public EventCallback<CategoriaMovimiento?> CategoriaChanged { get; set; }

        [Parameter] public string Orden { get; set; } = "nombre";
        [Parameter] public string EstadoUso { get; set; } = "todos";
        [Parameter] public EventCallback<string> OrdenChanged { get; set; }

        [Parameter] public bool Ascendente { get; set; } = true;
        [Parameter] public EventCallback<bool> AscendenteChanged { get; set; }

        [Parameter] public int Resultados { get; set; }
        [Parameter] public int Total { get; set; }
        [Parameter] public EventCallback OnLimpiar { get; set; }
        [Parameter] public EventCallback<string> EstadoUsoChanged { get; set; }

        private async Task CambiarEstadoUso(ChangeEventArgs args)
            => await EstadoUsoChanged.InvokeAsync(args.Value?.ToString() ?? "todos");

        private readonly Dictionary<string, string> _opcionesOrden = new()
        {
            ["nombre"] = "Nombre",
            ["poder"] = "Poder"
        };

        private bool HayFiltrosActivos =>
                !string.IsNullOrWhiteSpace(Busqueda)
                || Tipo is not null
                || Categoria is not null
                || EstadoUso != "todos"
                || Orden != "nombre"
                || !Ascendente;

        private async Task CambiarCategoria(ChangeEventArgs args)
        {
            var valor = args.Value?.ToString();
            await CategoriaChanged.InvokeAsync(
                string.IsNullOrWhiteSpace(valor) ? null : Enum.Parse<CategoriaMovimiento>(valor));
        }
    }
}
