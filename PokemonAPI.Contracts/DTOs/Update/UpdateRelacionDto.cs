namespace PokemonAPI.Contracts.DTOs.Update
{
    /// <summary>
    /// Actualiza parcialmente una relación N:N añadiendo y/o quitando identificadores.
    /// </summary>
    public class UpdateRelacionDto
    {
        public List<int> Agregar { get; set; } = [];
        public List<int> Eliminar { get; set; } = [];
    }
}
