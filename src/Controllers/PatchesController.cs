using Microsoft.AspNetCore.Mvc;

namespace Controllers;

[ApiController]
[Route("api/[controller]")]
public class PatchesController : ControllerBase
{

    // Актуальный патч. Имя: 4 цифры + буква (например, 1213a). Пока хардкод,
    // позже можно тянуть из БД/файла — контракт ответа не меняется.
    [HttpGet("current")]
    public IActionResult Current()
    {

        return Ok(new
        {
            name = "1213a",
            date = "2026-12-13",
            global = new[]
            {
                "QA tester token gate and report form",
                "Main menu bottom navigation panel",
                "Search start now exits matchmake window to main menu"
            },
            heroes = Array.Empty<string>(),
            mechanics = Array.Empty<string>(),
            modes = Array.Empty<string>()
        });

    }

}
