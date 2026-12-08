namespace PokemonApiFront.Services;

public enum TipoToast
{
    Exito,
    Error,
    Informacion
}

public class Toast
{
    public Guid Id { get; } = Guid.NewGuid();
    public required string Mensaje { get; init; }
    public required TipoToast Tipo { get; init; }
    public int DuracionSegundos { get; init; } = 5;
    public bool Cerrandose { get; set; }
    public bool Pausado { get; set; }
}

public class ToastService
{
    private readonly List<Toast> _toasts = [];
    private readonly Lock _bloqueo = new();

    public IReadOnlyList<Toast> Toasts
    {
        get
        {
            lock (_bloqueo)
            {
                return _toasts.ToList();
            }
        }
    }

    public event Action? OnCambio;

    public void MostrarExito(string mensaje, int duracionSegundos = 5)
    => Mostrar(mensaje, TipoToast.Exito, duracionSegundos);

    public void MostrarError(string mensaje, int duracionSegundos = 7)
        => Mostrar(mensaje, TipoToast.Error, duracionSegundos);

    public void MostrarInformacion(string mensaje, int duracionSegundos = 5)
        => Mostrar(mensaje, TipoToast.Informacion, duracionSegundos);

    public void Cerrar(Guid id)
    {
        Toast? toast;

        lock (_bloqueo)
        {
            toast = _toasts.FirstOrDefault(t => t.Id == id);

            if (toast is null)
                return;

            toast.Cerrandose = true;
        }

        OnCambio?.Invoke();

        _ = EliminarTrasAnimacionAsync(id);
    }

    private async Task EliminarTrasAnimacionAsync(Guid id)
    {
        await Task.Delay(250);

        lock (_bloqueo)
        {
            var toast = _toasts.FirstOrDefault(t => t.Id == id);

            if (toast is null)
                return;

            _toasts.Remove(toast);
        }

        OnCambio?.Invoke();
    }

    private void Mostrar(string mensaje, TipoToast tipo, int duracionSegundos)
    {
        if (string.IsNullOrWhiteSpace(mensaje))
            return;

        var toast = new Toast
        {
            Mensaje = mensaje,
            Tipo = tipo,
            DuracionSegundos = duracionSegundos
        };

        lock (_bloqueo)
        {
            _toasts.Add(toast);
        }

        OnCambio?.Invoke();

        _ = CerrarAutomaticamenteAsync(toast.Id, duracionSegundos);
    }

    public void Pausar(Guid id)
    {
        lock (_bloqueo)
        {
            var toast = _toasts.FirstOrDefault(t => t.Id == id);

            if (toast is null)
                return;

            toast.Pausado = true;
        }

        OnCambio?.Invoke();
    }

    public void Reanudar(Guid id)
    {
        lock (_bloqueo)
        {
            var toast = _toasts.FirstOrDefault(t => t.Id == id);

            if (toast is null)
                return;

            toast.Pausado = false;
        }

        OnCambio?.Invoke();
    }

    private async Task CerrarAutomaticamenteAsync(Guid id, int segundos)
    {
        var restante = TimeSpan.FromSeconds(segundos);
        var intervalo = TimeSpan.FromMilliseconds(100);

        while (restante > TimeSpan.Zero)
        {
            await Task.Delay(intervalo);

            bool pausado;

            lock (_bloqueo)
            {
                var toast = _toasts.FirstOrDefault(t => t.Id == id);

                if (toast is null)
                    return;

                pausado = toast.Pausado;
            }

            if (!pausado)
                restante -= intervalo;
        }

        Cerrar(id);
    }
}