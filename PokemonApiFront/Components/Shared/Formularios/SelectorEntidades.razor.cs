using Microsoft.AspNetCore.Components;

namespace PokemonApiFront.Components.Shared.Formularios;

public partial class SelectorEntidades<TItem>
{
    [Parameter] public string Titulo { get; set; } = string.Empty;
    [Parameter] public string Descripcion { get; set; } = string.Empty;
    [Parameter] public string TextoGuardar { get; set; } = "Guardar";
    [Parameter] public string TextoVacio { get; set; } = "Nada seleccionado.";
    [Parameter] public string TextoSinResultados { get; set; } = "No hay resultados.";
    [Parameter] public string PlaceholderBusqueda { get; set; } = "Buscar...";
    [Parameter] public string NombreEntidadPlural { get; set; } = "elementos";

    [Parameter, EditorRequired] public List<TItem> Catalogo { get; set; } = [];
    [Parameter, EditorRequired] public HashSet<int> Seleccionados { get; set; } = [];

    [Parameter, EditorRequired] public Func<TItem, int> ObtenerId { get; set; } = default!;
    [Parameter, EditorRequired] public Func<TItem, string> ObtenerNombre { get; set; } = default!;
    [Parameter, EditorRequired] public RenderFragment<TItem> FilaPlantilla { get; set; } = default!;

    [Parameter] public RenderFragment? FiltrosExtra { get; set; }
    [Parameter] public Func<TItem, bool>? FiltroExtra { get; set; }

    [Parameter] public HashSet<int>? Permitidos { get; set; }
    [Parameter] public int? MaximoSeleccionados { get; set; }

    [Parameter] public bool Guardando { get; set; }
    [Parameter] public string? Mensaje { get; set; }
    [Parameter] public string? Error { get; set; }

    [Parameter] public EventCallback<int> OnAlternar { get; set; }
    [Parameter] public EventCallback OnGuardar { get; set; }
    [Parameter] public EventCallback OnLimpiar { get; set; }

    private List<TItem> _filtrados = [];
    private string _busqueda = string.Empty;

    private bool HaAlcanzadoLimite =>
        MaximoSeleccionados is { } maximo && Seleccionados.Count >= maximo;

    private bool SuperaLimite =>
        MaximoSeleccionados is { } maximo && Seleccionados.Count > maximo;

    private List<int> Invalidos =>
        Permitidos is null
            ? []
            : Seleccionados.Where(id => !Permitidos.Contains(id)).ToList();

    private bool PuedeGuardar =>
            !Guardando && !SuperaLimite && Invalidos.Count == 0;

    private List<string> Avisos
    {
        get
        {
            var avisos = new List<string>();

            if (SuperaLimite)
            {
                avisos.Add(
                    $"Has seleccionado {Seleccionados.Count} {NombreEntidadPlural} y el máximo es {MaximoSeleccionados}.");
            }

            if (Invalidos.Count > 0)
            {
                var nombres = Catalogo
                    .Where(item => Invalidos.Contains(ObtenerId(item)))
                    .Select(ObtenerNombre);

                avisos.Add(
                    $"No permitidos seleccionados: {string.Join(", ", nombres)}. Quítalos para poder guardar.");
            }

            return avisos;
        }
    }

    private string MotivoNoGuardar
    {
        get
        {
            if (Guardando) return "Operación en curso.";
            if (SuperaLimite) return "Has superado el máximo permitido.";
            if (Invalidos.Count > 0) return "Hay elementos no permitidos seleccionados.";
            return string.Empty;
        }
    }

    protected override void OnParametersSet()
    {
        AplicarFiltros();
    }

    public void RefrescarFiltros()
    {
        AplicarFiltros();
        StateHasChanged();
    }

    private void CambiarBusqueda(ChangeEventArgs args)
    {
        _busqueda = args.Value?.ToString() ?? string.Empty;
        AplicarFiltros();
    }

    private void AplicarFiltros()
    {
        IEnumerable<TItem> consulta = Catalogo;

        if (!string.IsNullOrWhiteSpace(_busqueda))
        {
            consulta = consulta.Where(item =>
                ObtenerNombre(item).Contains(_busqueda, StringComparison.OrdinalIgnoreCase));
        }

        if (FiltroExtra is not null)
            consulta = consulta.Where(FiltroExtra);

        consulta = consulta.Where(item =>
            EsPermitido(ObtenerId(item)) || Seleccionados.Contains(ObtenerId(item)));

        _filtrados = consulta
            .OrderBy(ObtenerNombre)
            .ToList();
    }

    private IEnumerable<TItem> ObtenerSeleccionados()
    {
        return Catalogo
            .Where(item => Seleccionados.Contains(ObtenerId(item)))
            .OrderBy(ObtenerNombre);
    }

    private bool EsPermitido(int id) =>
        Permitidos is null || Permitidos.Contains(id);

    private bool PuedeSeleccionar(int id)
    {
        if (Seleccionados.Contains(id)) return true;
        if (!EsPermitido(id)) return false;
        return !HaAlcanzadoLimite;
    }

    private async Task AlternarAsync(int id)
    {
        await OnAlternar.InvokeAsync(id);
    }

    private async Task LimpiarAsync()
    {
        await OnLimpiar.InvokeAsync();
    }
}