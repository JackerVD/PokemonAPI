using System.Net;
using System.Net.Http.Json;

namespace PokemonApiFront.Services;

public class PokemonsApiService
{
    private readonly IHttpClientFactory _httpClientFactory;

    public PokemonsApiService(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    private HttpClient CreateClient()
        => _httpClientFactory.CreateClient("PokemonApi");

    public async Task<List<PokemonDTO>> GetPokemonsAsync(
        bool incluirMovimientos = true,
        bool incluirMovimientosPosibles = true)
    {
        var client = CreateClient();

        var url = "api/pokemons" +
            $"?includeMovimientos={incluirMovimientos.ToString().ToLowerInvariant()}" +
            $"&includeMovimientosPosibles={incluirMovimientosPosibles.ToString().ToLowerInvariant()}";

        return await client.GetFromJsonAsync<List<PokemonDTO>>(
            url, ApiJson.Options) ?? [];
    }

    public async Task<PokemonDTO?> GetPokemonAsync(int id)
    {
        var client = CreateClient();

        var response = await client.GetAsync(
            $"api/pokemons/{id}?includeMovimientos=true&includeMovimientosPosibles=true");

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<PokemonDTO>(ApiJson.Options);
    }

    public async Task<ApiResult<PokemonDTO>> CrearAsync(CreatePokemonDto dto)
    {
        var client = CreateClient();

        var response = await client.PostAsJsonAsync(
            "api/pokemons", dto, ApiJson.Options);

        if (!response.IsSuccessStatusCode)
            return ApiResult<PokemonDTO>.Fallo(await LeerErrorAsync(response));

        var creado = await response.Content.ReadFromJsonAsync<PokemonDTO>(
            ApiJson.Options);

        return ApiResult<PokemonDTO>.Ok(creado!);
    }

    public async Task<ApiResult> ActualizarAsync(int id, UpdatePokemonDto dto)
    {
        var client = CreateClient();

        var response = await client.PutAsJsonAsync(
            $"api/pokemons/{id}", dto, ApiJson.Options);

        return await ConvertirRespuestaAsync(response);
    }

    public async Task<ApiResult> EliminarAsync(int id)
    {
        var client = CreateClient();
        var response = await client.DeleteAsync($"api/pokemons/{id}");

        return await ConvertirRespuestaAsync(response);
    }

    public async Task<List<MovimientoDTO>> GetMovimientosAsync(int id)
    {
        var client = CreateClient();

        return await client.GetFromJsonAsync<List<MovimientoDTO>>(
            $"api/pokemons/{id}/movimientos", ApiJson.Options) ?? [];
    }

    public async Task<List<MovimientoDTO>> GetMovimientosPosiblesAsync(int id)
    {
        var client = CreateClient();

        return await client.GetFromJsonAsync<List<MovimientoDTO>>(
            $"api/pokemons/{id}/movimientos-posibles", ApiJson.Options) ?? [];
    }

    public async Task<ApiResult> ReemplazarMovimientosAsync(
        int id, List<int> movimientoIds)
    {
        var client = CreateClient();

        var dto = new UpdateReemplazarRelacionDto
        {
            Ids = movimientoIds
        };

        var response = await client.PutAsJsonAsync(
            $"api/pokemons/{id}/movimientos", dto, ApiJson.Options);

        return await ConvertirRespuestaAsync(response);
    }

    public async Task<ApiResult> ReemplazarMovimientosPosiblesAsync(
        int id, List<int> movimientoIds)
    {
        var client = CreateClient();

        var dto = new UpdateReemplazarRelacionDto
        {
            Ids = movimientoIds
        };

        var response = await client.PutAsJsonAsync(
            $"api/pokemons/{id}/movimientos-posibles", dto, ApiJson.Options);

        return await ConvertirRespuestaAsync(response);
    }

    public async Task<ApiResult> PatchMovimientosAsync(
        int id, List<int> agregar, List<int> eliminar)
    {
        var client = CreateClient();

        var dto = new UpdateRelacionDto
        {
            Agregar = agregar,
            Eliminar = eliminar
        };

        var response = await client.PatchAsJsonAsync(
            $"api/pokemons/{id}/movimientos", dto, ApiJson.Options);

        return await ConvertirRespuestaAsync(response);
    }

    public async Task<ApiResult> PatchMovimientosPosiblesAsync(
        int id, List<int> agregar, List<int> eliminar)
    {
        var client = CreateClient();

        var dto = new UpdateRelacionDto
        {
            Agregar = agregar,
            Eliminar = eliminar
        };

        var response = await client.PatchAsJsonAsync(
            $"api/pokemons/{id}/movimientos-posibles", dto, ApiJson.Options);

        return await ConvertirRespuestaAsync(response);
    }

    private static async Task<ApiResult> ConvertirRespuestaAsync(
        HttpResponseMessage response)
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