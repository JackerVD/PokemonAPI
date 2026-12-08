using Microsoft.AspNetCore.Components;

namespace PokemonApiFront.Components.Shared.Formularios;

public partial class SelectorMovimientos
{
    [Parameter] public string Titulo { get; set; } = string.Empty;
    [Parameter] public string Descripcion { get; set; } = string.Empty;
    [Parameter] public string TextoGuardar { get; set; } = "Guardar";
    [Parameter] public string? Mensaje { get; set; }
    [Parameter] public string? Error { get; set; }

    [Parameter] public List<MovimientoDTO> Catalogo { get; set; } = [];
    [Parameter] public HashSet<int> Seleccionados { get; set; } = [];
    [Parameter] public HashSet<int>? Permitidos { get; set; }
    [Parameter] public int? MaximoSeleccionados { get; set; }
    [Parameter] public bool Guardando { get; set; }


    [Parameter] public EventCallback<int> OnAlternar { get; set; }
    [Parameter] public EventCallback OnGuardar { get; set; }
    [Parameter] public EventCallback OnLimpiar { get; set; }

    private List<MovimientoDTO> _filtrados = [];
    private string _busqueda = string.Empty;
    private Tipo? _tipoFiltro;
    private CategoriaMovimiento? _categoriaFiltro;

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

    private string MotivoNoGuardar
    {
        get
        {
            if (Guardando) return "Operación en curso.";
            if (SuperaLimite) return "Has superado el máximo permitido.";
            if (Invalidos.Count > 0) return "Hay movimientos no aprendibles seleccionados.";
            return string.Empty;
        }
    }

    private List<string> Avisos
    {
        get
        {
            var avisos = new List<string>();

            if (SuperaLimite)
            {
                avisos.Add(
                    $"Has seleccionado {Seleccionados.Count} movimientos y el máximo es {MaximoSeleccionados}.");
            }

            if (Invalidos.Count > 0)
            {
                var nombres = Catalogo
                    .Where(m => Invalidos.Contains(m.Id))
                    .Select(m => m.Nombre);

                avisos.Add(
                    $"No aprendibles seleccionados: {string.Join(", ", nombres)}. Quítalos para poder guardar.");
            }

            if (!Guardando && Permitidos is not null && Permitidos.Count == 0)
            {
                avisos.Add(
                    "Este Pokemon no tiene movimientos posibles. Añádelos primero en el selector de posibles.");
            }

            return avisos;
        }
    }

    protected override void OnParametersSet()
    {
        AplicarFiltros();
    }

    private void AplicarFiltros()
    {
        IEnumerable<MovimientoDTO> consulta = Catalogo;

        if (!string.IsNullOrWhiteSpace(_busqueda))
        {
            consulta = consulta.Where(m =>
                m.Nombre.Contains(_busqueda, StringComparison.OrdinalIgnoreCase));
        }

        if (_tipoFiltro is { } tipo)
            consulta = consulta.Where(m => m.Tipo == tipo);

        if (_categoriaFiltro is { } categoria)
            consulta = consulta.Where(m => m.Categoria == categoria);

        _filtrados = consulta
                    .Where(m =>
                        EsPermitido(m.Id) ||
                        Seleccionados.Contains(m.Id))
                    .OrderBy(m => m.Nombre)
                    .ToList();
    }

    private void CambiarBusqueda(ChangeEventArgs args)
    {
        _busqueda = args.Value?.ToString() ?? string.Empty;
        AplicarFiltros();
    }

    private void CambiarTipo(ChangeEventArgs args)
    {
        var valor = args.Value?.ToString();
        _tipoFiltro = string.IsNullOrWhiteSpace(valor) ? null : Enum.Parse<Tipo>(valor);
        AplicarFiltros();
    }

    private void CambiarCategoria(ChangeEventArgs args)
    {
        var valor = args.Value?.ToString();
        _categoriaFiltro = string.IsNullOrWhiteSpace(valor)
            ? null
            : Enum.Parse<CategoriaMovimiento>(valor);
        AplicarFiltros();
    }

    private bool EsPermitido(int movimientoId) =>
        Permitidos is null || Permitidos.Contains(movimientoId);

    private bool EsInvalido(int movimientoId) =>
        Permitidos is not null && !Permitidos.Contains(movimientoId);

    private bool PuedeSeleccionar(int movimientoId)
    {
        if (Seleccionados.Contains(movimientoId)) return true;
        if (!EsPermitido(movimientoId)) return false;
        return !HaAlcanzadoLimite;
    }

    private IEnumerable<MovimientoDTO> ObtenerSeleccionados()
    {
        return Catalogo
            .Where(m => Seleccionados.Contains(m.Id))
            .OrderBy(m => m.Nombre);
    }

    private async Task AlternarAsync(int movimientoId)
    {
        await OnAlternar.InvokeAsync(movimientoId);
    }

    private async Task GuardarAsync()
    {
        if (!PuedeGuardar) return;
        await OnGuardar.InvokeAsync();
    }

    private async Task LimpiarAsync()
    {
        await OnLimpiar.InvokeAsync();
    }
}