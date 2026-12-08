using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using PokemonApiFront.Components.Shared.Comunes;

namespace PokemonApiFront.Components.Pages;

public partial class Movimientos
{
    [Inject] private MovimientosApiService MovimientosService { get; set; } = default!;
    [Inject] private PokemonsApiService PokemonsService { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;
    [Inject] private ToastService Toasts { get; set; } = default!;
    
    private List<MovimientoDTO> _movimientos = [];
    private List<PokemonDTO> _pokemonsQueLoTienen = [];
    private List<PokemonDTO> _pokemonsQuePuedenAprenderlo = [];
    private List<PokemonDTO> _catalogoPokemons = [];

    private HashSet<int> _pokemonsAsignados = [];
    private HashSet<int> _pokemonsPosiblesSeleccion = [];

    private MovimientoDTO? _movimientoSeleccionado;
    private MovimientoFormularioModel _formulario = new();
    private Modal _modal = default!;

    private int? _editandoId;
    private int _paginaActual = 1;
    private int _tamanoPagina = 10;

    private string? _errorCarga;
    private string? _mensajeAsignados;
    private string? _errorAsignados;
    private string? _mensajePosibles;
    private string? _errorPosibles;

    private bool _mostrarFormulario;
    private bool _cargando;
    private bool _cargandoRelaciones;
    private bool _guardando;
    private bool _guardandoAsignados;
    private bool _guardandoPosibles;
    private bool HayCambiosSinGuardar =>
                _mostrarFormulario || _editandoId is not null;

    private string _busqueda = string.Empty;

    private string Busqueda
    {
        get => _busqueda;
        set
        {
            if (_busqueda == value) return;
            _busqueda = value;
            _paginaActual = 1;
        }
    }

    private Tipo? _tipoFiltro;

    private Tipo? TipoFiltro
    {
        get => _tipoFiltro;
        set
        {
            if (_tipoFiltro == value) return;
            _tipoFiltro = value;
            _paginaActual = 1;
        }
    }

    private CategoriaMovimiento? _categoriaFiltro;

    private CategoriaMovimiento? CategoriaFiltro
    {
        get => _categoriaFiltro;
        set
        {
            if (_categoriaFiltro == value) return;
            _categoriaFiltro = value;
            _paginaActual = 1;
        }
    }

    private string _orden = "nombre";

    private string Orden
    {
        get => _orden;
        set
        {
            if (_orden == value) return;
            _orden = value;
            _paginaActual = 1;
        }
    }

    private bool _ascendente = true;

    private bool Ascendente
    {
        get => _ascendente;
        set
        {
            if (_ascendente == value) return;
            _ascendente = value;
            _paginaActual = 1;
        }
    }

    private string _estadoUso = "todos";
    private string EstadoUso
    {
        get => _estadoUso;
        set
        {
            if (_estadoUso == value) return;
            _estadoUso = value;
            _paginaActual = 1;
        }
    }

    protected override async Task OnInitializedAsync()
    {
        await CargarMovimientosAsync();
    }

    

    private List<MovimientoDTO> MovimientosFiltrados
    {
        get
        {
            IEnumerable<MovimientoDTO> consulta = _movimientos;

            if (!string.IsNullOrWhiteSpace(Busqueda))
            {
                consulta = consulta.Where(m =>
                    m.Nombre.Contains(Busqueda, StringComparison.OrdinalIgnoreCase));
            }

            if (TipoFiltro is { } tipo)
                consulta = consulta.Where(m => m.Tipo == tipo);

            if (CategoriaFiltro is { } categoria)
                consulta = consulta.Where(m => m.Categoria == categoria);

            consulta = EstadoUso switch
            {
                "en-uso" => consulta.Where(m => m.CantidadPokemonsQueLoTienen > 0),
                "sin-uso" => consulta.Where(m => m.CantidadPokemonsQueLoTienen == 0),
                "huerfanos" => consulta.Where(m => m.CantidadPokemonsQuePuedenAprenderlo == 0),
                _ => consulta
            };

            return AplicarOrden(consulta).ToList();
        }
    }

    private List<MovimientoDTO> MovimientosPaginados
    {
        get
        {
            var filtrados = MovimientosFiltrados;

            var totalPaginas = filtrados.Count == 0
                ? 1
                : (int)Math.Ceiling(filtrados.Count / (double)_tamanoPagina);

            if (_paginaActual > totalPaginas)
                _paginaActual = totalPaginas;

            return filtrados
                .Skip((_paginaActual - 1) * _tamanoPagina)
                .Take(_tamanoPagina)
                .ToList();
        }
    }

    private IEnumerable<MovimientoDTO> AplicarOrden(IEnumerable<MovimientoDTO> consulta)
    {
        if (Ascendente)
        {
            return Orden switch
            {
                "poder" => consulta.OrderBy(m => m.Poder),
                "uso" => consulta.OrderBy(m => m.CantidadPokemonsQueLoTienen),
                _ => consulta.OrderBy(m => m.Nombre)
            };
        }

        return Orden switch
        {
            "poder" => consulta.OrderByDescending(m => m.Poder),
            "uso" => consulta.OrderByDescending(m => m.CantidadPokemonsQueLoTienen),
            _ => consulta.OrderByDescending(m => m.Nombre)
        };
    }

    private async Task CargarMovimientosAsync()
    {
        _cargando = true;
        _errorCarga = null;

        try
        {
            _movimientos = await MovimientosService.GetMovimientosAsync();
            _catalogoPokemons = await PokemonsService.GetPokemonsAsync(); // <-- Necesitas inyectar esto
            AjustarPagina();
        }
        catch (HttpRequestException ex)
        {
            _errorCarga = $"No se pudo conectar con la API: {ex.Message}";
        }
        finally
        {
            _cargando = false;
        }
    }

    private void AbrirFormularioCreacion()
    {
        _editandoId = null;
        _formulario = new MovimientoFormularioModel();
        _mostrarFormulario = true;
    }

    private void AbrirFormularioEdicion(MovimientoDTO movimiento)
    {
        CerrarRelaciones();

        _editandoId = movimiento.Id;
        _mostrarFormulario = false;

        _formulario = new MovimientoFormularioModel
        {
            Nombre = movimiento.Nombre,
            Tipo = movimiento.Tipo,
            Categoria = movimiento.Categoria,
            Poder = movimiento.Poder
        };
    }

    private void AlternarEdicion(MovimientoDTO movimiento)
    {
        if (_editandoId == movimiento.Id)
        {
            CerrarFormulario();
            return;
        }

        CerrarRelaciones();
        AbrirFormularioEdicion(movimiento);
    }

    private void CerrarFormulario()
    {
        _mostrarFormulario = false;
        _editandoId = null;
        _formulario = new MovimientoFormularioModel();
    }

    private async Task GuardarAsync()
    {
        var errorValidacion = ValidarPoderSegunCategoria();

        if (errorValidacion is not null)
        {
            Toasts.MostrarError(errorValidacion);
            return;
        }

        _guardando = true;

        try
        {
            var nombre = _formulario.Nombre.Trim();

            if (_editandoId is null)
            {
                var dto = new CreateMovimientoDto
                {
                    Nombre = nombre,
                    Tipo = _formulario.Tipo,
                    Categoria = _formulario.Categoria,
                    Poder = _formulario.Poder
                };

                var resultado = await MovimientosService.CrearAsync(dto);

                if (!resultado.Exito)
                {
                    Toasts.MostrarError(resultado.Error ?? "No se pudo crear el movimiento.");
                    return;
                }

                Toasts.MostrarExito($"{nombre} se ha creado correctamente.");
            }
            else
            {
                var dto = new UpdateMovimientoDto
                {
                    Nombre = nombre,
                    Tipo = _formulario.Tipo,
                    Categoria = _formulario.Categoria,
                    Poder = _formulario.Poder
                };

                var resultado = await MovimientosService.ActualizarAsync(
                    _editandoId.Value, dto);

                if (!resultado.Exito)
                {
                    Toasts.MostrarError(resultado.Error ?? "No se pudo actualizar el movimiento.");
                    return;
                }

                Toasts.MostrarExito($"{nombre} se ha actualizado correctamente.");
            }

            CerrarFormulario();
            await CargarMovimientosAsync();
            AjustarPagina();
        }
        catch (HttpRequestException ex)
        {
            Toasts.MostrarError($"No se pudo conectar con la API: {ex.Message}");
        }
        finally
        {
            _guardando = false;
        }
    }

    private async Task GuardarAsignadosAsync()
    {
        if (_movimientoSeleccionado is null) return;

        _guardandoAsignados = true;
        _mensajeAsignados = null;
        _errorAsignados = null;

        try
        {
            var resultado = await MovimientosService.ActualizarPokemonsPorMovimientoAsync(
                _movimientoSeleccionado.Id,
                _pokemonsAsignados.ToList());

            if (!resultado.Exito)
            {
                _errorAsignados = resultado.Error;
                Toasts.MostrarError(resultado.Error ?? "No se pudieron guardar los asignados.");
                return;
            }

            _mensajeAsignados = "Asignados actualizados.";
            Toasts.MostrarExito("Asignados actualizados.");

            await VerRelacionesAsync(_movimientoSeleccionado);
        }
        finally
        {
            _guardandoAsignados = false;
        }
    }

    private async Task GuardarPosiblesAsync()
    {
        if (_movimientoSeleccionado is null) return;

        _guardandoPosibles = true;
        _mensajePosibles = null;
        _errorPosibles = null;

        try
        {
            var resultado = await MovimientosService.ActualizarPokemonsPorMovimientoPosibleAsync(
                _movimientoSeleccionado.Id,
                _pokemonsPosiblesSeleccion.ToList());

            if (!resultado.Exito)
            {
                _errorPosibles = resultado.Error;
                Toasts.MostrarError(resultado.Error ?? "No se pudieron guardar los posibles.");
                return;
            }

            _mensajePosibles = "Posibles actualizados.";
            Toasts.MostrarExito("Posibles actualizados.");

            await VerRelacionesAsync(_movimientoSeleccionado);
        }
        finally
        {
            _guardandoPosibles = false;
        }
    }

    private static string ObtenerTituloEliminar(MovimientoDTO movimiento)
    {
        if (movimiento.CantidadPokemonsQueLoTienen > 0)
        {
            return $"No se puede eliminar: {movimiento.CantidadPokemonsQueLoTienen} Pokemon lo tienen asignado.";
        }

        if (movimiento.CantidadPokemonsQuePuedenAprenderlo > 0)
        {
            return $"Se eliminará también de los movimientos posibles de {movimiento.CantidadPokemonsQuePuedenAprenderlo} Pokemon.";
        }

        return "Eliminar movimiento";
    }

    private async Task EliminarAsync(MovimientoDTO movimiento)
    {
        var enUso = movimiento.CantidadPokemonsQueLoTienen > 0
            || movimiento.CantidadPokemonsQuePuedenAprenderlo > 0;

        var mensaje = enUso
            ? $"{movimiento.Nombre} está asignado a {movimiento.CantidadPokemonsQueLoTienen} Pokemon y es aprendible por {movimiento.CantidadPokemonsQuePuedenAprenderlo}."
            : $"¿Seguro que quieres eliminar {movimiento.Nombre}? Esta acción no se puede deshacer.";

        var confirmado = await _modal.MostrarAsync(
            "Eliminar movimiento",
            mensaje,
            textoConfirmar: "Eliminar",
            tipo: TipoModal.Peligro);

        if (!confirmado)
            return;

        var resultado = await MovimientosService.EliminarAsync(movimiento.Id);

        if (!resultado.Exito)
        {
            Toasts.MostrarError(resultado.Error ?? "No se pudo eliminar el movimiento.");
            return;
        }

        if (_movimientoSeleccionado?.Id == movimiento.Id)
            CerrarRelaciones();

        if (_editandoId == movimiento.Id)
            CerrarFormulario();

        Toasts.MostrarExito($"{movimiento.Nombre} se ha eliminado correctamente.");
        await CargarMovimientosAsync();
        AjustarPagina();
    }

    private async Task VerRelacionesAsync(MovimientoDTO movimiento)
    {
        _errorCarga = null;
        _mostrarFormulario = false;
        _movimientoSeleccionado = movimiento;

        _pokemonsQueLoTienen = [];
        _pokemonsQuePuedenAprenderlo = [];

        _cargandoRelaciones = true;
        LimpiarFeedbackRelaciones();

        try
        {
            var tareaAsignados = MovimientosService.GetPokemonsPorMovimientoAsync(movimiento.Id);
            var tareaPosibles = MovimientosService.GetPokemonsPorMovimientoPosibleAsync(movimiento.Id);

            await Task.WhenAll(tareaAsignados, tareaPosibles);

            _pokemonsQueLoTienen = await tareaAsignados;
            _pokemonsQuePuedenAprenderlo = await tareaPosibles;

            // --- ESTO ES CLAVE ---
            _pokemonsAsignados = _pokemonsQueLoTienen.Select(p => p.Id).ToHashSet();
            _pokemonsPosiblesSeleccion = _pokemonsQuePuedenAprenderlo.Select(p => p.Id).ToHashSet();
        }
        catch (HttpRequestException ex)
        {
            _errorCarga = $"No se pudieron cargar las relaciones: {ex.Message}";
            Toasts.MostrarError(_errorCarga);
        }
        finally
        {
            _cargandoRelaciones = false;
        }
    }

    private void AlternarAsignado(int pokemonId)
    {
        _mensajeAsignados = null;
        _errorAsignados = null;

        if (!_pokemonsAsignados.Remove(pokemonId))
        {
            if (!_pokemonsPosiblesSeleccion.Contains(pokemonId))
            {
                _errorAsignados = "Este Pokemon no puede aprender este movimiento.";
                return;
            }

            _pokemonsAsignados.Add(pokemonId);
        }
    }

    private void AlternarPosible(int pokemonId)
    {
        _mensajePosibles = null;
        _errorPosibles = null;

        if (_pokemonsPosiblesSeleccion.Remove(pokemonId))
        {
            if (_pokemonsAsignados.Remove(pokemonId))
            {
                var nombre = _catalogoPokemons.FirstOrDefault(p => p.Id == pokemonId)?.Nombre ?? "El Pokemon";
                _mensajePosibles = $"{nombre} también se ha quitado de los asignados.";
            }

            return;
        }

        _pokemonsPosiblesSeleccion.Add(pokemonId);
    }

    private void LimpiarAsignados()
    {
        _mensajeAsignados = null;
        _errorAsignados = null;
        _pokemonsAsignados.Clear();
    }

    private void LimpiarPosibles()
    {
        _mensajePosibles = null;
        _errorPosibles = null;
        _pokemonsPosiblesSeleccion.Clear();
        _pokemonsAsignados.Clear();
    }

    private void LimpiarFeedbackRelaciones()
    {
        _mensajeAsignados = null;
        _errorAsignados = null;
        _mensajePosibles = null;
        _errorPosibles = null;
    }

    private async Task AlternarRelaciones(MovimientoDTO movimiento)
    {
        if (_movimientoSeleccionado?.Id == movimiento.Id)
        {
            CerrarRelaciones();
            return;
        }

        CerrarFormulario();
        await VerRelacionesAsync(movimiento); // Sin el _ =
    }

    private void CerrarRelaciones()
    {
        _movimientoSeleccionado = null;
        _pokemonsQueLoTienen = [];
        _pokemonsQuePuedenAprenderlo = [];
        _cargandoRelaciones = false;
    }

    private string? ValidarPoderSegunCategoria()
    {
        if (_formulario.Categoria == CategoriaMovimiento.Estado)
        {
            if (_formulario.Poder != 0)
                _formulario.Poder = 0;

            return null;
        }

        return _formulario.Poder <= 0
            ? "Si la categoría es Fisico o Especial, el poder debe ser mayor que 0."
            : null;
    }

    private void AjustarPagina()
    {
        var total = MovimientosFiltrados.Count;
        var maxPagina = Math.Ceiling(total / (double)_tamanoPagina);

        if (maxPagina == 0)
            maxPagina = 1;

        if (_paginaActual > maxPagina)
            _paginaActual = (int)maxPagina;
    }

    private void LimpiarFiltros()
    {
        Busqueda = string.Empty;
        TipoFiltro = null;
        CategoriaFiltro = null;
        EstadoUso = "todos";
        Orden = "nombre";
        Ascendente = true;
        _paginaActual = 1;

        CerrarFormulario();
        CerrarRelaciones();
    }

    private readonly Dictionary<string, string> _opcionesOrden = new()
    {
        ["nombre"] = "Nombre",
        ["poder"] = "Poder",
        ["uso"] = "En uso"
    };
}