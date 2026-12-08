using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;

namespace PokemonApiFront.Components.Pages;

public partial class MisPokemons
{
    [Inject]
    private MisPokemonsApiService MisPokemonsService { get; set; } = default!;

    [Inject]
    private PokemonsApiService PokemonsService { get; set; } = default!;

    private List<MiPokemonDTO> _misPokemons = [];
    private List<PokemonDTO> _pokemonsBase = [];

    private readonly Dictionary<int, List<MovimientoDTO>> _movimientosPosibles = [];

    private MiPokemonFormulario _formulario = new();
    private int? _editandoId;

    private bool _mostrarFormulario;
    private bool _cargando;
    private bool _guardando;
    private string? _error;
    private string? _mensaje;

    protected override async Task OnInitializedAsync()
    {
        await CargarDatosAsync();
    }

    private async Task CargarDatosAsync()
    {
        _cargando = true;
        _error = null;

        try
        {
            _pokemonsBase = await PokemonsService.GetPokemonsAsync(false, false);
            _misPokemons = await MisPokemonsService.GetMisPokemonsAsync();

            _movimientosPosibles.Clear();

            foreach (var miPokemon in _misPokemons)
            {
                var posibles = await MisPokemonsService
                    .GetMovimientosPosiblesAsync(miPokemon.MiPokemonId);

                _movimientosPosibles[miPokemon.MiPokemonId] = posibles;
            }
        }
        catch (HttpRequestException ex)
        {
            _error = $"No se pudo conectar con la API: {ex.Message}";
        }
        finally
        {
            _cargando = false;
        }
    }

    private List<MovimientoDTO> ObtenerPosibles(int miPokemonId)
    {
        return _movimientosPosibles.TryGetValue(miPokemonId, out var lista)
            ? lista
            : [];
    }

    private void AbrirFormularioCreacion()
    {
        _editandoId = null;
        _formulario = new MiPokemonFormulario();
        _mostrarFormulario = true;
        _error = null;
        _mensaje = null;
    }

    private void AbrirFormularioEdicion(MiPokemonDTO miPokemon)
    {
        _editandoId = miPokemon.MiPokemonId;

        _formulario = new MiPokemonFormulario
        {
            PokemonId = miPokemon.PokemonBaseId,
            NombrePersonalizado = miPokemon.NombrePersonalizado,
            Nivel = miPokemon.Nivel,
            SaludActual = miPokemon.SaludActual
        };

        _mostrarFormulario = true;
        _error = null;
        _mensaje = null;
    }

    private void CerrarFormulario()
    {
        _mostrarFormulario = false;
        _editandoId = null;
    }

    private async Task GuardarAsync()
    {
        _guardando = true;
        _error = null;
        _mensaje = null;

        try
        {
            if (_editandoId is null)
            {
                if (_formulario.PokemonId <= 0)
                {
                    _error = "Debes seleccionar un Pokemon base.";
                    return;
                }

                var dto = new CreateMiPokemonDto
                {
                    PokemonId = _formulario.PokemonId,
                    NombrePersonalizado = _formulario.NombrePersonalizado,
                    Nivel = _formulario.Nivel,
                    SaludActual = _formulario.SaludActual
                };

                var resultado = await MisPokemonsService.CrearAsync(dto);

                if (!resultado.Exito)
                {
                    _error = resultado.Error;
                    return;
                }

                _mensaje = "Pokemon añadido a tu equipo.";
            }
            else
            {
                var dto = new UpdateMiPokemonDto
                {
                    NombrePersonalizado = _formulario.NombrePersonalizado,
                    Nivel = _formulario.Nivel,
                    SaludActual = _formulario.SaludActual
                };

                var resultado = await MisPokemonsService.ActualizarAsync(
                    _editandoId.Value, dto);

                if (!resultado.Exito)
                {
                    _error = resultado.Error;
                    return;
                }

                _mensaje = "Pokemon actualizado.";
            }

            CerrarFormulario();
            await CargarDatosAsync();
        }
        catch (HttpRequestException ex)
        {
            _error = $"No se pudo conectar con la API: {ex.Message}";
        }
        finally
        {
            _guardando = false;
        }
    }

    private async Task EliminarAsync(MiPokemonDTO miPokemon)
    {
        _error = null;
        _mensaje = null;

        var resultado = await MisPokemonsService.EliminarAsync(miPokemon.MiPokemonId);

        if (!resultado.Exito)
        {
            _error = resultado.Error;
            return;
        }

        _mensaje = "Pokemon eliminado del equipo.";
        await CargarDatosAsync();
    }

    private async Task CambiarSlotAsync(
        MiPokemonDTO miPokemon, int slot, ChangeEventArgs args)
    {
        _error = null;
        _mensaje = null;

        if (!int.TryParse(args.Value?.ToString(), out var movimientoId))
            return;

        ApiResult resultado;

        if (movimientoId == 0)
        {
            resultado = await MisPokemonsService.EliminarSlotAsync(
                miPokemon.MiPokemonId, slot);
        }
        else
        {
            resultado = await MisPokemonsService.AsignarSlotAsync(
                miPokemon.MiPokemonId, slot, movimientoId);
        }

        if (!resultado.Exito)
        {
            _error = resultado.Error;
        }

        await CargarDatosAsync();
    }

    private class MiPokemonFormulario
    {
        public int PokemonId { get; set; }

        [StringLength(80)]
        public string? NombrePersonalizado { get; set; }

        [Range(1, 100)]
        public int Nivel { get; set; } = 50;

        [Range(0, 9999)]
        public int? SaludActual { get; set; }
    }
}