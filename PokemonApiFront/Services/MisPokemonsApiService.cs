using System.Net;
using System.Net.Http.Json;

namespace PokemonApiFront.Services;

public class MisPokemonsApiService
{
    private readonly IHttpClientFactory _httpClientFactory;

    public MisPokemonsApiService(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    private HttpClient CreateClient()
        => _httpClientFactory.CreateClient("PokemonApi");

    public async Task<List<MiPokemonDTO>> GetMisPokemonsAsync()
    {
        var client = CreateClient();

        return await client.GetFromJsonAsync<List<MiPokemonDTO>>(
            "api/mispokemons", ApiJson.Options) ?? [];
    }

    public async Task<MiPokemonDTO?> GetMiPokemonAsync(int id)
    {
        var client = CreateClient();
        var response = await client.GetAsync($"api/mispokemons/{id}");

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<MiPokemonDTO>(
            ApiJson.Options);
    }

    public async Task<ApiResult<MiPokemonDTO>> CrearAsync(CreateMiPokemonDto dto)
    {
        var client = CreateClient();

        var response = await client.PostAsJsonAsync(
            "api/mispokemons", dto, ApiJson.Options);

        if (!response.IsSuccessStatusCode)
            return ApiResult<MiPokemonDTO>.Fallo(await LeerErrorAsync(response));

        var creado = await response.Content.ReadFromJsonAsync<MiPokemonDTO>(
            ApiJson.Options);

        return ApiResult<MiPokemonDTO>.Ok(creado!);
    }

    public async Task<ApiResult> ActualizarAsync(int id, UpdateMiPokemonDto dto)
    {
        var client = CreateClient();

        var response = await client.PutAsJsonAsync(
            $"api/mispokemons/{id}", dto, ApiJson.Options);

        return await ConvertirRespuestaAsync(response);
    }

    public async Task<ApiResult> EliminarAsync(int id)
    {
        var client = CreateClient();
        var response = await client.DeleteAsync($"api/mispokemons/{id}");

        return await ConvertirRespuestaAsync(response);
    }

    public async Task<List<MovimientoDTO>> GetMovimientosPosiblesAsync(int id)
    {
        var client = CreateClient();

        return await client.GetFromJsonAsync<List<MovimientoDTO>>(
            $"api/mispokemons/{id}/movimientos-posibles", ApiJson.Options) ?? [];
    }

    public async Task<List<MovimientoSlotDTO>> GetMovimientosAsync(int miPokemonId)
    {
        var client = CreateClient();

        return await client.GetFromJsonAsync<List<MovimientoSlotDTO>>(
            $"api/mispokemons/{miPokemonId}/movimientos", ApiJson.Options) ?? [];
    }

    public async Task<ApiResult> AsignarSlotAsync(
        int miPokemonId, int slot, int movimientoId)
    {
        var client = CreateClient();

        var dto = new UpdateMiPokemonMovimientoSlotDto
        {
            MovimientoId = movimientoId
        };

        var response = await client.PutAsJsonAsync(
            $"api/mispokemons/{miPokemonId}/movimientos/{slot}",
            dto, ApiJson.Options);

        return await ConvertirRespuestaAsync(response);
    }

    public async Task<ApiResult> EliminarSlotAsync(int miPokemonId, int slot)
    {
        var client = CreateClient();

        var response = await client.DeleteAsync(
            $"api/mispokemons/{miPokemonId}/movimientos/{slot}");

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