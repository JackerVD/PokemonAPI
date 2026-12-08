using System.ComponentModel.DataAnnotations;

namespace PokemonApiFront.Models;

public class PokemonFormularioModel
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(80)]
    public string Nombre { get; set; } = string.Empty;

    [Range(1, 999)] public int SaludTotalBase { get; set; } = 100;
    [Range(1, 999)] public int AtaqueBase { get; set; } = 100;
    [Range(1, 999)] public int DefensaBase { get; set; } = 100;
    [Range(1, 999)] public int AtaqueEspecialBase { get; set; } = 100;
    [Range(1, 999)] public int DefensaEspecialBase { get; set; } = 100;
    [Range(1, 999)] public int VelocidadBase { get; set; } = 100;

    public Tipo TipoPrincipal { get; set; } = Tipo.Normal;
    public Tipo? TipoSecundario { get; set; }
}