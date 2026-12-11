using ClubHuracanBackend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace ClubHuracanBackend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NoticiasController : ControllerBase
{
    private readonly string _connStr;

    public NoticiasController(IConfiguration config)
    {
        _connStr = config.GetConnectionString("DefaultConnection")!;
    }

    [HttpGet]
    public async Task<IActionResult> GetActivas()
    {
        var lista = new List<Noticia>();
        await using var conn = new SqlConnection(_connStr);
        await conn.OpenAsync();

        var sql = "SELECT Id, Titulo, Contenido, ImagenUrl, FechaPublicacion, Activa FROM Noticias WHERE Activa = 1 ORDER BY FechaPublicacion DESC";
        await using var cmd = new SqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new Noticia
            {
                Id = reader.GetInt32(0),
                Titulo = reader.GetString(1),
                Contenido = reader.GetString(2),
                ImagenUrl = reader.GetString(3),
                FechaPublicacion = reader.GetDateTime(4),
                Activa = reader.GetBoolean(5)
            });
        }
        return Ok(lista);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] Noticia noticia)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        await using var conn = new SqlConnection(_connStr);
        await conn.OpenAsync();

        var sql = @"
            INSERT INTO Noticias (Titulo, Contenido, ImagenUrl, Activa)
            OUTPUT INSERTED.Id, INSERTED.FechaPublicacion
            VALUES (@Titulo, @Contenido, @ImagenUrl, @Activa)";

        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Titulo", noticia.Titulo.Trim());
        cmd.Parameters.AddWithValue("@Contenido", noticia.Contenido.Trim());
        cmd.Parameters.AddWithValue("@ImagenUrl", string.IsNullOrWhiteSpace(noticia.ImagenUrl) ? "../assets/img/noticias/noticia1.jpg" : noticia.ImagenUrl.Trim());
        cmd.Parameters.AddWithValue("@Activa", noticia.Activa);

        await using var reader = await cmd.ExecuteReaderAsync();
        await reader.ReadAsync();
        noticia.Id = reader.GetInt32(0);
        noticia.FechaPublicacion = reader.GetDateTime(1);

        return CreatedAtAction(nameof(GetActivas), new { id = noticia.Id }, noticia);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(int id, [FromBody] Noticia noticia)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        await using var conn = new SqlConnection(_connStr);
        await conn.OpenAsync();

        var sql = @"
            UPDATE Noticias
            SET Titulo = @Titulo, Contenido = @Contenido, ImagenUrl = @ImagenUrl, Activa = @Activa
            WHERE Id = @Id";

        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.Parameters.AddWithValue("@Titulo", noticia.Titulo.Trim());
        cmd.Parameters.AddWithValue("@Contenido", noticia.Contenido.Trim());
        cmd.Parameters.AddWithValue("@ImagenUrl", string.IsNullOrWhiteSpace(noticia.ImagenUrl) ? "../assets/img/noticias/noticia1.jpg" : noticia.ImagenUrl.Trim());
        cmd.Parameters.AddWithValue("@Activa", noticia.Activa);

        var rows = await cmd.ExecuteNonQueryAsync();
        if (rows == 0) return NotFound(new { message = "Noticia no encontrada." });

        noticia.Id = id;
        return Ok(noticia);
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        await using var conn = new SqlConnection(_connStr);
        await conn.OpenAsync();

        var sql = "DELETE FROM Noticias WHERE Id = @Id";
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);

        var rows = await cmd.ExecuteNonQueryAsync();
        if (rows == 0) return NotFound(new { message = "Noticia no encontrada." });

        return Ok(new { message = "Noticia eliminada correctamente." });
    }
}
