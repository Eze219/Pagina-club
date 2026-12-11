using System.Security.Claims;
using System.Text;
using ClubHuracanBackend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace ClubHuracanBackend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PedidosController : ControllerBase
{
    private readonly string _connStr;
    private readonly IConfiguration _config;

    public PedidosController(IConfiguration config)
    {
        _connStr = config.GetConnectionString("DefaultConnection")!;
        _config = config;
    }

    [HttpPost]
    public async Task<IActionResult> CrearPedido([FromBody] CrearPedidoRequest req)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        if (req.MetodoPago != "MercadoPago" && req.MetodoPago != "Efectivo")
            return BadRequest(new { message = "Método de pago inválido. Debe ser 'MercadoPago' o 'Efectivo'." });

        int? usuarioId = null;
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (int.TryParse(userIdClaim, out var parsedId)) usuarioId = parsedId;

        await using var conn = new SqlConnection(_connStr);
        await conn.OpenAsync();
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync();

        try
        {
            var detalles = new List<PedidoDetalleDto>();
            decimal total = 0;

            foreach (var item in req.Items)
            {
                var prodCmd = new SqlCommand(
                    "SELECT Id, Nombre, Precio, Stock FROM Productos WHERE Id = @Id AND Activo = 1",
                    conn, tx);
                prodCmd.Parameters.AddWithValue("@Id", item.ProductoId);

                await using var reader = await prodCmd.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                {
                    await tx.RollbackAsync();
                    return BadRequest(new { message = $"El producto #{item.ProductoId} no existe o no está disponible." });
                }

                var nombre = reader.GetString(1);
                var precio = reader.GetDecimal(2);
                var stock = reader.GetInt32(3);
                await reader.CloseAsync();

                if (stock < item.Cantidad)
                {
                    await tx.RollbackAsync();
                    return BadRequest(new { message = $"Stock insuficiente para '{nombre}' (disponible: {stock})." });
                }

                var updStock = new SqlCommand(
                    "UPDATE Productos SET Stock = Stock - @Cant WHERE Id = @Id",
                    conn, tx);
                updStock.Parameters.AddWithValue("@Cant", item.Cantidad);
                updStock.Parameters.AddWithValue("@Id", item.ProductoId);
                await updStock.ExecuteNonQueryAsync();

                total += precio * item.Cantidad;
                detalles.Add(new PedidoDetalleDto
                {
                    ProductoId = item.ProductoId,
                    NombreProducto = nombre,
                    Cantidad = item.Cantidad,
                    PrecioUnitario = precio
                });
            }

            var insertPedidoSql = @"
                INSERT INTO Pedidos (UsuarioId, ClienteNombre, ClienteEmail, ClienteTelefono, MetodoPago, Estado, Total, Notas)
                OUTPUT INSERTED.Id, INSERTED.FechaPedido
                VALUES (@UsuarioId, @Nombre, @Email, @Telefono, @MetodoPago, 'Pendiente', @Total, @Notas)";

            await using var pedCmd = new SqlCommand(insertPedidoSql, conn, tx);
            pedCmd.Parameters.AddWithValue("@UsuarioId", (object?)usuarioId ?? DBNull.Value);
            pedCmd.Parameters.AddWithValue("@Nombre", req.ClienteNombre.Trim());
            pedCmd.Parameters.AddWithValue("@Email", req.ClienteEmail.Trim());
            pedCmd.Parameters.AddWithValue("@Telefono", req.ClienteTelefono.Trim());
            pedCmd.Parameters.AddWithValue("@MetodoPago", req.MetodoPago);
            pedCmd.Parameters.AddWithValue("@Total", total);
            pedCmd.Parameters.AddWithValue("@Notas", (object?)req.Notas?.Trim() ?? DBNull.Value);

            await using var pedReader = await pedCmd.ExecuteReaderAsync();
            await pedReader.ReadAsync();
            var pedidoId = pedReader.GetInt32(0);
            var fechaPedido = pedReader.GetDateTime(1);
            await pedReader.CloseAsync();

            foreach (var det in detalles)
            {
                var detSql = @"
                    INSERT INTO PedidoDetalles (PedidoId, ProductoId, NombreProducto, Cantidad, PrecioUnitario)
                    VALUES (@PedidoId, @ProductoId, @NombreProducto, @Cantidad, @PrecioUnitario)";
                await using var detCmd = new SqlCommand(detSql, conn, tx);
                detCmd.Parameters.AddWithValue("@PedidoId", pedidoId);
                detCmd.Parameters.AddWithValue("@ProductoId", det.ProductoId);
                detCmd.Parameters.AddWithValue("@NombreProducto", det.NombreProducto);
                detCmd.Parameters.AddWithValue("@Cantidad", det.Cantidad);
                detCmd.Parameters.AddWithValue("@PrecioUnitario", det.PrecioUnitario);
                await detCmd.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();

            var pedidoDto = new PedidoDto
            {
                Id = pedidoId,
                UsuarioId = usuarioId,
                ClienteNombre = req.ClienteNombre.Trim(),
                ClienteEmail = req.ClienteEmail.Trim(),
                ClienteTelefono = req.ClienteTelefono.Trim(),
                MetodoPago = req.MetodoPago,
                Estado = "Pendiente",
                Total = total,
                Notas = req.Notas?.Trim(),
                FechaPedido = fechaPedido,
                Detalles = detalles
            };

            var whatsappNumero = _config["Tienda:WhatsAppNumero"] ?? "5493533402597";
            var sb = new StringBuilder();
            sb.AppendLine($"¡Hola! Realicé el pedido *#{pedidoId}* en Globo Shop:");
            foreach (var d in detalles)
                sb.AppendLine($"• {d.Cantidad}x {d.NombreProducto} (${d.Subtotal:N0})");
            sb.AppendLine($"*Total:* ${total:N0}");
            sb.AppendLine($"*Forma de pago:* {(req.MetodoPago == "MercadoPago" ? "Transferencia Mercado Pago" : "Efectivo al retirar")}");
            sb.AppendLine($"*Nombre:* {pedidoDto.ClienteNombre}");
            sb.AppendLine($"*Tel:* {pedidoDto.ClienteTelefono}");
            if (!string.IsNullOrWhiteSpace(pedidoDto.Notas))
                sb.AppendLine($"*Notas:* {pedidoDto.Notas}");

            var whatsappUrl = $"https://wa.me/{whatsappNumero}?text={Uri.EscapeDataString(sb.ToString())}";

            MercadoPagoInfo? mpInfo = null;
            if (req.MetodoPago == "MercadoPago")
            {
                mpInfo = new MercadoPagoInfo
                {
                    Alias = _config["Tienda:MercadoPagoAlias"] ?? "",
                    Cvu = _config["Tienda:MercadoPagoCvu"] ?? "",
                    Titular = _config["Tienda:MercadoPagoTitular"] ?? "",
                    LinkPago = _config["Tienda:MercadoPagoLink"]
                };
            }

            return Ok(new CrearPedidoResponse
            {
                Pedido = pedidoDto,
                WhatsAppUrl = whatsappUrl,
                DatosMercadoPago = mpInfo
            });
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    [Authorize]
    [HttpGet("mis-pedidos")]
    public async Task<IActionResult> MisPedidos()
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdStr, out var userId)) return Unauthorized();

        var pedidos = await ListarPedidosAsync(usuarioId: userId);
        return Ok(pedidos);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> GetTodos()
    {
        var pedidos = await ListarPedidosAsync(usuarioId: null);
        return Ok(pedidos);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}/estado")]
    public async Task<IActionResult> ActualizarEstado(int id, [FromBody] ActualizarEstadoPedidoRequest req)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        await using var conn = new SqlConnection(_connStr);
        await conn.OpenAsync();

        var sql = "UPDATE Pedidos SET Estado = @Estado WHERE Id = @Id";
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.Parameters.AddWithValue("@Estado", req.Estado.Trim());

        var rows = await cmd.ExecuteNonQueryAsync();
        if (rows == 0) return NotFound(new { message = "Pedido no encontrado." });

        return Ok(new { message = "Estado actualizado.", id, estado = req.Estado.Trim() });
    }

    private async Task<List<PedidoDto>> ListarPedidosAsync(int? usuarioId)
    {
        var lista = new List<PedidoDto>();
        await using var conn = new SqlConnection(_connStr);
        await conn.OpenAsync();

        var sql = usuarioId.HasValue
            ? "SELECT Id, UsuarioId, ClienteNombre, ClienteEmail, ClienteTelefono, MetodoPago, Estado, Total, Notas, FechaPedido FROM Pedidos WHERE UsuarioId = @Uid ORDER BY FechaPedido DESC"
            : "SELECT Id, UsuarioId, ClienteNombre, ClienteEmail, ClienteTelefono, MetodoPago, Estado, Total, Notas, FechaPedido FROM Pedidos ORDER BY FechaPedido DESC";

        await using var cmd = new SqlCommand(sql, conn);
        if (usuarioId.HasValue) cmd.Parameters.AddWithValue("@Uid", usuarioId.Value);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new PedidoDto
            {
                Id = reader.GetInt32(0),
                UsuarioId = reader.IsDBNull(1) ? null : reader.GetInt32(1),
                ClienteNombre = reader.GetString(2),
                ClienteEmail = reader.GetString(3),
                ClienteTelefono = reader.GetString(4),
                MetodoPago = reader.GetString(5),
                Estado = reader.GetString(6),
                Total = reader.GetDecimal(7),
                Notas = reader.IsDBNull(8) ? null : reader.GetString(8),
                FechaPedido = reader.GetDateTime(9)
            });
        }
        await reader.CloseAsync();

        foreach (var ped in lista)
        {
            var detSql = "SELECT ProductoId, NombreProducto, Cantidad, PrecioUnitario FROM PedidoDetalles WHERE PedidoId = @Pid";
            await using var detCmd = new SqlCommand(detSql, conn);
            detCmd.Parameters.AddWithValue("@Pid", ped.Id);
            await using var detReader = await detCmd.ExecuteReaderAsync();
            while (await detReader.ReadAsync())
            {
                ped.Detalles.Add(new PedidoDetalleDto
                {
                    ProductoId = detReader.GetInt32(0),
                    NombreProducto = detReader.GetString(1),
                    Cantidad = detReader.GetInt32(2),
                    PrecioUnitario = detReader.GetDecimal(3)
                });
            }
            await detReader.CloseAsync();
        }

        return lista;
    }
}
