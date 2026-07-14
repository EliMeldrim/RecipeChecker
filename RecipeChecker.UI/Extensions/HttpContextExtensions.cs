namespace RecipeChecker.UI.Extensions;

public static class HttpContextExtensions
{
    private const string ActiveHouseholdCookie = "ActiveHouseholdId";

    public static int? GetActiveHouseholdId(this HttpContext context)
    {
        if (context.Request.Cookies.TryGetValue(ActiveHouseholdCookie, out var value)
            && int.TryParse(value, out var id))
            return id;
        return null;
    }

    public static void SetActiveHouseholdId(this HttpContext context, int householdId)
    {
        context.Response.Cookies.Append(ActiveHouseholdCookie, householdId.ToString(), new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Expires = DateTimeOffset.UtcNow.AddYears(1)
        });
    }
}
