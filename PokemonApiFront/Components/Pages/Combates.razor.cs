using Microsoft.AspNetCore.Components;

namespace PokemonApiFront.Components.Pages;

public partial class Combates
{
    [Inject]
    private CombatesApiService CombatesService { get; set; } = default!;

    [Inject]
    private MisPokemonsApiService MisPokemonsService { get; set; } = default!;

    private List<MiPokemonDTO> _misPokemons = [];
    private readonly HashSet<int> _seleccionados = [];

    private EstadoCombateDto? _estado;
    private bool _cargando;
    private List<string> _historial = [];

    private Guid? _combateId;
    private int _cantidadEnemigos = 2;

    private bool _procesando;
    private string? _error;
    private string? _mensaje;

    protected override async Task OnInitializedAsync()
    {
        await CargarMisPokemonsAsync();
    }

    private async Task CargarMisPokemonsAsync()
    {
        _cargando = true;
        _error = null;

        try
        {
            _misPokemons = await MisPokemonsService.GetMisPokemonsAsync();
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

    private void CambiarSeleccion(int miPokemonId, ChangeEventArgs args)
    {
        var seleccionado = args.Value is bool valor && valor;

        if (seleccionado)
        {
            _seleccionados.Add(miPokemonId);
        }
        else
        {
            _seleccionados.Remove(miPokemonId);
        }
    }

    private async Task CrearCombateAsync()
    {
        _error = null;
        _mensaje = null;

        if (_seleccionados.Count == 0)
        {
            _error = "Selecciona al menos un Pokemon.";
            return;
        }

        if (_cantidadEnemigos < 1 || _cantidadEnemigos > 6)
        {
            _error = "La cantidad de enemigos debe estar entre 1 y 6.";
            return;
        }

        _procesando = true;

        try
        {
            var dto = new CreateCombateDto
            {
                MiPokemonIds = [.. _seleccionados],
                CantidadEnemigos = _cantidadEnemigos
            };

            var resultado = await CombatesService.CrearAsync(dto);

            if (!resultado.Exito)
            {
                _error = resultado.Error;
                return;
            }

            _estado = resultado.Datos;
            _combateId = _estado?.CombateId;
            _historial = [];
            _mensaje = "Combate creado correctamente.";
        }
        catch (HttpRequestException ex)
        {
            _error = $"No se pudo conectar con la API: {ex.Message}";
        }
        finally
        {
            _procesando = false;
        }
    }

    private async Task EjecutarTurnoAsync()
    {
        if (_combateId is null)
            return;

        _error = null;
        _mensaje = null;
        _procesando = true;

        try
        {
            var resultado = await CombatesService.EjecutarTurnoAsync(_combateId.Value);

            if (!resultado.Exito)
            {
                _error = resultado.Error;
                return;
            }

            _estado = resultado.Datos;
            await CargarHistorialAsync();
        }
        finally
        {
            _procesando = false;
        }
    }

    private async Task SimularAsync()
    {
        if (_combateId is null)
            return;

        _error = null;
        _mensaje = null;
        _procesando = true;

        try
        {
            var resultado = await CombatesService.SimularAsync(_combateId.Value);

            if (!resultado.Exito)
            {
                _error = resultado.Error;
                return;
            }

            _estado = resultado.Datos;
            _mensaje = "Simulación completada.";
            await CargarHistorialAsync();
        }
        finally
        {
            _procesando = false;
        }
    }

    private async Task CargarHistorialAsync()
    {
        if (_combateId is null)
            return;

        var resultado = await CombatesService.ObtenerHistorialAsync(_combateId.Value);

        if (!resultado.Exito)
        {
            _error = resultado.Error;
            return;
        }

        _historial = resultado.Datos ?? [];
    }

    private async Task EliminarCombateAsync()
    {
        if (_combateId is null)
            return;

        _error = null;
        _procesando = true;

        try
        {
            var resultado = await CombatesService.EliminarAsync(_combateId.Value);

            if (!resultado.Exito)
            {
                _error = resultado.Error;
                return;
            }

            _estado = null;
            _combateId = null;
            _historial = [];
            _mensaje = "Combate finalizado y eliminado.";
        }
        finally
        {
            _procesando = false;
        }
    }
}