using System.ComponentModel.DataAnnotations;

namespace PokemonAPI.Contracts.DTOs.Update
{
    /// <summary>
    /// Reemplaza por completo una relación N:N mediante una lista de identificadores.
    /// </summary>
    public class UpdateReemplazarRelacionDto
    {
        [Required]
        public List<int> Ids { get; set; } = [];
    }
}
