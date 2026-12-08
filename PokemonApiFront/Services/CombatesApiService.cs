using System.Net;
using System.Net.Http.Json;

namespace PokemonApiFront.Services;

public class CombatesApiService
{
    private readonly IHttpClientFactory _httpClientFactory;

    public CombatesApiService(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    private HttpClient CreateClient()
        => _httpClientFactory.CreateClient("PokemonApi");

    public async Task<ApiResult<EstadoCombateDto>> CrearAsync(CreateCombateDto dto)
    {
        var client = CreateClient();

        var response = await client.PostAsJsonAsync(
            "api/combates", dto, ApiJson.Options);

        if (!response.IsSuccessStatusCode)
            return ApiResult<EstadoCombateDto>.Fallo(await LeerErrorAsync(response));

        var estado = await response.Content.ReadFromJsonAsync<EstadoCombateDto>(
            ApiJson.Options);

        return ApiResult<EstadoCombateDto>.Ok(estado!);
    }

    public async Task<ApiResult<EstadoCombateDto>> ObtenerAsync(Guid combateId)
    {
        var client = CreateClient();
        var response = await client.GetAsync($"api/combates/{combateId}");

        if (response.StatusCode == HttpStatusCode.NotFound)
            return ApiResult<EstadoCombateDto>.Fallo("El combate no existe.");

        if (!response.IsSuccessStatusCode)
            return ApiResult<EstadoCombateDto>.Fallo(await LeerErrorAsync(response));

        var estado = await response.Content.ReadFromJsonAsync<EstadoCombateDto>(
            ApiJson.Options);

        return ApiResult<EstadoCombateDto>.Ok(estado!);
    }

    public async Task<ApiResult<EstadoCombateDto>> EjecutarTurnoAsync(Guid combateId)
    {
        var client = CreateClient();

        var response = await client.PostAsync(
            $"api/combates/{combateId}/turno", null);

        if (!response.IsSuccessStatusCode)
            return ApiResult<EstadoCombateDto>.Fallo(await LeerErrorAsync(response));

        var estado = await response.Content.ReadFromJsonAsync<EstadoCombateDto>(
            ApiJson.Options);

        return ApiResult<EstadoCombateDto>.Ok(estado!);
    }

    public async Task<ApiResult<EstadoCombateDto>> SimularAsync(
        Guid combateId, int maxTurnos = 100)
    {
        var client = CreateClient();

        var response = await client.PostAsync(
            $"api/combates/{combateId}/simular?maxTurnos={maxTurnos}", null);

        if (!response.IsSuccessStatusCode)
            return ApiResult<EstadoCombateDto>.Fallo(await LeerErrorAsync(response));

        var estado = await response.Content.ReadFromJsonAsync<EstadoCombateDto>(
            ApiJson.Options);

        return ApiResult<EstadoCombateDto>.Ok(estado!);
    }

    public async Task<ApiResult<List<string>>> ObtenerHistorialAsync(Guid combateId)
    {
        var client = CreateClient();
        var response = await client.GetAsync($"api/combates/{combateId}/historial");

        if (!response.IsSuccessStatusCode)
            return ApiResult<List<string>>.Fallo(await LeerErrorAsync(response));

        var historial = await response.Content.ReadFromJsonAsync<List<string>>(
            ApiJson.Options);

        return ApiResult<List<string>>.Ok(historial ?? []);
    }

    public async Task<ApiResult> EliminarAsync(Guid combateId)
    {
        var client = CreateClient();
        var response = await client.DeleteAsync($"api/combates/{combateId}");

        if (!response.IsSuccessStatusCode)
            return ApiResult.Fallo(await LeerErrorAsync(response));

        return ApiResult.Ok();
    }

    private static async Task<string> LeerErrorAsync(HttpResponseMessage response)
    {
        var contenido = await response.Content.ReadAsStringAsync();

        if (!string.IsNullOrWhiteSpace(contenido))
            return contenido;

        return $"Error {(int)response.StatusCode} al llamar a la API.";
    }
}