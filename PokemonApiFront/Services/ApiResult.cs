namespace PokemonApiFront.Services;

public class ApiResult
{
    public bool Exito { get; init; }
    public string? Error { get; init; }

    public static ApiResult Ok() => new() { Exito = true };

    public static ApiResult Fallo(string error) =>
        new() { Exito = false, Error = error };
}

public class ApiResult<T> : ApiResult
{
    public T? Datos { get; init; }

    public static ApiResult<T> Ok(T datos) =>
        new() { Exito = true, Datos = datos };

    public static new ApiResult<T> Fallo(string error) =>
        new() { Exito = false, Error = error };
}