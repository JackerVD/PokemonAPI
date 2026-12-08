using System.ComponentModel.DataAnnotations;

namespace PokemonApiFront.Models;

public class MovimientoFormularioModel
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(80)]
    public string Nombre { get; set; } = string.Empty;

    public Tipo Tipo { get; set; } = Tipo.Normal;

    public CategoriaMovimiento Categoria { get; set; } = CategoriaMovimiento.Fisico;

    [Range(0, 999)]
    public int Poder { get; set; }
}