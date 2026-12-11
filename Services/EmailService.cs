using System.Net;
using System.Net.Mail;
using ClubHuracanBackend.Models;

namespace ClubHuracanBackend.Services;

public class EmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration config, ILogger<EmailService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task<(bool Enviado, string? Detalle)> EnviarConsultaAdminAsync(ContactoRequest req)
    {
        var host = _config["Smtp:Host"];
        var user = _config["Smtp:User"];
        var password = _config["Smtp:Password"];
        var adminEmail = _config["Smtp:AdminEmail"];

        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(user) ||
            user == "tu-correo@gmail.com" || string.IsNullOrWhiteSpace(adminEmail))
        {
            _logger.LogWarning("SMTP no configurado aún en appsettings.json. Se guardó la consulta en SQL Server.");
            return (false, "Consulta guardada en base de datos (SMTP pendiente de configurar en appsettings.json).");
        }

        try
        {
            var port = _config.GetValue<int>("Smtp:Port", 587);
            var enableSsl = _config.GetValue<bool>("Smtp:EnableSsl", true);

            using var client = new SmtpClient(host, port)
            {
                Credentials = new NetworkCredential(user, password),
                EnableSsl = enableSsl
            };

            var body = $@"
                <h2>Nueva consulta desde el sitio web - Club Atlético Huracán</h2>
                <p><strong>Nombre:</strong> {WebUtility.HtmlEncode(req.Nombre)}</p>
                <p><strong>Email:</strong> {WebUtility.HtmlEncode(req.Email)}</p>
                <p><strong>Teléfono:</strong> {WebUtility.HtmlEncode(req.Telefono ?? "-")}</p>
                <p><strong>Dirección:</strong> {WebUtility.HtmlEncode(req.Direccion ?? "-")}</p>
                <p><strong>Motivo:</strong> {WebUtility.HtmlEncode(req.Motivo ?? "No especificado")}</p>
                <hr />
                <p><strong>Mensaje:</strong></p>
                <p>{WebUtility.HtmlEncode(req.Mensaje).Replace("\n", "<br/>")}</p>
            ";

            using var mail = new MailMessage
            {
                From = new MailAddress(user, "Web Club Atlético Huracán"),
                Subject = $"[Web Huracán] Nueva consulta: {req.Motivo ?? "Contacto"} - {req.Nombre}",
                Body = body,
                IsBodyHtml = true
            };
            mail.To.Add(adminEmail);
            mail.ReplyToList.Add(new MailAddress(req.Email, req.Nombre));

            await client.SendMailAsync(mail);
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar correo SMTP al administrador.");
            return (false, "La consulta se guardó en la base de datos, pero falló el envío SMTP.");
        }
    }
}
