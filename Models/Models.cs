using System.ComponentModel.DataAnnotations;

namespace ClubHuracanBackend.Models;

public class Usuario
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Rol { get; set; } = "Cliente";
    public string? Telefono { get; set; }
    public DateTime FechaCreacion { get; set; }
}

public class RegisterRequest
{
    [Required] public string Nombre { get; set; } = string.Empty;
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required, MinLength(6)] public string Password { get; set; } = string.Empty;
    public string? Telefono { get; set; }
}

public class LoginRequest
{
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required] public string Password { get; set; } = string.Empty;
}

public class AuthResponse
{
    public string Token { get; set; } = string.Empty;
    public Usuario Usuario { get; set; } = new();
}

public class Producto
{
    public int Id { get; set; }
    [Required] public string Nombre { get; set; } = string.Empty;
    [Required] public string Descripcion { get; set; } = string.Empty;
    [Range(0, 9999999)] public decimal Precio { get; set; }
    [Range(0, 100000)] public int Stock { get; set; }
    public string ImagenUrl { get; set; } = "../assets/img/shop/shop1.jpg";
    public bool Activo { get; set; } = true;
}

public class Noticia
{
    public int Id { get; set; }
    [Required] public string Titulo { get; set; } = string.Empty;
    [Required] public string Contenido { get; set; } = string.Empty;
    public string ImagenUrl { get; set; } = "../assets/img/noticias/noticia1.jpg";
    public DateTime FechaPublicacion { get; set; } = DateTime.Now;
    public bool Activa { get; set; } = true;
}

public class PedidoItemRequest
{
    public int ProductoId { get; set; }
    [Range(1, 100)] public int Cantidad { get; set; }
}

public class CrearPedidoRequest
{
    [Required] public string ClienteNombre { get; set; } = string.Empty;
    [Required, EmailAddress] public string ClienteEmail { get; set; } = string.Empty;
    [Required] public string ClienteTelefono { get; set; } = string.Empty;
    [Required] public string MetodoPago { get; set; } = "Efectivo"; // "MercadoPago" | "Efectivo"
    public string? Notas { get; set; }
    [Required, MinLength(1)] public List<PedidoItemRequest> Items { get; set; } = new();
}

public class PedidoDetalleDto
{
    public int ProductoId { get; set; }
    public string NombreProducto { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal Subtotal => Cantidad * PrecioUnitario;
}

public class PedidoDto
{
    public int Id { get; set; }
    public int? UsuarioId { get; set; }
    public string ClienteNombre { get; set; } = string.Empty;
    public string ClienteEmail { get; set; } = string.Empty;
    public string ClienteTelefono { get; set; } = string.Empty;
    public string MetodoPago { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public string? Notas { get; set; }
    public DateTime FechaPedido { get; set; }
    public List<PedidoDetalleDto> Detalles { get; set; } = new();
}

public class CrearPedidoResponse
{
    public PedidoDto Pedido { get; set; } = new();
    public string WhatsAppUrl { get; set; } = string.Empty;
    public MercadoPagoInfo? DatosMercadoPago { get; set; }
}

public class MercadoPagoInfo
{
    public string Alias { get; set; } = string.Empty;
    public string Cvu { get; set; } = string.Empty;
    public string Titular { get; set; } = string.Empty;
    public string? LinkPago { get; set; }
}

public class ActualizarEstadoPedidoRequest
{
    [Required] public string Estado { get; set; } = string.Empty;
}

public class ContactoRequest
{
    [Required] public string Nombre { get; set; } = string.Empty;
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public string? Direccion { get; set; }
    public string? Motivo { get; set; }
    [Required] public string Mensaje { get; set; } = string.Empty;
}

public class ConsultaContactoDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public string? Direccion { get; set; }
    public string? Motivo { get; set; }
    public string Mensaje { get; set; } = string.Empty;
    public bool Leida { get; set; }
    public DateTime FechaEnvio { get; set; }
}
