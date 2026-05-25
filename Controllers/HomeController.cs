using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using HotelAdler.Models;

namespace HotelAdler.Controllers;

public class HomeController : Controller
{
    private readonly IHttpClientFactory _http;
    private readonly IConfiguration _cfg;

    public HomeController(IHttpClientFactory http, IConfiguration cfg)
    {
        _http = http;
        _cfg = cfg;
    }

    public IActionResult Index() => View();
    public IActionResult Restaurace() => View();
    public IActionResult Vylety() => View();
    public IActionResult Galerie() => View();

    [HttpPost("api/chat")]
    public async Task<IActionResult> Chat([FromBody] ChatRequest req)
    {
        if (string.IsNullOrWhiteSpace(req?.Message)) return BadRequest();

        const string system = """
            Jsi hotelový asistent Hotelu Adler v Českých Budějovicích. Odpovídáš česky, stručně a přátelsky.

            Základní informace:
            - Hotel Adler, Klostermannova 6, 370 04 České Budějovice
            - Tel: +420 387 330 158
            - E-mail: info@hotel-adler.cz
            - 5 minut pěšky od Náměstí Přemysla Otakara II (historické centrum)
            - 10 km od zámku Hluboká nad Vltavou
            - 22 km od Českého Krumlova (UNESCO)

            Ubytování (24 pokojů):
            - 2× jednolůžkový pokoj
            - 20× dvoulůžkový pokoj (standard i superior)
            - 2× trojlůžkový pokoj
            Vybavení všech pokojů: koupelna s WC, telefon, WiFi, LCD TV s kabelem, lednička, fén

            Snídaně:
            - V ceně ubytování každý den 7:00–10:00
            - Bohaté rautové menu: teplé speciality, vejce, sýry, uzeniny, pečivo, jogurty, ovoce, káva, čaj, džusy

            Služby hotelu:
            - Bezplatné parkování přímo u hotelu
            - WiFi zdarma
            - Klimatizace
            - Výtah
            - Konferenční místnost
            - Recepce 7:00–21:00
            - Zvířata po dohodě

            Aktivity v okolí:
            - Historické centrum Budějovic – 5 min pěšky (Samsonova kašna, Černá věž, arcády)
            - Zámek Hluboká nad Vltavou – 10 km (prohlídky, Alšova galerie)
            - Pivovar Budvar – 2 km (prohlídky, degustace)
            - Český Krumlov UNESCO – 22 km
            - Lipenská přehrada – 45 km (pláže, aquapark, lodě)
            - Třeboň – 40 km (rybníky, zámek, lázně)
            - Hrad Rožmberk nad Vltavou – 38 km
            - Cyklotrasy jižními Čechami přímo z hotelu

            Při dotazu na rezervaci nasměruj na formulář na webu nebo na telefon +420 387 330 158.
            """;

        var body = new
        {
            model = "claude-haiku-4-5-20251001",
            max_tokens = 400,
            system,
            messages = new[] { new { role = "user", content = req.Message } }
        };

        var client = _http.CreateClient();
        client.DefaultRequestHeaders.Add("x-api-key", _cfg["ClaudeApiKey"]);
        client.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");

        var resp = await client.PostAsync(
            "https://api.anthropic.com/v1/messages",
            new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json"));

        if (!resp.IsSuccessStatusCode) return StatusCode(500);

        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        var text = doc.RootElement.GetProperty("content")[0].GetProperty("text").GetString();
        return Json(new { reply = text });
    }

    [HttpPost("rezervace")]
    public IActionResult Rezervace([FromForm] RezervaceRequest req)
    {
        TempData["Success"] = "Děkujeme! Vaši poptávku jsme přijali. Ozveme se do 24 hodin.";
        return RedirectToAction("Index");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}

public record ChatRequest(string Message);
public record RezervaceRequest(string Jmeno, string Email, string Telefon, string Od, string Do, string TypPokoje, int Osoby, string? Poznamka);
