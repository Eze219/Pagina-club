using System.Security.Claims;
using ClubHuracanBackend.Models;
using ClubHuracanBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace ClubHuracanBackend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly string _connStr;
    private readonly JwtService _jwtService;
    private readonly PasswordHasher<object> _hasher = new();

    public AuthController(IConfiguration config, JwtService jwtService)
    {
        _connStr = config.GetConnectionString("DefaultConnection")!;
        _jwtService = jwtService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        await using var conn = new SqlConnection(_connStr);
        await conn.OpenAsync();

        var existsCmd = new SqlCommand("SELECT COUNT(1) FROM Usuarios WHERE Email = @Email", conn);
        existsCmd.Parameters.AddWithValue("@Email", req.Email.Trim().ToLower());
        if ((int)(await existsCmd.ExecuteScalarAsync() ?? 0) > 0)
            return Conflict(new { message = "Ya existe una cuenta con ese email." });

        var hash = _hasher.HashPassword(new object(), req.Password);

        var insertSql = @"
            INSERT INTO Usuarios (Nombre, Email, PasswordHash, Rol, Telefono)
            OUTPUT INSERTED.Id, INSERTED.FechaCreacion
            VALUES (@Nombre, @Email, @Hash, 'Cliente', @Telefono)";

        await using var cmd = new SqlCommand(insertSql, conn);
        cmd.Parameters.AddWithValue("@Nombre", req.Nombre.Trim());
        cmd.Parameters.AddWithValue("@Email", req.Email.Trim().ToLower());
        cmd.Parameters.AddWithValue("@Hash", hash);
        cmd.Parameters.AddWithValue("@Telefono", (object?)req.Telefono?.Trim() ?? DBNull.Value);

        await using var reader = await cmd.ExecuteReaderAsync();
        await reader.ReadAsync();

        var usuario = new Usuario
        {
            Id = reader.GetInt32(0),
            Nombre = req.Nombre.Trim(),
            Email = req.Email.Trim().ToLower(),
            Rol = "Cliente",
            Telefono = req.Telefono?.Trim(),
            FechaCreacion = reader.GetDateTime(1)
        };

        var token = _jwtService.GenerarToken(usuario);
        return Ok(new AuthResponse { Token = token, Usuario = usuario });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        await using var conn = new SqlConnection(_connStr);
        await conn.OpenAsync();

        var sql = "SELECT Id, Nombre, Email, PasswordHash, Rol, Telefono, FechaCreacion FROM Usuarios WHERE Email = @Email";
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Email", req.Email.Trim().ToLower());

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return Unauthorized(new { message = "Email o contraseña incorrectos." });

        var hash = reader.GetString(3);
        var verify = _hasher.VerifyHashedPassword(new object(), hash, req.Password);
        if (verify == PasswordVerificationResult.Failed)
            return Unauthorized(new { message = "Email o contraseña incorrectos." });

        var usuario = new Usuario
        {
            Id = reader.GetInt32(0),
            Nombre = reader.GetString(1),
            Email = reader.GetString(2),
            Rol = reader.GetString(4),
            Telefono = reader.IsDBNull(5) ? null : reader.GetString(5),
            FechaCreacion = reader.GetDateTime(6)
        };

        var token = _jwtService.GenerarToken(usuario);
        return Ok(new AuthResponse { Token = token, Usuario = usuario });
    }

    [Authorize]
    [HttpGet("me")]
    public IActionResult Me()
    {
        return Ok(new
        {
            Id = User.FindFirstValue(ClaimTypes.NameIdentifier),
            Nombre = User.FindFirstValue(ClaimTypes.Name),
            Email = User.FindFirstValue(ClaimTypes.Email),
            Rol = User.FindFirstValue(ClaimTypes.Role)
        });
    }
}
