using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using SharedContract.MasterServerDto;

namespace Controllers;

[ApiController]
[Route("api/[controller]")]
public class QaController : ControllerBase
{

    // Хардкод токенов тестеров: токен выдаётся лично каждому тестеру.
    // Заменить на реальные, когда появится хранение в БД.
    private static readonly HashSet<string> TesterTokens = new()
    {
        "qa-tester-1",
        "qa-tester-2"
    };

    // token -> device id (привязка устройства к токену при успешной проверке)
    public static readonly ConcurrentDictionary<string, string> TokenToDevice = new();

    // device id -> последний репорт строкой (репорты пока никуда не сохраняются,
    // словарь нужен под будущий пуллинг TG-ботом)
    public static readonly ConcurrentDictionary<string, string> DeviceToReport = new();

    [HttpPost("validate-token")]
    public IActionResult ValidateToken([FromBody] QaValidateTokenRequestDto data)
    {

        if (string.IsNullOrWhiteSpace(data.Token) || !TesterTokens.Contains(data.Token))
            return Unauthorized();

        TokenToDevice[data.Token] = data.DeviceId ?? "";
        return Ok();

    }

    [HttpPost("request-new")]
    public IActionResult RequestNew([FromBody] QaReportDto report)
    {

        var token = Request.Headers["X-QA-Token"].ToString();
        var device = Request.Headers["X-Device-Id"].ToString();

        if (!TesterTokens.Contains(token))
            return Unauthorized();

        TokenToDevice[token] = device;
        DeviceToReport[device] = JsonSerializer.Serialize(report);
        return Ok();

    }

}
