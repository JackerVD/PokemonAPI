using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PokemonAPI.Data;
using PokemonAPI.Contracts.DTOs;
using PokemonAPI.Contracts.DTOs.Create;
using PokemonAPI.Contracts.DTOs.Update;
using PokemonAPI.Contracts.Enums;
using PokemonAPI.Models;

namespace PokemonAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MovimientosController : ControllerBase
    {
        private readonly PokemonDbContext _context;

        public MovimientosController(PokemonDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Obtiene el listado de movimientos.
        /// </summary>
        /// <returns>200 con la colección de movimientos ordenada por nombre.</returns>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<MovimientoDTO>>> GetMovimientos()
        {
            var dto = await _context.Movimientos
                .AsNoTracking()
                .OrderBy(m => m.Nombre)
                .Select(m => new MovimientoDTO
                {
                    Id = m.MovimientoId,
                    Nombre = m.Nombre,
                    Tipo = m.Tipo,
                    Poder = m.Poder,
                    Categoria = m.Categoria,
                    CantidadPokemonsQueLoTienen = m.PokemonsQueLoTienen.Count,
                    CantidadPokemonsQuePuedenAprenderlo = m.PokemonsQuePuedenAprenderlo.Count
                })
                .ToListAsync();

            return Ok(dto);
        }

        /// <summary>
        /// Obtiene un movimiento por su identificador.
        /// </summary>
        /// <param name="id">Identificador del movimiento.</param>
        /// <returns>200 con el movimiento si existe; 404 si no se encuentra.</returns>
        [HttpGet("{id:int}")]
        public async Task<ActionResult<MovimientoDTO>> GetMovimiento(int id)
        {
            var dto = await _context.Movimientos
                .AsNoTracking()
                .Where(m => m.MovimientoId == id)
                .Select(m => new MovimientoDTO
                {
                    Id = m.MovimientoId,
                    Nombre = m.Nombre,
                    Tipo = m.Tipo,
                    Poder = m.Poder,
                    Categoria = m.Categoria,
                    CantidadPokemonsQueLoTienen = m.PokemonsQueLoTienen.Count,
                    CantidadPokemonsQuePuedenAprenderlo = m.PokemonsQuePuedenAprenderlo.Count
                })
                .FirstOrDefaultAsync();

            if (dto is null)
                return NotFound();

            return Ok(dto);
        }

        /// <summary>
        /// Crea un nuevo movimiento.
        /// </summary>
        /// <param name="dto">Datos del movimiento a crear.</param>
        /// <returns>
        /// 201 con el recurso creado; 400 si la petición es inválida; 409 si el nombre ya existe o hay conflicto de datos.
        /// </returns>
        [HttpPost]
        public async Task<ActionResult<MovimientoDTO>> CreateMovimiento([FromBody] CreateMovimientoDto dto)
        {
            var nombre = dto.Nombre.Trim();
            if (string.IsNullOrWhiteSpace(nombre))
                return BadRequest("El nombre del movimiento es obligatorio.");

            var errorCategoria = ValidarPoderSegunCategoria(dto.Categoria, dto.Poder);
            if (errorCategoria is not null)
                return BadRequest(errorCategoria);

            var existeNombre = await _context.Movimientos.AnyAsync(m => m.Nombre == nombre);
            if (existeNombre)
                return Conflict("Ya existe un movimiento con ese nombre.");

            var movimiento = new Movimiento
            {
                Nombre = nombre,
                Tipo = dto.Tipo,
                Poder = dto.Poder,
                Categoria = dto.Categoria
            };

            _context.Movimientos.Add(movimiento);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict("Ya existe un movimiento con ese nombre o hay una restriccion de datos.");
            }

            var response = new MovimientoDTO
            {
                Id = movimiento.MovimientoId,
                Nombre = movimiento.Nombre,
                Tipo = movimiento.Tipo,
                Poder = movimiento.Poder,
                Categoria = movimiento.Categoria
            };

            return CreatedAtAction(nameof(GetMovimiento), new { id = movimiento.MovimientoId }, response);
        }

        /// <summary>
        /// Actualiza un movimiento existente.
        /// </summary>
        /// <param name="id">Identificador del movimiento.</param>
        /// <param name="dto">Datos actualizados del movimiento.</param>
        /// <returns>
        /// 204 si se actualiza correctamente; 404 si no existe; 400 si los datos son inválidos; 409 si hay conflicto de nombre.
        /// </returns>
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateMovimiento(int id, [FromBody] UpdateMovimientoDto dto)
        {
            var movimiento = await _context.Movimientos.FindAsync(id);
            if (movimiento is null)
                return NotFound();

            var errorCategoria = ValidarPoderSegunCategoria(dto.Categoria, dto.Poder);
            if (errorCategoria is not null)
                return BadRequest(errorCategoria);

            var nombre = dto.Nombre.Trim();
            if (string.IsNullOrWhiteSpace(nombre))
                return BadRequest("El nombre del movimiento es obligatorio.");

            // Excluye el propio movimiento para evitar falso conflicto
            var existeNombre = await _context.Movimientos
                .AnyAsync(m => m.Nombre == nombre && m.MovimientoId != id);

            if (existeNombre)
                return Conflict("Ya existe un movimiento con ese nombre.");

            movimiento.Nombre = nombre;
            movimiento.Tipo = dto.Tipo;
            movimiento.Poder = dto.Poder;
            movimiento.Categoria = dto.Categoria;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict("Ya existe un movimiento con ese nombre o hay una restriccion de datos.");
            }

            return NoContent();
        }

        /// <summary>
        /// Elimina un movimiento.
        /// </summary>
        /// <param name="id">Identificador del movimiento.</param>
        /// <returns>204 si se elimina; 404 si no existe; 409 si tiene referencias relacionadas.</returns>
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteMovimiento(int id)
        {
            var movimiento = await _context.Movimientos.FindAsync(id);
            if (movimiento is null)
                return NotFound();

            _context.Movimientos.Remove(movimiento);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict("No se puede eliminar el movimiento porque tiene datos relacionados.");
            }

            return NoContent();
        }

        /// <summary>
        /// Obtiene los pokemons que tienen este movimiento en su lista de movimientos reales.
        /// </summary>
        /// <param name="id">Identificador del movimiento.</param>
        /// <returns>200 con la lista de pokemons; 404 si el movimiento no existe.</returns>
        [HttpGet("{id:int}/pokemons")]
        public async Task<ActionResult<IEnumerable<PokemonDTO>>> GetPokemonsPorMovimiento(int id)
        {
            var exists = await _context.Movimientos.AnyAsync(m => m.MovimientoId == id);
            if (!exists)
                return NotFound();

            var pokemons = await _context.Pokemons
                .AsNoTracking()
                .Include(p => p.Tipos)
                .Where(p => p.Movimientos.Any(pm => pm.MovimientoId == id))
                .OrderBy(p => p.Nombre)
                .ToListAsync();

            return Ok(pokemons.Select(MapearPokemonSinMovimientos).ToList());
        }

        /// <summary>
        /// Reemplaza la lista completa de Pokemons que tienen este movimiento.
        /// </summary>
        /// <param name="id">Identificador del movimiento.</param>
        /// <param name="dto">Lista completa de identificadores de Pokemon.</param>
        /// <returns>204 si se actualiza; 404 si el movimiento no existe; 400 si los datos son inválidos; 409 si hay conflicto de datos.</returns>
        [HttpPut("{id:int}/pokemons")]
        public async Task<IActionResult> UpdatePokemonsPorMovimiento(int id, [FromBody] UpdateReemplazarRelacionDto dto)
        {
            var movimiento = await _context.Movimientos.FindAsync(id);
            if (movimiento is null)
                return NotFound();

            var idsUnicos = dto.Ids.Distinct().ToList();
            if (idsUnicos.Count != dto.Ids.Count)
                return BadRequest("No se pueden repetir Pokemons.");

            var pokemons = await _context.Pokemons
                .Include(p => p.Movimientos)
                .Include(p => p.MovimientosPosibles)
                .Where(p => idsUnicos.Contains(p.PokemonId))
                .ToListAsync();

            if (pokemons.Count != idsUnicos.Count)
                return BadRequest("Uno o mas Pokemons no existen.");

            foreach (var pokemon in pokemons)
            {
                var esAprendible = pokemon.MovimientosPosibles
                    .Any(pm => pm.MovimientoId == id);

                if (!esAprendible)
                    return BadRequest($"El movimiento no es aprendible por {pokemon.Nombre}.");

                var yaLoTiene = pokemon.Movimientos.Any(pm => pm.MovimientoId == id);
                var totalTrasCambios = pokemon.Movimientos.Count + (yaLoTiene ? 0 : 1);

                if (totalTrasCambios > 4)
                    return BadRequest($"{pokemon.Nombre} ya tiene 4 movimientos.");
            }

            var actuales = await _context.PokemonMovimientos
                .Where(pm => pm.MovimientoId == id)
                .ToListAsync();

            var aEliminar = actuales
                .Where(pm => !idsUnicos.Contains(pm.PokemonId))
                .ToList();

            _context.PokemonMovimientos.RemoveRange(aEliminar);

            var existentes = actuales.Select(pm => pm.PokemonId).ToHashSet();

            foreach (var pokemonId in idsUnicos.Where(pid => !existentes.Contains(pid)))
            {
                _context.PokemonMovimientos.Add(new PokemonMovimiento
                {
                    PokemonId = pokemonId,
                    MovimientoId = id
                });
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict("No se pudo actualizar la relacion por un conflicto de datos.");
            }

            return NoContent();
        }

        /// <summary>
        /// Actualiza parcialmente los Pokemons que tienen este movimiento.
        /// </summary>
        /// <param name="id">Identificador del movimiento.</param>
        /// <param name="dto">Identificadores a agregar y/o eliminar.</param>
        /// <returns>204 si se actualiza; 404 si el movimiento no existe; 400 si los datos son inválidos; 409 si hay conflicto de datos.</returns>
        [HttpPatch("{id:int}/pokemons")]
        public async Task<IActionResult> PatchPokemonsPorMovimiento(int id, [FromBody] UpdateRelacionDto dto)
        {
            var movimiento = await _context.Movimientos.FindAsync(id);
            if (movimiento is null)
                return NotFound();

            if ((dto.Agregar?.Any() != true) && (dto.Eliminar?.Any() != true))
                return BadRequest("Debes enviar al menos un Pokemon para agregar o eliminar.");

            var agregar = dto.Agregar ?? [];
            var eliminar = dto.Eliminar ?? [];

            if (agregar.Count != agregar.Distinct().Count() || eliminar.Count != eliminar.Distinct().Count())
                return BadRequest("No se pueden repetir Pokemons.");

            if (agregar.Intersect(eliminar).Any())
                return BadRequest("Un Pokemon no puede estar en agregar y eliminar a la vez.");

            if (eliminar.Count > 0)
            {
                var aEliminar = await _context.PokemonMovimientos
                    .Where(pm => pm.MovimientoId == id && eliminar.Contains(pm.PokemonId))
                    .ToListAsync();

                _context.PokemonMovimientos.RemoveRange(aEliminar);
            }

            if (agregar.Count > 0)
            {
                var pokemons = await _context.Pokemons
                    .Include(p => p.Movimientos)
                    .Include(p => p.MovimientosPosibles)
                    .Where(p => agregar.Contains(p.PokemonId))
                    .ToListAsync();

                if (pokemons.Count != agregar.Count)
                    return BadRequest("Uno o mas Pokemons no existen.");

                foreach (var pokemon in pokemons)
                {
                    var esAprendible = pokemon.MovimientosPosibles
                        .Any(pm => pm.MovimientoId == id);

                    if (!esAprendible)
                        return BadRequest($"El movimiento no es aprendible por {pokemon.Nombre}.");

                    var yaLoTiene = pokemon.Movimientos.Any(pm => pm.MovimientoId == id);
                    var totalTrasCambios = pokemon.Movimientos.Count + (yaLoTiene ? 0 : 1);

                    if (totalTrasCambios > 4)
                        return BadRequest($"{pokemon.Nombre} ya tiene 4 movimientos.");

                    if (!yaLoTiene)
                    {
                        _context.PokemonMovimientos.Add(new PokemonMovimiento
                        {
                            PokemonId = pokemon.PokemonId,
                            MovimientoId = id
                        });
                    }
                }
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict("No se pudo actualizar la relacion por un conflicto de datos.");
            }

            return NoContent();
        }

        /// <summary>
        /// Obtiene los pokemons que pueden aprender este movimiento.
        /// </summary>
        /// <param name="id">Identificador del movimiento.</param>
        /// <returns>200 con la lista de pokemons; 404 si el movimiento no existe.</returns>
        [HttpGet("{id:int}/pokemons-posibles")]
        public async Task<ActionResult<IEnumerable<PokemonDTO>>> GetPokemonsPorMovimientoPosible(int id)
        {
            var exists = await _context.Movimientos.AnyAsync(m => m.MovimientoId == id);
            if (!exists)
                return NotFound();

            var pokemons = await _context.Pokemons
                .AsNoTracking()
                .Include(p => p.Tipos)
                .Where(p => p.MovimientosPosibles.Any(pm => pm.MovimientoId == id))
                .OrderBy(p => p.Nombre)
                .ToListAsync();

            return Ok(pokemons.Select(MapearPokemonSinMovimientos).ToList());
        }

        /// <summary>
        /// Reemplaza la lista completa de Pokemons que pueden aprender este movimiento.
        /// Los Pokemons que dejan de poder aprenderlo también pierden su asignación real.
        /// </summary>
        /// <param name="id">Identificador del movimiento.</param>
        /// <param name="dto">Lista completa de identificadores de Pokemon.</param>
        /// <returns>
        /// 204 si se actualiza; 404 si el movimiento no existe; 400 si los datos son inválidos; 409 si hay un conflicto de datos.
        /// </returns>
        [HttpPut("{id:int}/pokemons-posibles")]
        public async Task<IActionResult> UpdatePokemonsPorMovimientoPosible(
            int id,
            [FromBody] UpdateReemplazarRelacionDto dto)
        {
            var movimientoExiste = await _context.Movimientos
                .AnyAsync(m => m.MovimientoId == id);

            if (!movimientoExiste)
                return NotFound();

            var idsUnicos = dto.Ids.Distinct().ToList();

            if (idsUnicos.Count != dto.Ids.Count)
                return BadRequest("No se pueden repetir Pokemons.");

            var idsExistentes = await _context.Pokemons
                .Where(p => idsUnicos.Contains(p.PokemonId))
                .Select(p => p.PokemonId)
                .ToListAsync();

            if (idsExistentes.Count != idsUnicos.Count)
                return BadRequest("Uno o mas Pokemons no existen.");

            var relacionesActuales = await _context.PokemonMovimientosPosibles
                .Where(pm => pm.MovimientoId == id)
                .ToListAsync();

            var pokemonIdsActuales = relacionesActuales
                .Select(pm => pm.PokemonId)
                .ToHashSet();

            var relacionesAEliminar = relacionesActuales
                .Where(pm => !idsUnicos.Contains(pm.PokemonId))
                .ToList();

            _context.PokemonMovimientosPosibles.RemoveRange(relacionesAEliminar);

            foreach (var pokemonId in idsUnicos.Where(idPokemon => !pokemonIdsActuales.Contains(idPokemon)))
            {
                _context.PokemonMovimientosPosibles.Add(new PokemonMovimientoPosible
                {
                    PokemonId = pokemonId,
                    MovimientoId = id
                });
            }

            var movimientosRealesAEliminar = await _context.PokemonMovimientos
                .Where(pm =>
                    pm.MovimientoId == id &&
                    !idsUnicos.Contains(pm.PokemonId))
                .ToListAsync();

            _context.PokemonMovimientos.RemoveRange(movimientosRealesAEliminar);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict("No se pudo actualizar la relacion por un conflicto de datos.");
            }

            return NoContent();
        }

        /// <summary>
        /// Actualiza parcialmente los Pokemons que pueden aprender este movimiento.
        /// Los Pokemons eliminados también pierden su asignación real.
        /// </summary>
        /// <param name="id">Identificador del movimiento.</param>
        /// <param name="dto">Identificadores de Pokemon que se deben agregar o eliminar.</param>
        /// <returns>
        /// 204 si se actualiza; 404 si el movimiento no existe; 400 si los datos son inválidos; 409 si hay un conflicto de datos.
        /// </returns>
        [HttpPatch("{id:int}/pokemons-posibles")]
        public async Task<IActionResult> PatchPokemonsPorMovimientoPosible(
            int id,
            [FromBody] UpdateRelacionDto dto)
        {
            var movimientoExiste = await _context.Movimientos
                .AnyAsync(m => m.MovimientoId == id);

            if (!movimientoExiste)
                return NotFound();

            var agregar = dto.Agregar ?? [];
            var eliminar = dto.Eliminar ?? [];

            if (agregar.Count == 0 && eliminar.Count == 0)
                return BadRequest("Debes enviar al menos un Pokemon para agregar o eliminar.");

            if (agregar.Count != agregar.Distinct().Count() ||
                eliminar.Count != eliminar.Distinct().Count())
            {
                return BadRequest("No se pueden repetir Pokemons.");
            }

            if (agregar.Intersect(eliminar).Any())
                return BadRequest("Un Pokemon no puede estar en agregar y eliminar a la vez.");

            var idsReferenciados = agregar
                .Concat(eliminar)
                .Distinct()
                .ToList();

            var idsExistentes = await _context.Pokemons
                .Where(p => idsReferenciados.Contains(p.PokemonId))
                .Select(p => p.PokemonId)
                .ToListAsync();

            if (idsExistentes.Count != idsReferenciados.Count)
                return BadRequest("Uno o mas Pokemons no existen.");

            if (eliminar.Count > 0)
            {
                var relacionesAEliminar = await _context.PokemonMovimientosPosibles
                    .Where(pm =>
                        pm.MovimientoId == id &&
                        eliminar.Contains(pm.PokemonId))
                    .ToListAsync();

                _context.PokemonMovimientosPosibles.RemoveRange(relacionesAEliminar);

                var movimientosRealesAEliminar = await _context.PokemonMovimientos
                    .Where(pm =>
                        pm.MovimientoId == id &&
                        eliminar.Contains(pm.PokemonId))
                    .ToListAsync();

                _context.PokemonMovimientos.RemoveRange(movimientosRealesAEliminar);
            }

            if (agregar.Count > 0)
            {
                var relacionesExistentes = await _context.PokemonMovimientosPosibles
                    .Where(pm =>
                        pm.MovimientoId == id &&
                        agregar.Contains(pm.PokemonId))
                    .Select(pm => pm.PokemonId)
                    .ToListAsync();

                var idsYaRelacionados = relacionesExistentes.ToHashSet();

                foreach (var pokemonId in agregar.Where(idPokemon => !idsYaRelacionados.Contains(idPokemon)))
                {
                    _context.PokemonMovimientosPosibles.Add(new PokemonMovimientoPosible
                    {
                        PokemonId = pokemonId,
                        MovimientoId = id
                    });
                }
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict("No se pudo actualizar la relacion por un conflicto de datos.");
            }

            return NoContent();
        }

        /// <summary>
        /// Valida que el poder del movimiento sea consistente con su categoría.
        /// </summary>
        /// <param name="categoria">Categoría del movimiento.</param>
        /// <param name="poder">Poder del movimiento.</param>
        /// <returns>Mensaje de error si la validación falla, null si es válida.</returns>
        private static string? ValidarPoderSegunCategoria(CategoriaMovimiento categoria, int poder)
        {
            if (categoria == CategoriaMovimiento.Estado && poder != 0)
                return "Si la categoria es Estado, el poder debe ser 0.";

            if ((categoria == CategoriaMovimiento.Fisico || categoria == CategoriaMovimiento.Especial) && poder <= 0)
                return "Si la categoria es Fisico o Especial, el poder debe ser mayor que 0.";

            return null;
        }

        private static PokemonDTO MapearPokemonSinMovimientos(Pokemon p)
        {
            return new PokemonDTO
            {
                Id = p.PokemonId,
                Nombre = p.Nombre,
                SaludTotalBase = p.SaludTotalBase,
                AtaqueBase = p.AtaqueBase,
                DefensaBase = p.DefensaBase,
                AtaqueEspecialBase = p.AtaqueEspecialBase,
                DefensaEspecialBase = p.DefensaEspecialBase,
                VelocidadBase = p.VelocidadBase,
                Tipos = [.. p.Tipos.Select(t => t.Tipo)],
                Movimientos = [],
                MovimientosPosibles = []
            };
        }
    }
}