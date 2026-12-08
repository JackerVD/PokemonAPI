using System.Net;
using System.Net.Http.Json;

namespace PokemonApiFront.Services;

public class MovimientosApiService
{
    private readonly IHttpClientFactory _httpClientFactory;

    public MovimientosApiService(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    private HttpClient CreateClient()
        => _httpClientFactory.CreateClient("PokemonApi");

    public async Task<List<MovimientoDTO>> GetMovimientosAsync()
    {
        var client = CreateClient();

        return await client.GetFromJsonAsync<List<MovimientoDTO>>(
            "api/movimientos",
            ApiJson.Options) ?? [];
    }

    public async Task<MovimientoDTO?> GetMovimientoAsync(int id)
    {
        var client = CreateClient();
        var response = await client.GetAsync($"api/movimientos/{id}");

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<MovimientoDTO>(
            ApiJson.Options);
    }

    public async Task<ApiResult<MovimientoDTO>> CrearAsync(CreateMovimientoDto dto)
    {
        var client = CreateClient();

        var response = await client.PostAsJsonAsync(
            "api/movimientos", dto, ApiJson.Options);

        if (!response.IsSuccessStatusCode)
        {
            var mensaje = await LeerErrorAsync(response);
            return ApiResult<MovimientoDTO>.Fallo(mensaje);
        }

        var creado = await response.Content.ReadFromJsonAsync<MovimientoDTO>(
            ApiJson.Options);

        return ApiResult<MovimientoDTO>.Ok(creado!);
    }

    public async Task<ApiResult> ActualizarAsync(int id, UpdateMovimientoDto dto)
    {
        var client = CreateClient();
        var response = await client.PutAsJsonAsync($"api/movimientos/{id}", dto, ApiJson.Options);
        return await ConvertirRespuestaAsync(response);
    }

    public async Task<ApiResult> EliminarAsync(int id)
    {
        var client = CreateClient();
        var response = await client.DeleteAsync($"api/movimientos/{id}");
        return await ConvertirRespuestaAsync(response);
    }

    public async Task<List<PokemonDTO>> GetPokemonsPorMovimientoAsync(int id)
    {
        var client = CreateClient();
        return await client.GetFromJsonAsync<List<PokemonDTO>>(
            $"api/movimientos/{id}/pokemons", ApiJson.Options) ?? [];
    }

    public async Task<ApiResult> ActualizarPokemonsPorMovimientoAsync(int movimientoId, List<int> pokemonIds)
    {
        var client = CreateClient();
        var dto = new UpdateReemplazarRelacionDto { Ids = pokemonIds };
        var response = await client.PutAsJsonAsync($"api/movimientos/{movimientoId}/pokemons", dto, ApiJson.Options);
        return await ConvertirRespuestaAsync(response);
    }

    public async Task<ApiResult> ModificarPokemonsPorMovimientoAsync(int movimientoId, List<int> agregar, List<int> eliminar)
    {
        var client = CreateClient();
        var dto = new UpdateRelacionDto { Agregar = agregar, Eliminar = eliminar };
        var response = await client.PatchAsJsonAsync($"api/movimientos/{movimientoId}/pokemons", dto, ApiJson.Options);
        return await ConvertirRespuestaAsync(response);
    }

    public async Task<List<PokemonDTO>> GetPokemonsPorMovimientoPosibleAsync(int id)
    {
        var client = CreateClient();
        return await client.GetFromJsonAsync<List<PokemonDTO>>(
            $"api/movimientos/{id}/pokemons-posibles", ApiJson.Options) ?? [];
    }

    public async Task<ApiResult> ActualizarPokemonsPorMovimientoPosibleAsync(int movimientoId, List<int> pokemonIds)
    {
        var client = CreateClient();
        var dto = new UpdateReemplazarRelacionDto { Ids = pokemonIds };
        var response = await client.PutAsJsonAsync($"api/movimientos/{movimientoId}/pokemons-posibles", dto, ApiJson.Options);
        return await ConvertirRespuestaAsync(response);
    }

    public async Task<ApiResult> ModificarPokemonsPorMovimientoPosibleAsync(int movimientoId, List<int> agregar, List<int> eliminar)
    {
        var client = CreateClient();
        var dto = new UpdateRelacionDto { Agregar = agregar, Eliminar = eliminar };
        var response = await client.PatchAsJsonAsync($"api/movimientos/{movimientoId}/pokemons-posibles", dto, ApiJson.Options);
        return await ConvertirRespuestaAsync(response);
    }

    private static async Task<ApiResult> ConvertirRespuestaAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
            return ApiResult.Ok();

        return ApiResult.Fallo(await LeerErrorAsync(response));
    }

    private static async Task<string> LeerErrorAsync(HttpResponseMessage response)
    {
        var contenido = await response.Content.ReadAsStringAsync();

        if (!string.IsNullOrWhiteSpace(contenido))
            return contenido;

        return $"Error {(int)response.StatusCode} al llamar a la API.";
    }
}