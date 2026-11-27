using System.Text;

namespace VetPooint.Web.Localization;

// Translates rendered HTML pages to English when the visitor chose English (cookie "vp_lang").
public sealed class EnglishMiddleware(RequestDelegate next)
{
    public const string CookieName = "vp_lang";

    public static bool IsEnglish(HttpContext context) => context.Request.Cookies[CookieName] == "en";

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path;
        if (!IsEnglish(context) || path.StartsWithSegments("/api") || path.StartsWithSegments("/mcp") || path.StartsWithSegments("/openapi") || path.StartsWithSegments("/Dil"))
        {
            await next(context);
            return;
        }

        var original = context.Response.Body;
        await using var buffer = new MemoryStream();
        context.Response.Body = buffer;
        try
        {
            await next(context);
        }
        finally
        {
            context.Response.Body = original;
        }

        var isHtml = context.Response.ContentType?.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) == true;
        if (isHtml && buffer.Length > 0)
        {
            var html = Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
            var bytes = Encoding.UTF8.GetBytes(Translator.TranslateHtml(html));
            context.Response.ContentLength = bytes.Length;
            await original.WriteAsync(bytes);
        }
        else if (buffer.Length > 0)
        {
            context.Response.ContentLength = buffer.Length;
            buffer.Position = 0;
            await buffer.CopyToAsync(original);
        }
    }
}
