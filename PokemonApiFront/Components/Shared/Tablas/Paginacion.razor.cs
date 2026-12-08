using Microsoft.AspNetCore.Components;

namespace PokemonApiFront.Components.Shared.Tablas
{
    public partial class Paginacion
    {
        [Parameter] public int PaginaActual { get; set; } = 1;
        [Parameter] public EventCallback<int> PaginaActualChanged { get; set; }

        [Parameter] public int TamanoPagina { get; set; } = 10;
        [Parameter] public EventCallback<int> TamanoPaginaChanged { get; set; }

        [Parameter] public int TotalElementos { get; set; }

        private int TotalPaginas =>
            TotalElementos == 0
                ? 1
                : (int)Math.Ceiling(TotalElementos / (double)TamanoPagina);

        private int Desde =>
            TotalElementos == 0 ? 0 : ((PaginaActual - 1) * TamanoPagina) + 1;

        private int Hasta =>
            Math.Min(PaginaActual * TamanoPagina, TotalElementos);

        private async Task IrA(int pagina)
        {
            if (pagina < 1 || pagina > TotalPaginas || pagina == PaginaActual)
                return;

            await PaginaActualChanged.InvokeAsync(pagina);
        }

        private async Task CambiarTamano(ChangeEventArgs args)
        {
            if (!int.TryParse(args.Value?.ToString(), out var tamano))
                return;

            if (tamano == TamanoPagina)
                return;

            await PaginaActualChanged.InvokeAsync(1);
            await TamanoPaginaChanged.InvokeAsync(tamano);
        }

        private IEnumerable<int> ObtenerPaginasVisibles()
        {
            const int margen = 1;

            for (var pagina = 1; pagina <= TotalPaginas; pagina++)
            {
                var esExtremo = pagina == 1 || pagina == TotalPaginas;
                var esCercana = Math.Abs(pagina - PaginaActual) <= margen;

                if (esExtremo || esCercana)
                {
                    yield return pagina;
                }
                else if (pagina == 2 || pagina == TotalPaginas - 1)
                {
                    yield return -1;
                }
            }
        }
    }
}
