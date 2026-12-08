using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using PokemonApiFront.Components.Shared.Comunes;

namespace PokemonApiFront.Components.Pages;

public partial class Pokemons
{
    // ---------- Inyeccion de dependencias ----------

    [Inject]
    private PokemonsApiService PokemonsService { get; set; } = default!;

    [Inject]
    private MovimientosApiService MovimientosService { get; set; } = default!;

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    [Inject]
    private ToastService Toasts { get; set; } = default!;

    // ---------- Datos cargados ----------

    private List<PokemonDTO> _pokemons = [];
    private List<MovimientoDTO> _catalogoMovimientos = [];

    // ---------- Estado de paneles ----------

    private PokemonDTO? _pokemonSeleccionado;
    private PokemonFormularioModel _formulario = new();
    private Modal _modal = default!;

    private int? _editandoId;

    private HashSet<int> _movimientosAsignados = [];
    private HashSet<int> _movimientosPosibles = [];

    // ---------- Estado de operaciones ----------

    private bool _mostrarFormulario;
    private bool _cargando;
    private bool _guardando;
    private bool _guardandoAsignados;
    private bool _guardandoPosibles;
    private bool HayCambiosSinGuardar =>
        _mostrarFormulario
        || _editandoId is not null
        || HayMovimientosModificados;


    private string? _errorCarga;
    private string? _mensajeAsignados;
    private string? _errorAsignados;
    private string? _mensajePosibles;
    private string? _errorPosibles;

    // ---------- Filtros y orden ----------

    private int _paginaActual = 1;
    private int _tamanoPagina = 10;

    private string _busqueda = string.Empty;

    private string Busqueda
    {
        get => _busqueda;
        set
        {
            if (_busqueda == value)
                return;

            _busqueda = value;
            _paginaActual = 1;
        }
    }

    private Tipo? _tipoPrincipalFiltro;

    private Tipo? TipoPrincipalFiltro
    {
        get => _tipoPrincipalFiltro;
        set
        {
            if (_tipoPrincipalFiltro == value)
                return;

            _tipoPrincipalFiltro = value;
            _paginaActual = 1;
        }
    }

    private Tipo? _tipoSecundarioFiltro;

    private Tipo? TipoSecundarioFiltro
    {
        get => _tipoSecundarioFiltro;
        set
        {
            if (_tipoSecundarioFiltro == value)
                return;

            _tipoSecundarioFiltro = value;
            _paginaActual = 1;
        }
    }

    private string _estadoMovimientos = "todos";

    private string EstadoMovimientos
    {
        get => _estadoMovimientos;
        set
        {
            if (_estadoMovimientos == value)
                return;

            _estadoMovimientos = value;
            _paginaActual = 1;
        }
    }

    private string _orden = "nombre";

    private string Orden
    {
        get => _orden;
        set
        {
            if (_orden == value)
                return;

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
            if (_ascendente == value)
                return;

            _ascendente = value;
            _paginaActual = 1;
        }
    }

    // ---------- Propiedades computadas ----------

    private List<PokemonDTO> PokemonsFiltrados
    {
        get
        {
            IEnumerable<PokemonDTO> consulta = _pokemons;

            if (!string.IsNullOrWhiteSpace(Busqueda))
            {
                consulta = consulta.Where(p =>
                    p.Nombre.Contains(Busqueda, StringComparison.OrdinalIgnoreCase));
            }

            if (TipoPrincipalFiltro is { } tipo1)
            {
                consulta = consulta.Where(p =>
                    p.Tipos.Count > 0 && p.Tipos[0] == tipo1);
            }

            if (TipoSecundarioFiltro is { } tipo2)
            {
                consulta = consulta.Where(p =>
                    p.Tipos.Count > 1 && p.Tipos[1] == tipo2);
            }

            consulta = EstadoMovimientos switch
            {
                "completos" => consulta.Where(p => p.Movimientos.Count == 4),
                "incompletos" => consulta.Where(p =>
                    p.Movimientos.Count > 0 && p.Movimientos.Count < 4),
                "sin" => consulta.Where(p => p.Movimientos.Count == 0),
                _ => consulta
            };

            return AplicarOrden(consulta).ToList();
        }
    }

    private List<PokemonDTO> PokemonsPaginados =>
        PokemonsFiltrados
            .Skip((_paginaActual - 1) * _tamanoPagina)
            .Take(_tamanoPagina)
            .ToList();

