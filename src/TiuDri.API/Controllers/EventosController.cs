using Microsoft.AspNetCore.Mvc;
using TiuDri.API.Notificacao;

namespace TiuDri.API.Controllers;

[ApiController]
[Route("api/eventos")]
public class EventosController(NotificadorSse notificador) : ControllerBase
{
    /// <summary>Canal de avisos em tempo real (Server-Sent Events).</summary>
    [HttpGet]
    public Task Transmitir() => notificador.Transmitir(HttpContext);
}
