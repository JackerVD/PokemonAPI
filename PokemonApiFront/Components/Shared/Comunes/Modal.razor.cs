using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using PokemonApiFront.Models;

namespace PokemonApiFront.Components.Shared.Comunes;

public partial class Modal : IDisposable
{
    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    // ---------- Proteccion de navegacion ----------

    [Parameter]
    public bool ProtegerNavegacion { get; set; }

    [Parameter]
    public bool HayCambios { get; set; }

    [Parameter]
    public string Titulo { get; set; } = "Confirmar acción";

    [Parameter]
    public string Mensaje { get; set; } =
        "¿Seguro que quieres continuar?";

    [Parameter]
    public string TextoConfirmar { get; set; } = "Confirmar";

    [Parameter]
    public string TextoCancelar { get; set; } = "Cancelar";

    [Parameter]
    public TipoModal Tipo { get; set; } = TipoModal.Advertencia;

    // ---------- Estado interno ----------

    private bool _mostrar;
    private bool _iniciadoPorCodigo;

    private string _titulo = string.Empty;
    private string _mensaje = string.Empty;
    private string _textoConfirmar = "Confirmar";
    private string _textoCancelar = "Cancelar";
    private TipoModal _tipo = TipoModal.Advertencia;

    private TaskCompletionSource<bool>? _respuesta;
    private IDisposable? _registroNavegacion;

    // ---------- Valores efectivos ----------

    private TipoModal TipoEfectivo =>
        _iniciadoPorCodigo ? _tipo : Tipo;

    private string TituloEfectivo =>
        _iniciadoPorCodigo ? _titulo : Titulo;

    private string MensajeEfectivo =>
        _iniciadoPorCodigo ? _mensaje : Mensaje;

    private string TextoConfirmarEfectivo =>
        _iniciadoPorCodigo ? _textoConfirmar : TextoConfirmar;

    private string TextoCancelarEfectivo =>
        _iniciadoPorCodigo ? _textoCancelar : TextoCancelar;

    // ---------- Ciclo de vida ----------

    protected override void OnInitialized()
    {
        if (!ProtegerNavegacion)
            return;

        _registroNavegacion =
            Navigation.RegisterLocationChangingHandler(InterceptarNavegacion);
    }

    private async ValueTask InterceptarNavegacion(LocationChangingContext contexto)
    {
        if (!HayCambios || _mostrar)
            return;

        var confirmado = await MostrarAsync(
            Titulo,
            Mensaje,
            TextoConfirmar,
            TextoCancelar,
            Tipo,
            origenCodigo: false);

        if (!confirmado)
            contexto.PreventNavigation();
    }

    // ---------- API pública ----------

    public Task<bool> MostrarAsync(
        string titulo,
        string mensaje,
        string textoConfirmar = "Confirmar",
        string textoCancelar = "Cancelar",
        TipoModal tipo = TipoModal.Advertencia)
    {
        return MostrarAsync(titulo, mensaje, textoConfirmar, textoCancelar, tipo, origenCodigo: true);
    }

    // ---------- Lógica interna ----------

    private Task<bool> MostrarAsync(
        string titulo,
        string mensaje,
        string textoConfirmar,
        string textoCancelar,
        TipoModal tipo,
        bool origenCodigo)
    {
        _titulo = titulo;
        _mensaje = mensaje;
        _textoConfirmar = textoConfirmar;
        _textoCancelar = textoCancelar;
        _tipo = tipo;
        _iniciadoPorCodigo = origenCodigo;
        _mostrar = true;

        _respuesta = new TaskCompletionSource<bool>();

        StateHasChanged();

        return _respuesta.Task;
    }

    private void Confirmar()
    {
        _mostrar = false;
        _respuesta?.TrySetResult(true);
    }

    private void Cancelar()
    {
        _mostrar = false;
        _respuesta?.TrySetResult(false);
    }

    // ---------- Clases CSS ----------

    private string ObtenerClaseTipo() => TipoEfectivo switch
    {
        TipoModal.Peligro => "modal-peligro",
        TipoModal.Informacion => "modal-info",
        _ => "modal-advertencia"
    };

    private string ObtenerClaseIcono() => TipoEfectivo switch
    {
        TipoModal.Peligro => "modal-icono-peligro",
        TipoModal.Informacion => "modal-icono-info",
        _ => "modal-icono-advertencia"
    };

    private string ObtenerClaseBoton() => TipoEfectivo switch
    {
        TipoModal.Peligro => "btn-danger",
        TipoModal.Informacion => "btn-primary",
        _ => "btn-warning"
    };

    // ---------- Limpieza ----------

    public void Dispose()
    {
        _registroNavegacion?.Dispose();

        // Evita que quede una navegación colgada si el componente se destruye
        _respuesta?.TrySetResult(true);
    }
}