using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;

namespace ClubHuracanBackend.Services;

public static class DbInitializer
{
    public static async Task SeedUsuariosInicialesAsync(string connectionString, ILogger logger)
    {
        try
        {
            await using var conn = new SqlConnection(connectionString);
            await conn.OpenAsync();

            var checkCmd = new SqlCommand("SELECT COUNT(1) FROM Usuarios", conn);
            var count = (int)(await checkCmd.ExecuteScalarAsync() ?? 0);
            if (count > 0) return;

            var hasher = new PasswordHasher<object>();
            var adminHash = hasher.HashPassword(new object(), "Admin123!");
            var clienteHash = hasher.HashPassword(new object(), "Cliente123!");

            var insertSql = @"
                INSERT INTO Usuarios (Nombre, Email, PasswordHash, Rol, Telefono)
                VALUES
                (@AdminNombre, @AdminEmail, @AdminHash, 'Admin', @AdminTel),
                (@CliNombre, @CliEmail, @CliHash, 'Cliente', @CliTel)";

            await using var cmd = new SqlCommand(insertSql, conn);
            cmd.Parameters.AddWithValue("@AdminNombre", "Administrador Huracán");
            cmd.Parameters.AddWithValue("@AdminEmail", "admin@clubhuracan.com");
            cmd.Parameters.AddWithValue("@AdminHash", adminHash);
            cmd.Parameters.AddWithValue("@AdminTel", "3533402597");

            cmd.Parameters.AddWithValue("@CliNombre", "Socio Demo");
            cmd.Parameters.AddWithValue("@CliEmail", "cliente@clubhuracan.com");
            cmd.Parameters.AddWithValue("@CliHash", clienteHash);
            cmd.Parameters.AddWithValue("@CliTel", "3533000000");

            await cmd.ExecuteNonQueryAsync();
            logger.LogInformation("Usuarios iniciales creados: admin@clubhuracan.com / cliente@clubhuracan.com");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudieron sembrar usuarios iniciales. Verificá que database.sql haya sido ejecutado en SQL Server Express.");
        }
    }
}
