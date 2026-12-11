using ClubHuracanBackend.Models;
using ClubHuracanBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace ClubHuracanBackend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ContactoController : ControllerBase
{
    private readonly string _connStr;
    private readonly EmailService _emailService;

    public ContactoController(IConfiguration config, EmailService emailService)
    {
        _connStr = config.GetConnectionString("DefaultConnection")!;
        _emailService = emailService;
    }

    [HttpPost]
    public async Task<IActionResult> Enviar([FromBody] ContactoRequest req)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        await using var conn = new SqlConnection(_connStr);
        await conn.OpenAsync();

        var sql = @"
            INSERT INTO ConsultasContacto (Nombre, Email, Telefono, Direccion, Motivo, Mensaje)
            OUTPUT INSERTED.Id
            VALUES (@Nombre, @Email, @Telefono, @Direccion, @Motivo, @Mensaje)";

        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Nombre", req.Nombre.Trim());
        cmd.Parameters.AddWithValue("@Email", req.Email.Trim());
        cmd.Parameters.AddWithValue("@Telefono", (object?)req.Telefono?.Trim() ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Direccion", (object?)req.Direccion?.Trim() ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Motivo", (object?)req.Motivo?.Trim() ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Mensaje", req.Mensaje.Trim());

        var id = (int)(await cmd.ExecuteScalarAsync() ?? 0);

        var (enviado, detalle) = await _emailService.EnviarConsultaAdminAsync(req);

        return Ok(new
        {
            id,
            emailEnviado = enviado,
            message = enviado
                ? "¡Consulta enviada! El administrador recibió tu mensaje por correo."
                : $"¡Consulta registrada (#{id})! {detalle}"
        });
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Listar()
    {
        var lista = new List<ConsultaContactoDto>();
        await using var conn = new SqlConnection(_connStr);
        await conn.OpenAsync();

        var sql = "SELECT Id, Nombre, Email, Telefono, Direccion, Motivo, Mensaje, Leida, FechaEnvio FROM ConsultasContacto ORDER BY FechaEnvio DESC";
        await using var cmd = new SqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new ConsultaContactoDto
            {
                Id = reader.GetInt32(0),
                Nombre = reader.GetString(1),
                Email = reader.GetString(2),
                Telefono = reader.IsDBNull(3) ? null : reader.GetString(3),
                Direccion = reader.IsDBNull(4) ? null : reader.GetString(4),
                Motivo = reader.IsDBNull(5) ? null : reader.GetString(5),
                Mensaje = reader.GetString(6),
                Leida = reader.GetBoolean(7),
                FechaEnvio = reader.GetDateTime(8)
            });
        }
        return Ok(lista);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}/leida")]
    public async Task<IActionResult> MarcarLeida(int id)
    {
        await using var conn = new SqlConnection(_connStr);
        await conn.OpenAsync();

        var sql = "UPDATE ConsultasContacto SET Leida = 1 WHERE Id = @Id";
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);

        var rows = await cmd.ExecuteNonQueryAsync();
        if (rows == 0) return NotFound(new { message = "Consulta no encontrada." });

        return Ok(new { message = "Consulta marcada como leída." });
    }
}
