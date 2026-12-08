using System.ComponentModel.DataAnnotations;

namespace PokemonAPI.Contracts.DTOs.Update
{
    public class UpdateMiPokemonMovimientoSlotDto
    {
        [Required]
        public int MovimientoId { get; set; }
    }
}