    private bool HayMovimientosModificados
    {
        get
        {
            if (_pokemonSeleccionado is null)
                return false;

            var asignadosOriginales = _pokemonSeleccionado.Movimientos
                .Select(m => m.Id)
                .ToHashSet();

            var posiblesOriginales = _pokemonSeleccionado.MovimientosPosibles
                .Select(m => m.Id)
                .ToHashSet();

            return !_movimientosAsignados.SetEquals(asignadosOriginales)
                || !_movimientosPosibles.SetEquals(posiblesOriginales);
        }
    }

    // ---------- Ciclo de vida ----------

    protected override async Task OnInitializedAsync()
    {
        await CargarDatosAsync();
    }

    // ---------- Carga de datos ----------

    private async Task CargarDatosAsync()
    {
        _cargando = true;
        _errorCarga = null;

        try
        {
            _pokemons = await PokemonsService.GetPokemonsAsync();
            _catalogoMovimientos = await MovimientosService.GetMovimientosAsync();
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

    private void AjustarPagina()
    {
        var totalPaginas = PokemonsFiltrados.Count == 0
            ? 1
            : (int)Math.Ceiling(PokemonsFiltrados.Count / (double)_tamanoPagina);

        if (_paginaActual > totalPaginas)
            _paginaActual = totalPaginas;
    }

    private async Task RecargarYResincronizarAsync()
    {
        await CargarDatosAsync();
        AjustarPagina();

        if (_pokemonSeleccionado is null)
            return;

        _pokemonSeleccionado = _pokemons
            .FirstOrDefault(p => p.Id == _pokemonSeleccionado.Id);

        SincronizarSetsDesdeSeleccion();
    }

    // ---------- Paneles: edicion ----------

    private void AbrirFormularioCreacion()
    {
        CerrarGestionMovimientos();

        _editandoId = null;
        _formulario = new PokemonFormularioModel();
        _mostrarFormulario = true;
    }

    private void AbrirFormularioEdicion(PokemonDTO pokemon)
    {
        _editandoId = pokemon.Id;
        _mostrarFormulario = false;

        _formulario = new PokemonFormularioModel
        {
            Nombre = pokemon.Nombre,
            SaludTotalBase = pokemon.SaludTotalBase,
            AtaqueBase = pokemon.AtaqueBase,
            DefensaBase = pokemon.DefensaBase,
            AtaqueEspecialBase = pokemon.AtaqueEspecialBase,
            DefensaEspecialBase = pokemon.DefensaEspecialBase,
            VelocidadBase = pokemon.VelocidadBase,
            TipoPrincipal = pokemon.Tipos.FirstOrDefault(),
            TipoSecundario = pokemon.Tipos.Count > 1 ? pokemon.Tipos[1] : null
        };
    }

    private void AlternarEdicion(PokemonDTO pokemon)
    {
        if (_editandoId == pokemon.Id)
        {
            CerrarFormulario();
            return;
        }

        CerrarGestionMovimientos();
        AbrirFormularioEdicion(pokemon);
    }

    private void CerrarFormulario()
    {
        _mostrarFormulario = false;
        _editandoId = null;
        _formulario = new PokemonFormularioModel();
    }

    // ---------- CRUD ----------

    private async Task GuardarAsync()
    {
        var tipos = ObtenerTipos();

        if (tipos is null)
        {
            Toasts.MostrarError("Un Pokemon debe tener 1 o 2 tipos distintos.");
            return;
        }

        _guardando = true;

        try
        {
            var nombre = _formulario.Nombre.Trim();

            if (_editandoId is null)
            {
                var dto = new CreatePokemonDto
                {
                    Nombre = nombre,
                    SaludTotalBase = _formulario.SaludTotalBase,
                    AtaqueBase = _formulario.AtaqueBase,
                    DefensaBase = _formulario.DefensaBase,
                    AtaqueEspecialBase = _formulario.AtaqueEspecialBase,
                    DefensaEspecialBase = _formulario.DefensaEspecialBase,
                    VelocidadBase = _formulario.VelocidadBase,
                    Tipos = tipos
                };

                var resultado = await PokemonsService.CrearAsync(dto);

                if (!resultado.Exito)
                {
                    Toasts.MostrarError(resultado.Error ?? "No se pudo crear el Pokemon.");
                    return;
                }

                Toasts.MostrarExito($"{nombre} se ha creado correctamente.");
            }
            else
            {
                var dto = new UpdatePokemonDto
                {
                    Nombre = nombre,
                    SaludTotalBase = _formulario.SaludTotalBase,
                    AtaqueBase = _formulario.AtaqueBase,
                    DefensaBase = _formulario.DefensaBase,
                    AtaqueEspecialBase = _formulario.AtaqueEspecialBase,
                    DefensaEspecialBase = _formulario.DefensaEspecialBase,
                    VelocidadBase = _formulario.VelocidadBase,
                    Tipos = tipos
                };

                var resultado = await PokemonsService.ActualizarAsync(
                    _editandoId.Value, dto);

                if (!resultado.Exito)
                {
                    Toasts.MostrarError(resultado.Error ?? "No se pudo actualizar el Pokemon.");
                    return;
                }

                Toasts.MostrarExito($"{nombre} se ha actualizado correctamente.");
            }

            CerrarFormulario();
            await CargarDatosAsync();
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

    private async Task EliminarAsync(PokemonDTO pokemon)
    {
        var confirmado = await _modal.MostrarAsync(
            "Eliminar Pokemon",
            $"¿Seguro que quieres eliminar a {pokemon.Nombre}? Esta acción no se puede deshacer.",
            textoConfirmar: "Eliminar",
            tipo: TipoModal.Peligro);

        if (!confirmado)
            return;

        var resultado = await PokemonsService.EliminarAsync(pokemon.Id);

        if (!resultado.Exito)
        {
            Toasts.MostrarError(resultado.Error ?? "No se pudo eliminar el Pokemon.");
            return;
        }

        if (_pokemonSeleccionado?.Id == pokemon.Id)
            CerrarGestionMovimientos();

        if (_editandoId == pokemon.Id)
            CerrarFormulario();

        Toasts.MostrarExito($"{pokemon.Nombre} se ha eliminado correctamente.");
        await CargarDatosAsync();
        AjustarPagina();
    }

    private List<Tipo>? ObtenerTipos()
    {
        var tipos = new List<Tipo> { _formulario.TipoPrincipal };

        if (_formulario.TipoSecundario is { } secundario)
        {
            if (secundario == _formulario.TipoPrincipal)
                return null;

            tipos.Add(secundario);
        }

        return tipos;
    }

    // ---------- Paneles: movimientos ----------

    private void AbrirGestionMovimientos(PokemonDTO pokemon)
    {
        _pokemonSeleccionado = pokemon;
        LimpiarFeedbackMovimientos();
        SincronizarSetsDesdeSeleccion();
    }

    private void AlternarGestionMovimientos(PokemonDTO pokemon)
    {
        if (_pokemonSeleccionado?.Id == pokemon.Id)
        {
            CerrarGestionMovimientos();
            return;
        }

        CerrarFormulario();
        AbrirGestionMovimientos(pokemon);
    }

    private void CerrarGestionMovimientos()
    {
        _pokemonSeleccionado = null;
        _movimientosAsignados = [];
        _movimientosPosibles = [];
        LimpiarFeedbackMovimientos();
    }

    private void LimpiarFeedbackMovimientos()
    {
        _mensajeAsignados = null;
        _errorAsignados = null;
        _mensajePosibles = null;
        _errorPosibles = null;
    }

    private void SincronizarSetsDesdeSeleccion()
    {
        if (_pokemonSeleccionado is null)
            return;

        _movimientosAsignados = _pokemonSeleccionado.Movimientos
            .Select(m => m.Id)
            .ToHashSet();

        _movimientosPosibles = _pokemonSeleccionado.MovimientosPosibles
            .Select(m => m.Id)
            .ToHashSet();
    }

    // ---------- Seleccion de movimientos ----------

    private void AlternarAsignado(int movimientoId)
    {
        _mensajeAsignados = null;
        _errorAsignados = null;

        if (_movimientosAsignados.Remove(movimientoId))
            return;

        if (!_movimientosPosibles.Contains(movimientoId))
        {
            _errorAsignados = "Ese movimiento no es aprendible por este Pokemon.";
            return;
        }

        if (_movimientosAsignados.Count >= 4)
        {
            _errorAsignados = "Un Pokemon no puede tener más de cuatro movimientos.";
            return;
        }

        _movimientosAsignados.Add(movimientoId);
    }

    private void AlternarPosible(int movimientoId)
    {
        _mensajePosibles = null;
        _errorPosibles = null;

        if (_movimientosPosibles.Remove(movimientoId))
        {
            if (_movimientosAsignados.Remove(movimientoId))
            {
                var nombre = _catalogoMovimientos
                    .FirstOrDefault(m => m.Id == movimientoId)?.Nombre ?? "El movimiento";

                _mensajePosibles =
                    $"{nombre} se ha quitado también de los asignados.";
            }

            return;
        }

        _movimientosPosibles.Add(movimientoId);
    }

    private void LimpiarAsignados()
    {
        _mensajeAsignados = null;
        _errorAsignados = null;
        _movimientosAsignados.Clear();
    }

    private void LimpiarPosibles()
    {
        _mensajePosibles = null;
        _errorPosibles = null;

        _movimientosPosibles.Clear();
        _movimientosAsignados.Clear();
    }

    // ---------- Guardado de movimientos ----------

    private async Task GuardarMovimientosAsync()
    {
        if (_pokemonSeleccionado is null)
            return;

        _guardandoAsignados = true;
        _mensajeAsignados = null;
        _errorAsignados = null;

        try
        {
            var nombre = _pokemonSeleccionado.Nombre;
            var pokemonId = _pokemonSeleccionado.Id;

            var resultado = _movimientosAsignados.Count > 0
                ? await PokemonsService.ReemplazarMovimientosAsync(
                    pokemonId,
                    [.. _movimientosAsignados])
                : await PokemonsService.PatchMovimientosAsync(
                    pokemonId,
                    agregar: [],
                    eliminar: _pokemonSeleccionado.Movimientos
                        .Select(m => m.Id)
                        .ToList());

            if (!resultado.Exito)
            {
                _errorAsignados = resultado.Error;
                Toasts.MostrarError(resultado.Error ?? "No se pudieron guardar los movimientos.");
                return;
            }

            await RecargarYResincronizarAsync();

            _mensajeAsignados = "Cambios guardados.";
            Toasts.MostrarExito($"Movimientos de {nombre} actualizados.");
        }
        catch (HttpRequestException ex)
        {
            _errorAsignados = ex.Message;
            Toasts.MostrarError($"No se pudo conectar con la API: {ex.Message}");
        }
        finally
        {
            _guardandoAsignados = false;
        }
    }

    private async Task GuardarMovimientosPosiblesAsync()
    {
        if (_pokemonSeleccionado is null)
            return;

        _guardandoPosibles = true;
        _mensajePosibles = null;
        _errorPosibles = null;

        try
        {
            var nombre = _pokemonSeleccionado.Nombre;
            var pokemonId = _pokemonSeleccionado.Id;

            var asignadosQueSePerderan = _pokemonSeleccionado.Movimientos
                .Where(m => !_movimientosPosibles.Contains(m.Id))
                .Select(m => m.Nombre)
                .ToList();

            var resultado = _movimientosPosibles.Count > 0
                ? await PokemonsService.ReemplazarMovimientosPosiblesAsync(
                    pokemonId,
                    [.. _movimientosPosibles])
                : await PokemonsService.PatchMovimientosPosiblesAsync(
                    pokemonId,
                    agregar: [],
                    eliminar: _pokemonSeleccionado.MovimientosPosibles
                        .Select(m => m.Id)
                        .ToList());

            if (!resultado.Exito)
            {
                _errorPosibles = resultado.Error;
                Toasts.MostrarError(
                    resultado.Error ?? "No se pudieron guardar los movimientos posibles.");
                return;
            }

            await RecargarYResincronizarAsync();

            _mensajePosibles = "Cambios guardados.";
            Toasts.MostrarExito($"Movimientos posibles de {nombre} actualizados.");

            if (asignadosQueSePerderan.Count > 0)
            {
                Toasts.MostrarInformacion(
                    $"Se han quitado de los asignados: {string.Join(", ", asignadosQueSePerderan)}.");
            }
        }
        catch (HttpRequestException ex)
        {
            _errorPosibles = ex.Message;
            Toasts.MostrarError($"No se pudo conectar con la API: {ex.Message}");
        }
        finally
        {
            _guardandoPosibles = false;
        }
    }

    // ---------- Filtros ----------

    private IEnumerable<PokemonDTO> AplicarOrden(IEnumerable<PokemonDTO> consulta)
    {
        if (Ascendente)
        {
            return Orden switch
            {
                "salud" => consulta.OrderBy(p => p.SaludTotalBase),
                "ataque" => consulta.OrderBy(p => p.AtaqueBase),
                "defensa" => consulta.OrderBy(p => p.DefensaBase),
                "velocidad" => consulta.OrderBy(p => p.VelocidadBase),
                _ => consulta.OrderBy(p => p.Nombre)
            };
        }

        return Orden switch
        {
            "salud" => consulta.OrderByDescending(p => p.SaludTotalBase),
            "ataque" => consulta.OrderByDescending(p => p.AtaqueBase),
            "defensa" => consulta.OrderByDescending(p => p.DefensaBase),
            "velocidad" => consulta.OrderByDescending(p => p.VelocidadBase),
            _ => consulta.OrderByDescending(p => p.Nombre)
        };
    }

    private void LimpiarFiltros()
    {
        Busqueda = string.Empty;
        TipoPrincipalFiltro = null;
        TipoSecundarioFiltro = null;
        EstadoMovimientos = "todos";
        Orden = "nombre";
        Ascendente = true;
        _paginaActual = 1;

        CerrarFormulario();
        CerrarGestionMovimientos();
    }
}