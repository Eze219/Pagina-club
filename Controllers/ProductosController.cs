using ClubHuracanBackend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace ClubHuracanBackend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductosController : ControllerBase
{
    private readonly string _connStr;

    public ProductosController(IConfiguration config)
    {
        _connStr = config.GetConnectionString("DefaultConnection")!;
    }

    [HttpGet]
    public async Task<IActionResult> GetActivos()
    {
        var lista = await ListarProductosAsync(soloActivos: true);
        return Ok(lista);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("todos")]
    public async Task<IActionResult> GetTodos()
    {
        var lista = await ListarProductosAsync(soloActivos: false);
        return Ok(lista);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] Producto prod)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        await using var conn = new SqlConnection(_connStr);
        await conn.OpenAsync();

        var sql = @"
            INSERT INTO Productos (Nombre, Descripcion, Precio, Stock, ImagenUrl, Activo)
            OUTPUT INSERTED.Id
            VALUES (@Nombre, @Descripcion, @Precio, @Stock, @ImagenUrl, @Activo)";

        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Nombre", prod.Nombre.Trim());
        cmd.Parameters.AddWithValue("@Descripcion", prod.Descripcion.Trim());
        cmd.Parameters.AddWithValue("@Precio", prod.Precio);
        cmd.Parameters.AddWithValue("@Stock", prod.Stock);
        cmd.Parameters.AddWithValue("@ImagenUrl", string.IsNullOrWhiteSpace(prod.ImagenUrl) ? "../assets/img/shop/shop1.jpg" : prod.ImagenUrl.Trim());
        cmd.Parameters.AddWithValue("@Activo", prod.Activo);

        prod.Id = (int)(await cmd.ExecuteScalarAsync() ?? 0);
        return CreatedAtAction(nameof(GetActivos), new { id = prod.Id }, prod);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(int id, [FromBody] Producto prod)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        await using var conn = new SqlConnection(_connStr);
        await conn.OpenAsync();

        var sql = @"
            UPDATE Productos
            SET Nombre = @Nombre, Descripcion = @Descripcion, Precio = @Precio,
                Stock = @Stock, ImagenUrl = @ImagenUrl, Activo = @Activo
            WHERE Id = @Id";

        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.Parameters.AddWithValue("@Nombre", prod.Nombre.Trim());
        cmd.Parameters.AddWithValue("@Descripcion", prod.Descripcion.Trim());
        cmd.Parameters.AddWithValue("@Precio", prod.Precio);
        cmd.Parameters.AddWithValue("@Stock", prod.Stock);
        cmd.Parameters.AddWithValue("@ImagenUrl", string.IsNullOrWhiteSpace(prod.ImagenUrl) ? "../assets/img/shop/shop1.jpg" : prod.ImagenUrl.Trim());
        cmd.Parameters.AddWithValue("@Activo", prod.Activo);

        var rows = await cmd.ExecuteNonQueryAsync();
        if (rows == 0) return NotFound(new { message = "Producto no encontrado." });

        prod.Id = id;
        return Ok(prod);
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        await using var conn = new SqlConnection(_connStr);
        await conn.OpenAsync();

        // Baja lógica para no romper historial de pedidos existentes
        var sql = "UPDATE Productos SET Activo = 0 WHERE Id = @Id";
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);

        var rows = await cmd.ExecuteNonQueryAsync();
        if (rows == 0) return NotFound(new { message = "Producto no encontrado." });

        return Ok(new { message = "Producto desactivado correctamente." });
    }

    private async Task<List<Producto>> ListarProductosAsync(bool soloActivos)
    {
        var lista = new List<Producto>();
        await using var conn = new SqlConnection(_connStr);
        await conn.OpenAsync();

        var sql = soloActivos
            ? "SELECT Id, Nombre, Descripcion, Precio, Stock, ImagenUrl, Activo FROM Productos WHERE Activo = 1 ORDER BY Id"
            : "SELECT Id, Nombre, Descripcion, Precio, Stock, ImagenUrl, Activo FROM Productos ORDER BY Id";

        await using var cmd = new SqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new Producto
            {
                Id = reader.GetInt32(0),
                Nombre = reader.GetString(1),
                Descripcion = reader.GetString(2),
                Precio = reader.GetDecimal(3),
                Stock = reader.GetInt32(4),
                ImagenUrl = reader.GetString(5),
                Activo = reader.GetBoolean(6)
            });
        }
        return lista;
    }
}
