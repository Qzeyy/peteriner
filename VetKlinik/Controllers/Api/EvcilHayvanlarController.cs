using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[Route("api/evcilhayvanlar")]
[ApiController]
[Authorize]
public class EvcilHayvanlarController : ControllerBase
{
    private readonly AsiServisi _asiServisi;

    public EvcilHayvanlarController(AsiServisi asiServisi)
    {
        _asiServisi = asiServisi;
    }

    // GET: /api/evcilhayvanlar/5/asilar -> hayvanın aşı geçmişi ve bekleyen dozları
    [HttpGet("{id}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id)
    {
        // Başkasının hayvanıysa bulunamaz ve 404 döner.
        var hayvan = await _asiServisi.ErisilebilirHayvanlar(User).FirstOrDefaultAsync(e => e.Id == id);
        if (hayvan == null)
        {
            return NotFound(new { mesaj = "Evcil hayvan bulunamadı." });
        }

        return Ok(AsiServisi.TakvimHazirla(hayvan));
    }
}
