using Microsoft.AspNetCore.Http;
namespace HomeMindOrange1.Services;

public static class AiChatSession
{
    public static string GetMarker(HttpContext context)
    {
        const string key = "HOMEmind.AIChatSession";
        var token = context.Session.GetString(key);
        if (string.IsNullOrEmpty(token))
        {
            token = Guid.NewGuid().ToString("N");
            context.Session.SetString(key, token);
        }
        return "ChatSession:" + token;
    }
}
